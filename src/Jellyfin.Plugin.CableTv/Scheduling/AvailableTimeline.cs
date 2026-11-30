using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CableTv.Scheduling;

/// <summary>
/// Wraps a channel's timeline so that a scheduled file that has gone missing (deleted or moved since the last rebuild)
/// airs as filler instead of failing to play. The schedule is otherwise untouched, so nothing reshuffles; the next
/// rebuild drops the item. Only slots (what plays) are checked: the guide's blocks are returned as they are, since a
/// guide refresh reads days of them for every channel and needs titles and times, not files.
/// </summary>
public sealed class AvailableTimeline : IChannelTimeline
{
    // Deleting a scheduled file is rare, and the answer also raises a rebuild, so a result is trusted for a few minutes:
    // on a network share each check can take milliseconds.
    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(5);

    private const int ParallelFrom = 6;
    private const int ProbeThreads = 8;

    private readonly IChannelTimeline _inner;
    private readonly Func<string, bool> _exists;
    private readonly Action<PoolItem>? _onMissing;
    private readonly Func<DateTime> _clock;
    private readonly ConcurrentDictionary<string, (bool Exists, DateTime At)> _checked = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="AvailableTimeline"/> class.
    /// </summary>
    /// <param name="inner">The timeline to wrap.</param>
    /// <param name="exists">Tells whether a file exists.</param>
    /// <param name="onMissing">Called when a scheduled file is missing.</param>
    /// <param name="clock">The time (UTC); the system clock when omitted.</param>
    public AvailableTimeline(IChannelTimeline inner, Func<string, bool> exists, Action<PoolItem>? onMissing = null, Func<DateTime>? clock = null)
    {
        _inner = inner;
        _exists = exists;
        _onMissing = onMissing;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    /// <inheritdoc />
    public string ChannelId => _inner.ChannelId;

    /// <inheritdoc />
    public string Version => _inner.Version;

    /// <inheritdoc />
    public long CycleTicks => _inner.CycleTicks;

    /// <inheritdoc />
    public int PoolSize => _inner.PoolSize;

    /// <inheritdoc />
    public IEnumerable<ScheduledBlock> GetBlocks(DateTime fromUtc, DateTime toUtc)
        => _inner.GetBlocks(fromUtc, toUtc);

    /// <inheritdoc />
    public IEnumerable<ScheduledSlot> GetSlots(DateTime fromUtc, DateTime toUtc)
    {
        var slots = _inner.GetSlots(fromUtc, toUtc).ToList();
        Prefetch(slots);
        return slots.Select(Check);
    }

    /// <inheritdoc />
    public ScheduledSlot? GetSlotAt(DateTime atUtc)
        => _inner.GetSlotAt(atUtc) is { } slot ? Check(slot) : null;

    /// <summary>
    /// Checks the files a window of slots needs that aren't known yet, several at a time, so a window over a slow share
    /// costs a few round trips instead of one per file.
    /// </summary>
    private void Prefetch(List<ScheduledSlot> slots)
    {
        var now = _clock();
        var unknown = slots
            .Where(s => s.Kind is not (SlotKind.Stream or SlotKind.Generated or SlotKind.Filler) && s.Item is { Path: { Length: > 0 } })
            .Select(s => s.Item!.Path!)
            .Distinct(StringComparer.Ordinal)
            .Where(path => !(_checked.TryGetValue(path, out var known) && now - known.At < CacheFor))
            .ToList();
        if (unknown.Count >= ParallelFrom)
        {
            Parallel.ForEach(unknown, new ParallelOptions { MaxDegreeOfParallelism = ProbeThreads }, path => Probe(path, now));
        }
    }

    private ScheduledSlot Check(ScheduledSlot slot)
    {
        if (slot.Kind is SlotKind.Stream or SlotKind.Generated or SlotKind.Filler || slot.Item is not { Path: { Length: > 0 } path } item)
        {
            return slot;
        }

        var now = _clock();
        if (_checked.TryGetValue(path, out var known) && now - known.At < CacheFor ? known.Exists : Probe(path, now))
        {
            return slot;
        }

        _onMissing?.Invoke(item);
        return slot with { Kind = SlotKind.Filler, Item = null };
    }

    private bool Probe(string path, DateTime now)
    {
        bool exists;
        try
        {
            exists = _exists(path);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            // An unreadable share isn't proof the file is gone; let playback try.
            exists = true;
        }

        _checked[path] = (exists, now);
        return exists;
    }
}

<p align="center"><img src="images/logo.png" alt="Cable TV" width="160"></p>

# Jellyfin Cable TV

Cable-style, always-on channels for Jellyfin, built from your own library.

The project has two parts:

- **The plugin (this repo)** is the brain. It holds the channels, content pools, scheduling, commercials and
  settings, and publishes the channels to Jellyfin Live TV with a guide and a continuous stream, so every Live TV
  client can watch them.
- **A [Wholphin fork](https://github.com/franticg33k/Wholphin) (`cable-tv` branch)** is the TV. It reads the plugin's schedule API and tunes in
  instantly by direct-playing the original file at the right offset, with preloading and a static overlay.

It's based on the feasibility study "Cable-TV Experience for Jellyfin — Plugin + Wholphin Fork Feasibility".
Inspired by NostalgiaTV, but written from scratch: none of its code or assets are used.

## Install

Requires **Jellyfin 12.x**.

**From your server's dashboard (recommended; you also get updates).**

1. **Dashboard → Plugins → Repositories → +**, name it *Cable TV*, and enter
   ```
   https://raw.githubusercontent.com/franticg33k/jellyfin-cable-tv/main/dist/manifest.json
   ```
2. **Dashboard → Plugins → Catalog**: *Cable TV* is under *Live TV*. Install it and restart Jellyfin.
3. New versions show up in the catalog and install the same way (or on their own when automatic plugin
   updates are on).

**By hand.** Download `cabletv_<version>.zip` from the
[latest release](https://github.com/franticg33k/jellyfin-cable-tv/releases/latest), stop Jellyfin, unzip it into
a new folder `<jellyfin config>/plugins/Cable TV_<version>/` (Docker: `/config/plugins/…`; Linux packages:
`/var/lib/jellyfin/plugins/…`; Windows: `%ProgramData%\Jellyfin\Server\plugins\…`) and start Jellyfin.

## Set up channels

Open **Cable TV** in the dashboard sidebar (under Plugins), or **Dashboard → Plugins → Cable TV**. The page has five
tabs (the last one you used is remembered) and a Save bar that stays at the bottom of the screen:

- **Channels**: pick a channel on the left, edit it on the right. Sources use pickers for your libraries,
  collections and playlists, with genre suggestions. Commercial breaks, time slots, seasonal lineups and premieres
  fold away until a channel uses them. **Preview** shows what the selected channel would air over the next 6 hours
  using the unsaved settings.
- **Add channels**: *Suggest channels* proposes one channel per TV network, TV and movie genre, decade and
  collection, plus kids and holiday channels, counted from your library, followed by the
  [preset lineups](#preset-lineups) your library can fill. *Quick channel* makes a channel from one genre, network,
  collection, playlist, library, year range, tag, rating, title keyword or list of titles.
- **Settings**: the service name shown in guides, on the web TV page and in Jellyfin's menu (default "Cable TV") and
  whether that menu link is shown; the time zone that time slots, restricted hours, seasons and premieres use; the
  **Live TV stream** (mode, subtitles, audio language); content groups; and the global commercial sources.
- **Import / export**: lineups and channel packs (see below).
- **Advanced**: the channels as JSON, plus the ids on your server.
- **Save** rebuilds the channels and refreshes the Live TV guide. The channels then appear under **Live TV**.

### Channel types

- **Standard**: scheduled from content sources (everything below).
- **Stream**: plays a stream URL (HLS `.m3u8` or any HTTP stream ffmpeg reads), for example a news feed or a webcam.
  Live TV clients get the URL as the channel's source; the guide shows it as one long live programme.
- **Weather**: a local forecast for a place name or `lat,lon`, in °F/mph or °C/km/h, from
  [Open-Meteo](https://open-meteo.com/) (no key needed; fetched at most every 15 minutes). Live TV clients see a
  forecast card rendered by the server; the Wholphin fork draws its own animated forecast.
- **Music** channels are standard channels with the `Audio` item kind: songs from genres, artists (`Artist` source),
  albums, playlists or libraries. Live TV streams show the cover art; the guide folds songs into half-hour blocks.
- **Trailers**: the `Trailers` source takes the trailers of the library's movies (local trailer files and trailer
  extras), optionally limited by genre in `Values`. Each slot carries the movie it belongs to, so clients can offer
  to tune to the channel airing it. *Suggest channels* proposes a "Coming Attractions" channel and one "Radio" channel
  per music genre.

### Preset lineups

*Suggest channels* also offers about 130 ready-made channels in 14 bundles (Retro, Kidz Zone, Prime Time, Marquee,
Adventureland, Overtime, Case Files, Decades, Franchises, Arthouse, Networks, 'Tis the Season, Scream and High
Rotation), converted from [Nostalgex](https://github.com/chadMueller/Nostalgex)'s channel lineup. A preset only shows
up when your library has enough titles for it (3–5 shows or movies, or the minimum you set), with the count it would
draw from. Tick channels, or *select all* for a whole bundle, then *Add selected channels* and save.

Each preset is a `Rule` source (below), so it fills itself from your library as it changes: for example *90s
Sitcoms* is comedy series from 1990–1999, *Westerns* is western movies, *HBO* is anything from HBO's studios plus a
list of its shows, and *Christmas Specials* airs only episodes with holiday words in their names. Some presets also
carry a curated list of titles by TMDB id (*Criterion*, *Anime*, *Stand-Up* rely on it), matched against the TMDB ids
Jellyfin's metadata stores. Edit an added channel like any other.

Presets work best with Jellyfin's TMDB metadata: genres, studios and networks come from it, and TMDB keywords become
Jellyfin tags, which presets such as *Teen Movies* or *Foreign Films* use. Two Nostalgex channels (*Rewatchables*)
need per-user watch counts and aren't included; IMDb vote-count minimums are dropped, and Jellyfin's community rating
stands in for IMDb and Plex ratings.

To refresh the presets from a newer Nostalgex: `python3 scripts/nostalgex_presets.py <nostalgex checkout>`.

### Rule sources

A `Rule` source is a smart filter over series, movies and music videos, set as JSON in `Rule`:

```json
{ "Type": "Rule", "Rule": { "Genres": ["Comedy"], "ExcludeGenres": ["Animation"], "YearFrom": 1990, "YearTo": 1999 } }
```

An item qualifies when every condition holds, except the content conditions (`Genres`, `Keywords`, `TitleWords`,
`Studios`, `Companies`), where one match is enough. Text comparisons ignore case; genres, studios and companies match
part of a value ("Comedy" matches "Romantic Comedy"), keywords match exactly, title words match whole words.

| Field | Meaning |
|---|---|
| `Genres`, `RequireAllGenres`, `ExcludeGenres` | Any of, all of, none of these genres. |
| `Keywords`, `ExcludeKeywords` | Tags (TMDB keywords) that qualify an item or rule it out. `KeywordGenres`: a keyword match also needs one of these genres. `KeywordGatedGenres`: these broad genres qualify only with a keyword match. |
| `TitleWords`, `ExcludeTitleWords` | Words in the title. Without keywords, studios or companies, `TitleWords` is the whole list. |
| `AlwaysTitles` | Exact titles that always qualify. |
| `EpisodeWords` | Only episodes with these words in their names air. |
| `Studios` | Studios; together with `Genres`, an item needs both. |
| `Companies` | Networks or production companies (Jellyfin studios); a match qualifies on its own. |
| `Ratings`, `AllowUnrated`, `ExcludeRatings` | Allowed official ratings, whether unrated items pass, and ratings ruled out. |
| `YearFrom`, `YearTo` | Production years (items without a year pass). |
| `MinRating` | Lowest community rating, 0–10 (unrated items fail). |
| `MinMinutes`, `MaxMinutes` | Movie length. |
| `AddedWithinDays`, `ReleasedWithinMonths` | Recently added or released. |
| `Kids` | Rules out adult ratings, and allows animation under `LockGenres`. |
| `LockGenres` | Horror, reality, animation, documentary, war, western and talk titles qualify only when `Genres` names them. |
| `Members`, `MembersOnly` | Curated titles, `"movie:{tmdb id}"` or `"tv:{tmdb id}"`, which qualify unless the year, title or excluded-genre conditions rule them out; with `MembersOnly`, only these (and `AlwaysTitles`) qualify. |

### Content groups

**Content groups** are named, reusable source lists (for example "Saturday Morning" = a few collections plus a
genre). A channel uses one with a `Group` source whose `Values` are group names; groups can include other groups.
Changing a group changes every channel that uses it.

### Web TV

Click the service name in Jellyfin web's menu (header or side menu; it appears once you have channels and opens in a
new tab), **Open web TV** on the settings page, or go to `/CableTv/Web` on your server. It is a browser TV: sign in
with your Jellyfin account and it plays the channels' Live TV streams with
[hls.js](https://github.com/video-dev/hls.js), served by the plugin.

- **Keyboard:** channel up/down, number keys, a guide (G), full screen (F), mute (M), `*` to favourite the channel.
- **Touch and phones:** tap the picture for on-screen controls (channel up/down, guide, favourite, mute, full
  screen), or swipe up and down on it to change channel. The layout and text sizes adapt to the screen.
- **Guide:** a grid of every channel with a details bar for the highlighted programme and a *Watch* button. Pick a
  group (*All channels*, *★ Favourites*, or one of the channel categories), move through time with the arrows or
  *Now*, and tap a channel's ★ to favourite it. Favourites and mute are remembered in the browser. It shows four
  half-hours on a desktop and two on a phone.

### Import and export

**Import and export** on the same page reads three kinds of file. *Check* reports, for each channel, which titles
your library has; *Import* saves the result.

- **Lineup CSV**, one row per show or movie:

  ```csv
  Channel Number,Channel Name,Title,Release Year
  2,Toon Town,Dexter's Laboratory,1996
  2,Toon Town,"Ed, Edd n Eddy",1999
  ```

  Titles are matched by name, ignoring case, accents, punctuation, "&"/"and" and a leading "The". The year tells
  remakes apart; titles the library doesn't have simply don't air. *Merge* adds new channels and replaces the titles
  of channels with the same name, keeping their settings. *Replace* makes the file the whole lineup. *Seasonal* turns
  the file into a holiday lineup (name, dates, replace or mix) on the existing channels, which is how Christmas or
  Halloween lineups are imported.
- **Episodes CSV** (`Show Title,Episode Title`) pins holiday specials into a seasonal lineup on every channel that
  carries the show, or on the channel you pick.
- **Channel pack** (JSON, from *Export channels*): every setting. Libraries, collections, playlists and items are
  found by name on the importing server, so packs can be shared.

*Export lineup (CSV)* lists what each channel airs, so a lineup can be edited in a spreadsheet and imported back.

### Promo cards between programmes

During a break or a gap between programmes, the Live TV stream (and web TV) shows a card instead of a black screen:
**Coming up next** with the next programme and its time, and every third break (when a movie airs within the next ten
hours) **Tonight at 8:00 PM** / **Later today** / **Tomorrow at …** with the movie, its year, rating and length. A break in
the middle of a programme announces what follows that programme. Gaps shorter than eight seconds stay plain filler. The
cards are drawn by the server in the style of the weather card and cached in the plugin's data folder.

Settings → General → **Between programmes** turns them off (`PromoCards`). Apps that play the schedule themselves,
such as the Wholphin fork, show their own break screens.

### Picking individual titles

To build a channel from hand-picked movies and shows, give it a **Titles** source and press **Browse library…**. The
picker shows your movies and shows as a poster grid. Search by title, filter by movies or TV, genre, network or studio,
rating, release years and minimum score, sort by title, newest release, best rated or recently added, tick what you
want (or **Select all shown**) and **Add selected**. They are added to the Titles list as `Name (Year)`, one per line,
which you can still edit by hand; titles already on the channel are greyed out.

### Logos

Each channel's logo is, in order: its own **Logo** (an image URL, the path of an image file on the server, an
image you upload with **Upload image…** under the Logo field, or `studio:Network Name`); the image at `{Logo pack URL}/{channel_name}.png` when a logo pack URL is set
(`Cartoon Network` → `cartoon_network.png`, `HBO+` → `hbo_plus.png`); the logo Jellyfin has for a studio or TV network
with the channel's name (install the **Studio Images** plugin to download network logos); otherwise a generated logo
with the channel's name. No third-party logos ship with the plugin; a logo pack is any folder of PNGs your server can
reach, for example a GitHub repository of your own.

**Generated logos.** Under **Settings → General → Generated logos**, choose how every generated logo looks: a plate with a
gradient (default), a flat plate, an outline, or only the text, plus a colour and a text colour (empty colours are
chosen from the name, white on plates). A channel can override any of it in its **Generated logo** section, and can
draw its own text (a short form of a long name). The preview is drawn by the server as you edit. In the JSON these are
`GeneratedLogoStyle` (`Default`, `Plate`, `Flat`, `Outline`, `TextOnly`), `GeneratedLogoColor`, `GeneratedLogoTextColor`
and, per channel, `GeneratedLogoText`.

**Uploads.** An uploaded image is stored in the plugin's data folder (`uploads/`) and the channel's Logo becomes
`upload:file.png`; it goes through the options below like any other logo. The file isn't part of a JSON export.

Per channel, these options (under the Logo field; save to apply) reshape whichever image that is, except a generated
logo:

- **Transparent background** makes the plain colour around the logo transparent, such as the white box of a JPEG.
  It starts from the image's edges, so the same colour inside the logo (a white letter) stays. **Background
  tolerance** (1–100, default 24) is how different from the background a colour may be and still count as it; raise it
  for a soft or noisy edge.
- **Logo size in its image** (10–100%, default 100) and **Position** (centre, an edge, or a corner): the logo is
  trimmed of empty margin and drawn that large on a transparent 16:9 image. Guides, Live TV clients and the Cable TV
  app all show that image.

In the channel JSON these are `LogoTransparent`, `LogoTolerance`, `LogoScale` and `LogoAlign` (`Center`, `Top`,
`Bottom`, `Left`, `Right`, `TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`). The processed image is cached in the
plugin's data folder; a logo at a URL is downloaded once when it needs processing.

### Channel JSON

The JSON form of a channel, for reference:

```json
[
  {
    "Id": "ch-0412",
    "Number": "0412",
    "Name": "Sitcoms",
    "Enabled": true,
    "Sorting": "RoundRobin",
    "ItemTypes": ["Episode"],
    "Sources": [{ "Type": "Genre", "Ids": [], "Values": ["Comedy"], "Weight": 1 }],
    "CommercialsEnabled": true,
    "GridMinutes": 30,
    "MidBreak": "Halfway",
    "CommercialSources": []
  }
]
```

| Setting | Meaning |
|---|---|
| `Id` | Stable id. It seeds the schedule, so changing it reshuffles the channel. |
| `Kind` | `Standard` (default), `Stream` (with `StreamUrl`) or `Weather` (with `WeatherLocation`, `WeatherMetric`). |
| `Sources` | Union of sources. `Library`, `Collection`, `Playlist`, `Items` take `Ids`. In `Values`: `Genre`, `Studio` (TV networks), `Tag`, `Rating` take names; `Decade` start years (`"1990"`); `Years` years or ranges (`"1985-1994"`); `Keyword` words in the title; `Titles` show or movie titles, optionally `"Title (Year)"`; `Episodes` `"Show :: Episode title"`; `Artist` artist names; `Trailers` movie trailers (optional genres); `Group` content group names; `Rule` a smart filter in `Rule` (see Rule sources). `Exclude: true` removes a source's items from the channel. `Weight` (1–10) airs a source's items more often under `Random`. |
| `LogoUrl` | Image URL, image file path on the server, `upload:file` (an uploaded image), `studio:Name`, or empty for automatic (see Logos). `LogoTransparent`, `LogoTolerance`, `LogoScale` and `LogoAlign` reshape it. |
| `Category` | Guide group, for example `Kids`; returned by the API. |
| `Sorting` | `Random`, `Cyclic`, `RoundRobin` (one episode per series in turn), `Block` (`BlockSize` episodes per series), `Marathon` (whole series back to back, series order reshuffled each pass). |
| `CommercialsEnabled` | Plan breaks. Commercials come from `CommercialSources`, or the page's global *Commercial sources* when empty (for example a *Home videos* library of ads). |
| `GridMinutes` | Pad every programme to the grid (for example 30): a 22-minute episode gets 8 minutes of breaks, topped up with filler when no commercial fits. |
| `MidBreak` | `None`, `Halfway`, or `Chapter` (chapter marker nearest halfway). |
| `BreakSeconds` | Break length when `GridMinutes` is 0. |
| `TimeSlots` | Different content at set times: `Name`, `Start`/`End` (`"07:00"`; an end at or before the start runs past midnight), `Days` (`["Sat","Sun"]`, empty = daily), `Sorting`, `Sources`. Programmes are fitted so a slot starts on time. |
| `AirHours` (on a source) | Restricted hours, e.g. `"21:00-05:00"`: that source's items only air then. |
| `Seasons` | Seasonal or holiday lineups: `Name`, `From`/`To` (`"12-01"`, inclusive, may wrap the new year), `Mode` (`Mix` or `Replace`), `Sources`. |
| `Premieres` | `Enabled`, `Time` (`"20:00"`), `Days`, `WithinDays`: items added in the last N days air at that time, marked new in the guide. |

**Live TV stream** settings on the same page:

- *Auto* (default) copies video from items in the channel's main codec and resolution and transcodes the rest.
- *Copy* never transcodes video. *Transcode* always makes H.264 at the chosen height.
- Audio is always converted to AAC stereo, optionally with loudness levelling.
- **Audio language** (`AudioLanguage`, empty by default) picks which audio track of each file the stream carries
  (`jpn`, `eng`, `ja`, `en`…). A file with no track in that language, or with no language set, streams its default
  track (the one the file flags, else the first). Use it so foreign films and anime play in the original language, or
  in your own. Web TV and every Live TV client get that track; the Cable TV app picks tracks itself.
- **Burn in subtitles** (off by default) draws the preferred-language subtitle track into the picture, so Live TV
  clients and the web TV page show subtitles. It works with text subtitles (SRT, ASS, WebVTT; embedded or external)
  and image subtitles (PGS, DVD, DVB). Programmes with a matching track are transcoded, so it costs CPU. Each channel
  can follow the setting, turn it off, or turn it on. The Cable TV app on your TV shows subtitles itself.
- The **Prepare Cable TV commercials** scheduled task converts commercials once to each channel's stream format, so
  breaks are copied instead of transcoded. Until it has run, Auto mode transcodes mismatched ads on the fly.

## How watching works

- **Any Live TV app** (Jellyfin web, Android TV, Fladder, Wholphin, Swiftfin…): tuning in joins the programme
  that's airing at the right point and plays on through breaks and following programmes. Each channel runs one
  ffmpeg process, shared by everyone watching it, and it stops ~20 s after the last viewer leaves.
- **Clients using the [API](docs/api-contract.md)** (the Wholphin fork) get the full slot list and direct-play
  the original files instead, with no server transcoding.

## Status

| Phase | Scope | State |
|---|---|---|
| 0. Foundations | Plugin scaffold for Jellyfin 12.x, local test server | Done |
| 1. Plugin MVP | Channels, pools, random/cyclic schedule, `Schedule`/`Now` API, Live TV registration | Done |
| 2. Fork MVP | Guide, direct play at offset, preloading, static overlay | Done in the [Wholphin fork](https://github.com/franticg33k/Wholphin) (`cable-tv` branch) |
| 3. Fallback stream | Continuous copy-video / AAC-audio stream, shared per channel, timestamps that never rewind | Done |
| 4. Commercials | Break planning, halfway and chapter mid-breaks, fill-to-grid, one guide entry per programme | Done (commercials pre-converted by a scheduled task) |
| 5. Scheduling depth | Sorting modes, weights, time slots, restricted hours, seasonal lineups, premieres, settings form, preview | Done |
| 5b. Lineups | Suggestions, quick channels, CSV/JSON import and export, title/network/tag/rating/year/keyword sources, logos | Done (0.4.x) |
| 6. Presentation | Service name, weather channels, guide and overlay themes, theme editor and interface sounds (fork) | Done (0.5.0.0) |
| 7. Extras | Trailer pools, music channels, content groups, stream channels, web TV mode | Done (0.5.0.0) |
| 8. Presets | Rule sources, preset lineups from Nostalgex | Done (0.6.0.0) |

Known limits:

- In copy mode, tuning in mid-programme starts at the keyframe before the scheduled point (usually 1–5 s early).
- Jellyfin waits for a few HLS segments before playback starts, so tune-in takes a few seconds to ~20 s
  depending on the source's keyframe spacing.
- A rebuild that finds new or removed content reshuffles that channel. Channels are rebuilt on saving the settings, nightly
  at 4:00, and a few minutes after the library stops changing (**Settings → General → Rebuild channels a few minutes after
  the library changes**; on by default). A scan makes thousands of changes, so they are collected: the rebuild waits until
  nothing has changed for 5 minutes, never runs more than once every 15 minutes, and never waits more than an hour.
- Between rebuilds, a scheduled file that has been deleted or moved airs as filler (static or a black picture) instead
  of failing to play, and asks for a rebuild, which drops it. Nothing else in the schedule moves. Only what plays is
  checked, not the guide, and a result is remembered for five minutes, so it is cheap even on a network share. A rebuild
  that a library change starts skips Jellyfin's guide refresh when no channel's schedule, name, number or logo changed.
  This is the setting
  **Air a deleted or moved file as filler** (`AirMissingFilesAsFiller`, on by default).
- Weather needs the server to reach `api.open-meteo.com`; without it weather channels show "Forecast unavailable".
- Stream channels depend on the remote stream; Jellyfin's own clients may transcode them.
- Jellyfin doesn't show channel categories in its own guide yet; they're available to API clients.
- With time slots or seasons, an ordered lineup's position is estimated from airtime, so an episode can
  occasionally be skipped or repeated when a slot starts.

## Build

Needs the .NET 10 SDK.

```sh
dotnet build
dotnet test
python3 scripts/package.py            # writes dist/cabletv_<version>.zip and dist/manifest.json
```

To release, bump `version` (and the changelog) in `build.yaml` and merge to `main`. The *Publish* workflow then
tests, uploads the zip to a `v<version>` GitHub release and adds the version to `dist/manifest.json`, the plugin
repository servers read. It can also be run from the Actions tab; a version that's already released is skipped.

## Layout

```
src/Jellyfin.Plugin.CableTv/
  Scheduling/     Deterministic timeline engine: sorting, weights, blocks and breaks
  Library/        Library index and title matching
  Content/        Pool resolution, channel store, guide refresh
  Packs/          CSV and JSON import/export, channel suggestions, preset lineups
  Logos/          Channel logos (network images, logo packs, generated)
  Streaming/      Continuous MPEG-TS stream: ffmpeg arguments, per-channel broadcaster, commercial cache
  Weather/        Open-Meteo forecasts and the forecast card
  LiveTv/         ILiveTvService: channels, guide, stream source
  Api/            /CableTv REST API (the client contract)
  Web/            Browser TV page and hls.js
  Tasks/          "Rebuild Cable TV channels" and "Prepare Cable TV commercials" tasks
  Configuration/  Settings model and dashboard page
tests/            xUnit tests
docs/             API contract
scripts/          Packaging, preset lineup conversion
dist/             Plugin repository manifest (zips are attached to GitHub releases)
images/           Catalog image and logo (PNG, with SVG sources)
dev/              Local Jellyfin 12 test server
```

## Credits

Generated logos use the [Oswald](https://fonts.google.com/specimen/Oswald) font, embedded under the SIL Open Font
License (`src/Jellyfin.Plugin.CableTv/Logos/Oswald-OFL.txt`). The web TV page bundles
[hls.js](https://github.com/video-dev/hls.js) (Apache License 2.0, `src/Jellyfin.Plugin.CableTv/Web/hls.js-LICENSE.txt`).
Weather data by [Open-Meteo](https://open-meteo.com/) (CC BY 4.0).

The preset lineups are converted from [Nostalgex](https://github.com/chadMueller/Nostalgex)'s channel definitions and
TMDB membership list (MIT License, © 2024 Chad Mueller / Muell Haus Inc.,
`src/Jellyfin.Plugin.CableTv/Packs/Presets/NOSTALGEX-LICENSE.txt`), and `Rule` sources follow the semantics of its
channel filter. Channel names that carried the Nostalgex brand are renamed (for example "Retro LOL").

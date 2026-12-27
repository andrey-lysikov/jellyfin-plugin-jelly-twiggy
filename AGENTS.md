# AGENTS.md

Guidance for AI coding agents working in this repository.

## Project overview

**Jelly Twiggy** is a Jellyfin 12.x server plugin that extends the jellyfin-web
client: poster badges, playback options, active streams, a customizable
dashboard, watch history, pick collections and per-browser settings sync.

- Solution: `Jellyfin.Plugin.JellyTwiggy.sln` (main project + `*.Tests` project).
- Server code: C# / `net10.0`, injected into Jellyfin's DI via
  `PluginServiceRegistrator.cs`.
- Client code: plain JavaScript under `Jellyfin.Plugin.JellyTwiggy/Web/js/`,
  loaded by the injected entry point `jelly-twiggy.js` (the module list is
  defined there; add new modules to it). CSS lives in `Web/css/`.
- API surface: ASP.NET controllers under `Api/`, routes start with
  `JellyTwiggy/`.
- Current release at the time of writing: 0.6.2.1 (`Changelog.md` tracks
  releases; keep it updated when changing behavior).

## Build and test

```sh
dotnet build Jellyfin.Plugin.JellyTwiggy.sln
dotnet test Jellyfin.Plugin.JellyTwiggy.sln
```

`dotnet` may be missing in sandboxed agent environments (`command not found`);
if so, say so explicitly instead of skipping verification silently.

## Working with a live Jellyfin server

The author runs a production server (Jellyfin 12.4.0). Rules when a session
provides server access:

- **Read-only by default.** Never change library data, user data, settings or
  activity state unless the user explicitly approves the specific change first.
- **Never commit secrets.** Access tokens, API keys, passwords and user IDs
  from live sessions must not be written into the repository, AGENTS.md,
  commit messages or code. Read them from environment variables at runtime.
- **Prefer narrow writes.** When a data fix is approved: read the exact
  current values first, send only the fields being changed
  (e.g. `POST /UserItems/{id}/UserData` with only `LastPlayedDate`), then
  re-read and verify the rest of `UserData` is byte-identical.
- **Verify via the same query the client uses** (e.g. `GET /Shows/NextUp`
  with the same cutoff/parameters) before and after the change.
- **With an API key, green CI is not live verification.** Before releasing a
  fix for a live API or UI bug, reproduce it with the affected user's real data
  and exact request; on non-2xx responses read `/System/Logs`. Cover duplicates
  and other unusual values found in production (for example repeated
  `HomeSections.Order`).
- **With an API key, verify the deployed version after installation.** Confirm
  `/JellyTwiggy/Status`, repeat the API checks (HTTP status, item counts and
  relevant `UserData`), then exercise artwork, Play, menus and detail links in
  the web UI. If the server still runs an older version, report the fix as
  published but unverified — never infer that the UI is fixed from CI alone.
  Without an API key, run the build/tests and state that live verification was
  unavailable.
- Temporary diagnostic scripts belong in the chat temp directory, not in the
  repository.

## Hard-won facts about "Next Up" (Jellyfin 12.4)

These came from debugging real user reports; they are easy to get wrong:

- The combined home row is produced by early request interception
  (`Web/js/combined-watching.js`) and server-side DTO merging
  (`Api/CombinedWatchingController.cs`); jellyfin-web renders the native cards.
  Pick collections only locate home rows in the DOM (`Web/js/picks.js`).
  Native Next Up filtering happens server-side in `GET /Shows/NextUp`.
- The web client's **"Max days in Next Up" setting is stored only in browser
  `localStorage`** (`<userId>-maxDaysForNextUp`), not in server-side display
  preferences. Missing value means default **365 days**. Other browsers and
  devices silently fall back to 365 unless settings sync is enabled.
- Jelly Twiggy's settings sync (`Web/js/sync.js`) syncs exactly these
  localStorage keys, but only when the user enabled `SyncJellyfinSettings`
  and is logged in through the web client.
- The cutoff is applied to `MAX(UserData.LastPlayedDate)` across **all
  episodes of the series** — with **no `Played` check**. A playback attempt
  that was never finished (`Played=false`, `PlayCount=0`,
  `PlaybackPositionTicks=0`) still refreshes `LastPlayedDate` via
  `SessionManager.OnPlaybackStart/Progress` and keeps the series in Next Up.
- The episode card shown in Next Up is the *next unplayed* episode; its own
  `LastPlayedDate` is usually null. Judge the filter by sibling episodes, not
  the card.
- With `enableRewatching=true`, fully watched series are re-suggested from
  the start of the next season; the date cutoff still applies, but to the
  max `LastPlayedDate` of any episode — including bulk "mark played"
  timestamps, which are indistinguishable from real watches.
- Bulk imports/migrations leave identical `LastPlayedDate` on many episodes
  (same second); a couple of outlier fresh dates on random episodes is the
  usual reason an old series "unexpectedly" appears in Next Up. Fixing it
  means moving only those outlier dates back — not unmarking episodes.

## Conventions

- Match the existing style: 4-space indentation, file-scoped namespaces in C#,
  `'use strict'` IIFE modules in JS, XML doc comments on public C# members.
- Client strings are localized through `JT.addStrings` (en/ru/de/... blocks);
  add all languages when adding a string.
- Commits: short imperative summaries (see `git log`); releases are tagged
  `v<version>` with a matching `Changelog.md` entry.
- **Releases:** bump the version in `.csproj`, add a `Changelog.md` entry,
  commit both, create an annotated tag `v<version>`, and push **only the tag**
  (`git push origin v<version>`) — the tag pulls the commit along, no separate
  `main` push is needed.

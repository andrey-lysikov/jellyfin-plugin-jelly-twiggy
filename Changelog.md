# Changelog

## 0.6.3.4

- Web home: keep visible artwork on an independent copy of the image element so Safari's lazy loader cannot unload it after the cards are moved
- Web home: handle detail clicks whose Safari event target is a text node

## 0.6.3.3

- Fixed the undefined `JT` reference in the client translations that produced a startup console error
- Web home: keep late-rendered blurhash placeholders from covering the actual artwork of moved cards

## 0.6.3.2

- Web home: assign moved card artwork directly and handle detail links before the source scroller can intercept clicks

## 0.6.3.1

- Web home: load card artwork after merging Continue Watching and Next Up, fixing blank images in the combined row

## 0.6.3.0

- Web home: per-user option to combine Continue Watching and Next Up into one row when both are enabled, with resumable items first and no duplicate series
- Active streams: posters keep their 2:3 proportions instead of stretching with the session card text

## 0.6.2.4

- Dashboard: pick collection cards no longer repeat their name twice

## 0.6.2.3

- Dashboard: pick collection cards no longer repeat their name twice

## 0.6.2.2

- Fixed the «Coming soon!» / «Best» collection update failing with "Guid can't be empty" when the collection contained a broken entry, so the picks update again

## 0.6.2.1

- The stop button now finishes playback on the server and terminates transcoding even when the client is frozen
- Automatically stop sessions with no playback progress; admins can disable this or set a timeout from 1 minute to 24 hours
- A stop request for an already finished session no longer returns a spurious 404

## 0.6.2.0

- Settings page: category columns no longer have titles, separated by a vertical line
- Auto-skip: skipping the outro now marks the episode as fully played, even when the credits start before the server's watched threshold

## 0.6.1.2

- Category catalog: added a link to the guide on GitHub, translated into all 13 interface languages
- Category catalog: "Download library profile" is now styled as a link
- Fixed the empty "Best" column on the settings page: the API now returns the Top categories (top50, server favorites, director, etc.)

## 0.6.1.1

- Category catalog page translated into all 13 interface languages

## 0.6.1.0

- Custom collection categories
- Bugfix
## 0.6.0.0

- Replaced generated channels and their copies with managed collections containing the original library films
- Added dynamic collection titles, per-user home row visibility settings and two collection rows after Next Up in the web client
- Added automatic collection posters built from the current films, while preserving custom artwork
- Kept the last non-empty pick when no replacement is available; scheduled tasks remove only films deleted from Jellyfin
- Removed the legacy channels and their copies once during the upgrade
- Moved Jelly Twiggy user settings from a dialog into an in-page preferences form

## 0.5.2.2

- Russian text fixes
## 0.5.2.1

- Stop only show when user is admin

## 0.5.2.0

- Bugfix

## 0.5.1.1

- Add stop button for active stream

## 0.5.1.0

- Active streams: the player app is a badge after quality and audio; the user's photo and name start the device line, a long device name ends with an ellipsis and the address moves to the next line; the title uses the full width
- Active streams: with many sessions the panel scrolls instead of squashing the cards
- Dashboard recent plays: times with AM / PM fit on one line

## 0.5.0.0

- New «Coming soon!» and «Best» channels with films from the libraries you choose; they show up in "Latest" on the home screen in every client
- «Coming soon!»: films for the nearest holiday, shown from a month before it, plus up to two more holidays due within a week; between holidays a film series or studio of the week
- Holidays: New Year, Epiphany, Valentine's Day, Defender of the Fatherland Day, Chinese New Year, Maslenitsa, Women's Day, St. Patrick's Day, April Fools' Day, Easter, Cosmonautics Day, Earth Day, Spring and Labour Day, Victory Day, Children's Day, Russia Day, Music Day, Friendship Day, Russian Cinema Day, World Animal Day, Halloween, National Unity Day, Thanksgiving and every Friday the 13th, plus summer and back to school; on the same day religious holidays give way to the others
- «Best»: a server-wide top that changes every Monday: Top 50 of all time, server favorites, director of the week, not rewatched in a while, underrated, star of the week, book adaptations, best films of this year and last, hidden gems
- Both channels leave out films anyone on the server watched in the last month
- Watching a film from a channel marks the library film as watched and counts the view
- Home screen (web client): the channel rows are titled just with the channel name, without "Latest"
- Dashboard: the library counts block has a card for each channel with its film count and what it shows now
- Plugin settings: "General" and "Themed channels" tabs, sections on cards, the version with a GitHub link next to the logo; the channels tab shows or hides the channels, puts them first for every user, and picks the libraries, holidays and tops
- New interface languages: Arabic, Belarusian, Chinese (Simplified), Czech, French, Italian, Japanese, Kazakh, Polish and Serbian; terms follow Jellyfin's own translations
- Active streams: running tasks are listed as plain tiles after the sessions, without the "Scheduled tasks" heading
- Item page: the video track is plain text again instead of quality badges

## 0.4.5.0

- Dashboard recent plays: the play method chip fits on one line with a smaller font and proper padding
- Collections show the watched circle on posters again: a check when everything inside is watched, otherwise the number of unwatched items
- Item page: long audio and subtitle track names end with an ellipsis instead of running under the arrow
- Active streams: with only tasks running the panel shows just the tasks, without "No active sessions" and the heading; the task icon slowly spins clockwise

## 0.4.2.0

- Stream cards: play state and time sit left of the progress bar; "Continue in browser" and "Send to" are icon buttons on the play method row, on the right
- "Continue in browser" asks for confirmation before stopping playback on the other device
- Active streams (admins): running scheduled tasks are listed in the panel with progress; with only tasks running the button spins without the accent colour

## 0.4.1.0

- Stream cards (header panel and dashboard): simpler layout — poster on the full card height, the transcoding details row is gone, the bitrate sits in the play method chip as "Transcode · 26.4 Mbit"

## 0.4.0.0

- Profile settings → Interface: "Hide watched items from Continue Watching" — a rewatched item that is already marked watched no longer shows there, in every client
- Plugin settings: "Show the active sessions button" and a separate "Animate the active sessions button" option for the spinning ring; the "Animations" option is gone, the watched circle pop comes with the "Add media info to posters" option
- Active sessions: with nothing playing the button opens a panel saying "No active sessions" instead of doing nothing
- Plugin settings: the item page option is now called "Refresh the media details design", the player option "Remove the extra volume control", the cards option "Add media info to posters", the "Watched" row option "Show who watched in the media details"

## 0.3.0.0

- Active streams and dashboard devices: playing cards keep their order by playback start (earliest first) instead of jumping; a new item or a resume after pause moves the card down
- Stream cards: the bitrate sent to the client next to the quality and audio badges
- Posters: the right-click menu opens at the pointer and grows right and down
- Dashboard: block titles line up with the content below them
- Phones: the settings dialog is full screen with a solid background, nothing shows through or hides under the browser bars
- Phones: statistics period tabs no longer stick to the tiles when they wrap under the title
- Dashboard: on a narrow server card the CPU / RAM charts and disks move to their own line instead of squeezing the server info

## 0.2.6.2

- Active streams: the move drop-down is labelled "Send to"
- Item page: the "Play on…" icon is no longer black

## 0.2.6.1

- Active streams: "Continue here" is now "Continue in browser"; next to it a drop-down moves the playback to another of your Swiftly devices
- Item page: the "Play on…" button has no stray ring and its icon matches the other buttons

## 0.2.6.0

- Statistics: play methods and popular titles moved to the left column, users to the right
- Dashboard library counts: "619 · 4K" instead of "619 [4K]", plus HDR and DV counters
- Dashboard: "Customize dashboard" is now a pencil icon in the header next to active streams; save, reset and cancel are header icons with tooltips while editing
- Dashboard: "Recent plays" header links to the activity page, like the other blocks
- Continue watching with Swiftly clients (user setting, off by default): "Continue here" in the active streams panel takes over your playback from another device at the same position and tracks; "Play on…" sends a video from its page, or the playing one from the player, to another device

## 0.2.5.0

- Stream cards: new layout — poster with title ("Series · S04E01", film with the year in brackets), badges, device and progress on the right, transcoding details across the bottom; device and IP on one line

## 0.2.4.0

- Dashboard: even larger CPU and RAM charts and disk speeds
- Stream cards: device and client are no longer cut with an ellipsis; the IP address never breaks in the middle
- Fix: dark corners behind posters with a large or no corner radius
- Item page: a small gap before the text of audio and subtitle selects; no arrow next to the video badges

## 0.2.3.0

- Library alphabet picker is back to the standard one: Jellyfin filters letters by sort name, so the plugin no longer changes it
- Item page: audio and subtitle selects are standard again (frame and arrow as in Jellyfin); the video track stays as badges with the arrow right after them

## 0.2.2.0

- Active streams: the icon ring spins smoothly around its centre; the triangle stays still
- Stream cards keep device, client and IP address on one line; long names are shortened instead
- Fix: dropdown arrows of audio and subtitle selects no longer overlap the text
- Dashboard: resolution badges show the count first and the type in brackets, e.g. 619 [4K]
- Fix: statistics period tabs did not switch the data after returning to the dashboard
- Fix: library alphabet picker shows the letters of your titles in the default (modern) layout too
- Fix: users hidden from the login screen are shown again in the "Watched" row
- Smaller watched circle on cards

## 0.2.1.0

- Bugfix
- Security fix

## 0.2.0.0

- Watched circle in the top-right corner of cards: empty ring, number of unwatched episodes, or green with a check; replaces the native indicators
- The "More" menu opens from its button like a dropdown instead of centred on it
- Playback statistics: All time period, users on the left, playback method and top 10 most played on the right
- Recent plays as a separate dashboard block
- Library counts: 4K / 1080p / 720p / SD badges in the Movies, Episodes and Music videos cards
- Server block: CPU and RAM load charts and disk read/write speed (Linux servers)
- User option to sync all settings of the current user: Jellyfin settings normally kept only in the browser are stored on the server and restored after clearing the cache or on another device; when turned on with settings already saved, it asks which side to keep
- Library alphabet picker shows the letters that actually start titles in the current view in any language (Cyrillic, Turkish, Chinese…), following its sort and filters
- Audio badge shows the default audio track, the one the player picks
- Active streams icon: the open ring spins while something plays
- User options: hide the Google Cast button, corner radius of posters and cards, and of buttons, fields and dialogs (square, as now, large)
- Admin options under "Page tweaks": item page, player, animations and card styling can each be turned off
- Item page: the dropdown arrow of audio, subtitle and video selects sits right after the text
- Series and season badges come from the first scanned episode, so audio formats like DTS no longer go missing
- Fix: video track text showing between its badges on the item page

## 0.1.8.0

- Rotten Tomatoes score above the rating on posters
- Video badges in the order resolution, HDR / DV, codec, and smaller
- Watched, favorite and "More" buttons as badges on cards with badges, instead of the hover buttons hidden under them; the favorite one follows "Hide favorites"
- Fix: video track text showing next to its badges on the item page

## 0.1.7.0

- Dashboard: smaller blocks fill the space under their neighbours, show or hide blocks with a switch
- Quality badge split into resolution, codec and HDR / DV badges
- Item page: video track shown as the same badges, audio, subtitle and version selects without the box
- No "played" circle on watched items
- A play counts as watched by Jellyfin's "Max resume percentage" instead of a separate plugin setting
- Plugin settings page with the Jelly Twiggy logo
- Profile menu entry renamed to "Advanced settings (Jelly Twiggy)"

## 0.1.6.0

- Dashboard: move and resize blocks right on the page, block names match the page, no flicker on load
- New stream card: larger poster on its own colours, user in the corner, full device and address, tech details as tags
- Active streams: new icon, plain list without a title, opens only when something plays
- Rating badge on seasons (from the series), centred star
- Age ratings shown as plain "6+", "18+"
- Plugin settings page in English, German and Russian
- Monochrome icon in the user menu and the admin menu
- Fix: empty "Watched" row, active streams button spacing, transcode reason text

## 0.1.5.0

- Option to hide favorites everywhere: ♥ buttons, Favorites tabs and filters
- App icon
- Dashboard: block widths 1/3, 1/2, 2/3 or full row, no empty gaps
- Active streams button sits next to the user menu and turns yellow while something plays
- Settings: one "Player behavior" section
- Poster badges with depth and colors per resolution and audio format, as in Jellyfin-Enhanced
- Player: no separate volume popup; with the controls hidden, a volume change shows only the volume bar
- Fix: "Watched" row alignment

## 0.1.0.0

- Poster badges: quality, first audio track and rating
- Auto-skip intro and outro (Intro Skipper segments)
- Auto-pause, auto-resume and auto Picture-in-Picture on tab switch
- Long press for 2x speed
- Active streams button
- Dashboard: show, hide and reorder blocks, devices in the active streams style, playback statistics
- "Watched" row with user avatars on item pages
- Own playback log with Jellyfin play count fallback
- Localization (English, German, Russian)

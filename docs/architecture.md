# Architecture

ElementDiscord is a Unity Mod Manager mod that adds a Discord channel's messages to the Element overlay. It
follows ElementChat: a folder's path is its namespace, one top-level type per file, and unique file names,
because the Unity preview copies the sources flat. `Updates/ModIdentity` alone has another namespace, the one Element's
shared sources look in.

## Folders and what each may know

| Folder | Holds | May know |
| --- | --- | --- |
| `Main.cs` | UMM's entry | `Bootstrap`, `Updates` |
| `Bootstrap/` | `DiscordMod` (composition root), `ChatPreferences`, `OverlayPlacement` | everything it connects |
| `Chat/` | lines, connection state, text filter, emoji, media, `IPictureSource` | no other folder |
| `Discord/Ipc/` | the local pipe, its frames, RPC commands and events | `Chat` |
| `Discord/Auth/` | the player's app, PKCE, the loopback listener, tokens | `Chat`, `DiscordFailure` |
| `Discord/Messages/` | reading message objects, the window of newest messages | `Chat` |
| `Discord/Pictures/` | downloading pictures, and from where | `Chat` |
| `Discord/Client/` | the worker that keeps one app connected | `Chat`, `Discord` |
| `Updates/` | this mod's name and address for the shared launcher, the update switch, UMM's panel | no other folder |
| `Replay/` | chat in TUFReplay's replays, as in ElementChat | `Chat`, `Session`'s `IChatReplay` |
| `Session/` | what is shown now and what is remembered | `Chat`, `Discord/Auth`, `Client`, `Messages` |
| `Overlay/` | the element: `Settings`, `Look`, `Feed`, `Pictures`, `Body` | `Chat`, `Session` |
| `Editing/` | the editing screen and toolbar | `Chat`, `Session`, `Overlay`, `DiscordApp` |

`Overlay/ChatElement` alone also knows `Editing`. `ArchitectureTests` holds this table against the sources;
change the two together.

## Height

`ChatPane` is the window messages stand in, the same in ElementChat. `ChatMeasures.MostRows` bounds how many rows are made
by the height, and `ChatLine.Capacity` how many are kept. Rows fade by where they stand, not by their number.

## The guide

`Editing/Guide/` is the way from nothing to a connected channel. `GuideState` keeps the step while the guide is
closed, and `Shown` moves on by itself once Discord has signed the player in. The pictures are of Discord's pages with
every account, app and ID replaced, and are embedded in the DLL. `ConnectGuide.Picture` gives the marks in the page's own
units (800 by 400 for each picture), so a new picture needs new marks.

## Threads

- `DiscordConnection` owns one background thread. It alone touches the pipe, the listener and the token
  requests, so nothing is closed under another thread's read.
- A pipe read never waits longer than asked. On Windows a waiting read on a plain pipe also blocks writes, so
  `WindowsPipe` peeks first.
- The game thread leaves requests in volatile fields and takes messages out of a queue in `ChatSession.Tick`.
  `Dispose` sets a flag and returns; the worker closes its own things within moments.
- A quiet tick allocates nothing.

## Discord

- Sign-in is the authorization code grant with PKCE and no client secret. Discord renews tokens without a
  secret only for apps marked as public clients; for others the player signs in again.
- Every command waits for the answer with its nonce. An `ERROR` answer or a `CLOSE` frame becomes an
  `RpcError`, and `DiscordConnection.Explain` decides whether to retry or to ask the player.
- `ChannelReader` subscribes to MESSAGE_CREATE, MESSAGE_UPDATE and MESSAGE_DELETE before it asks for the
  channel's page, and does so again after each reconnect, so nothing falls between. `MessageWindow` drops
  repeats and does not bring deleted messages back.
- Discord answers GET_CHANNEL with the messages it already holds and only then fetches the newest, so `ChannelReader`
  asks again a moment later. For a voice channel it fetches nothing, so the question is repeated until the
  player has opened that chat in Discord (`UnopenedVoice`).
- A forwarded message comes without its words or pictures. `MessageReader` marks it (`ChatNote`); a message a person
  sent that holds nothing readable is marked too, so none goes missing silently.
- `CardReader` turns embeds into `ChatCard`s; an embed that is only a picture stays `ChatMedia`. A channel mention is an ID,
  so `ChannelReader` asks for the server's channel names before it reads a page.
- `messages.read` and `rpc` are limited by Discord for apps it has not approved. The app's owner uses their own.

## Pictures

- `PictureHosts` is the list of servers that may be asked. A stranger's address is never fetched, only Discord's copy of it.
- `ChatPictures` fetches what a view asks for. `MediaShelf` keeps only the pictures of the messages an element can show.
- A file's name does not tell its format: Discord's app turns pasted PNGs into WebP before it sends them and keeps the name
  `image.png`. Its proxy hands over what is inside unless told otherwise, so `MediaReader` always asks for a format Unity reads.
- `PictureDecoder` fills a texture's smaller levels itself. Unity's own (`Apply(true)`) stayed gray on a Windows PC, which
  looks like fog over every picture drawn smaller than it is.
- `PictureDownloads` writes to the log why a picture did not come: once a reason, never the address.
- Discord's picker sends GIFs as an MP4 and a still WebP (Klipy) or by a name a GIF can be told from (Tenor).
  `VideoClip` plays the first with Unity's player, `GifClip` the second. `MediaShelf` keeps the newest six moving.
- A message that is only such a link waits up to four seconds for its picture in `MessageWindow`, so the address never flashes.
- Emoji are sprites in one sheet (`EmojiSheet`): an emoji has a cell before its picture comes, so words do not move.
  Keys stand between marks in `ChatLine.Text` (`ChatEmoji`).
- `GifFile` unpacks beside the game thread within a budget of pixels. `GifClip` uploads a frame at a time and then only
  copies on the graphics card.
- Element's overlay takes no clicks. `SpoilerClicks` compares the pointer with each cover instead.

## Replays

- Recording is off until the player turns it on. `ReplayRecorder` never writes a message that was there before that.
- `ReplayLine` holds no Discord ID, picture or channel name. `Tint` stands in for the account.
- A replay may come from a stranger, so `ReplayPlayer` bounds every field and cleans every text again.

## Updates

UMM starts `ElementDiscord.Launcher`, which picks a version folder, updates it and calls `Main.Load` in it
([auto-update.md](auto-update.md), Korean). `ElementDiscord.Launcher/` and `ElementDiscord.Updater/` compile Element's
sources with this mod's `ModIdentity`, so there is nothing of their own to change here.

- UMM's entry then names the launcher's assembly, where Element would find no elements. `ModEntryAssembly` points it at
  the mod.
- `Info.json` says which ElementKit the build needs (`ElementKit`). `ManifestTests` holds it against the DLL, and the release
  manifest carries it, so a copy beside an older Element waits.
- `Main.Load` must succeed without Element. A failed start marks the version as broken for good.

## Contracts that must not change

- `ElementDiscord.Main.Load` and the element key `discord-chat`.
- The PlayerPrefs keys `ElementDiscord.ClientId`, `.Tokens`, `.Channel`, `.ChannelName` and `.SaveChatInReplays`.
- The ReplayApi provider ID `ElementDiscord`, and the names and members of `ReplayPage`, `ReplayLine`, `ReplayDelta` and
  `ReplayExpiry`: saved replays find events by class name.
- `DiscordApp.RedirectUri`: players have registered it with their apps.
- The names of `ChatSettings`' public fields. Colors there are `UnityEngine.Color`, because the game's
  JsonUtility leaves ElementKit's `Paint` out of a save.
- What an older launcher and updater expect of a new release ([auto-update.md](auto-update.md)).
- ElementKit and ElementUI are referenced with `Private="false"`, and `Info.json` and the project have the same version.

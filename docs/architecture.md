# Architecture

ElementDiscord is a Unity Mod Manager mod that adds a Discord channel's messages to the Element overlay. It
follows ElementChat: a folder's path is its namespace, one top-level type per file, and unique file names,
because the Unity preview copies the sources flat.

## Folders and what each may know

| Folder | Holds | May know |
| --- | --- | --- |
| `Main.cs` | UMM's entry | `Bootstrap` |
| `Bootstrap/` | `DiscordMod` (composition root), `ChatPreferences`, `OverlayPlacement` | everything it connects |
| `Chat/` | lines, connection state, text filter, `IAvatarSource` | no other folder |
| `Discord/Ipc/` | the local pipe, its frames, RPC commands and events | `Chat` |
| `Discord/Auth/` | the player's app, PKCE, the loopback listener, tokens | `Chat`, `DiscordFailure` |
| `Discord/Messages/` | reading message objects, the window of newest messages | `Chat` |
| `Discord/Avatars/` | downloading pictures | `Chat` |
| `Discord/Client/` | the worker that keeps one app connected | `Chat`, `Discord` |
| `Session/` | what is shown now and what is remembered | `Chat`, `Discord/Auth`, `Client`, `Messages` |
| `Overlay/` | the element: `Settings`, `Look`, `Feed`, `Avatars`, `Body` | `Chat`, `Session` |
| `Editing/` | the editing screen and toolbar | `Chat`, `Session`, `Overlay`, `DiscordApp` |

`Overlay/ChatElement` alone also knows `Editing`. `ArchitectureTests` holds this table against the sources;
change the two together.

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
- `messages.read` and `rpc` are limited by Discord for apps it has not approved. The app's owner uses their own.

## Contracts that must not change

- `ElementDiscord.Main.Load` and the element key `discord-chat`.
- The PlayerPrefs keys `ElementDiscord.ClientId`, `.Tokens`, `.Channel` and `.ChannelName`.
- `DiscordApp.RedirectUri`: players have registered it with their apps.
- The names of `ChatSettings`' public fields. Colors there are `UnityEngine.Color`, because the game's
  JsonUtility leaves ElementKit's `Paint` out of a save.
- ElementKit and ElementUI are referenced with `Private="false"`, and `Info.json` and the project have the same version.

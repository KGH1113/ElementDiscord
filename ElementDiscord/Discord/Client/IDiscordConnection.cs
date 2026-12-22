using System;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Messages;

namespace ElementDiscord.Discord.Client;

// One Discord app's connection as the game thread sees it. Nothing here waits: requests are noted and answers
// read from what the worker left. Dispose only tells the worker to stop.
internal interface IDiscordConnection : IDisposable
{
  ConnectionState State { get; }

  // The channel being read, as Discord names it; empty until it is known.
  string ChannelName { get; }

  // The name of the server it is in, likewise.
  string ServerName { get; }

  // A voice channel's chat whose past messages Discord gives once the player has opened it there.
  bool UnopenedVoice { get; }
  NamedItem[] Servers { get; }

  // The server browsed last, or the one the channel being read is in; empty until either is known.
  string Server { get; }

  // The text channels of that server; null while they are on their way.
  NamedItem[] Channels { get; }

  void SignIn();
  void Browse(string server);
  void Choose(string channel);

  // Messages in the order they happened.
  bool TryTake(out MessageChange change);

  // Tokens to remember, once each time they change.
  bool TryTakeTokens(out DiscordTokens tokens);

  // An address to show in the player's browser.
  bool TryTakeAddress(out string address);
}

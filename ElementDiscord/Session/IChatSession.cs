using ElementDiscord.Chat;

namespace ElementDiscord.Session;

// What the element and its editor read from the session and ask of it. Game thread.
internal interface IChatSession
{
  string ClientId { get; }

  // Signed in or signing in, so the bar shows the source rather than the field.
  bool Active { get; }
  bool ReplayAvailable { get; }

  // A replay is on, so Display and NowMs are its own.
  bool Playing { get; }
  bool LimitReached { get; }
  bool Record { get; set; }
  ConnectionState Status { get; }
  string ChannelId { get; }
  string ChannelName { get; }

  // Empty until Discord says.
  string ServerName { get; }

  // The past messages come once the player opens this voice channel's chat in Discord.
  bool UnopenedVoice { get; }
  NamedItem[] Servers { get; }

  // The channels of the server browsed; null while they are on their way.
  NamedItem[] Channels { get; }
  string Server { get; }

  // Reading it tells the session the chat is still looked at.
  ChatLine[] Display { get; }
  long NowMs { get; }

  // False when the text holds no app ID.
  bool SignIn(string clientId);

  // Forgets the sign-in and the channel; the app's ID stays for the next time.
  void SignOut();
  void Browse(string server);
  void Choose(NamedItem channel);

  // The element hid its oldest messages as old: a recorded run keeps the moment.
  void Expire();
}

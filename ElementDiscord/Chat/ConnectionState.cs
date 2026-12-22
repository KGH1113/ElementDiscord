namespace ElementDiscord.Chat;

internal enum ConnectionState
{
  Idle,

  // On its way.
  SigningIn,
  Connecting,
  Retrying,

  // Signed in; what is missing before messages show.
  DiscordClosed,
  NeedsChannel,
  Live,

  // Nothing more happens until the player does something.
  NeedsSignIn,
  SignInDenied,
  SignInTimedOut,
  PortBusy,
  BadApp,
  NoAccess,

  // Tried again by itself.
  RateLimited,
  NetworkError,
}

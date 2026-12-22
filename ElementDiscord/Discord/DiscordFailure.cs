using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Discord;

// Why the connection stopped, as the state the player is shown.
internal sealed class DiscordFailure : Exception
{
  public readonly ConnectionState State;
  public readonly int RetryAfterMs;

  public DiscordFailure(ConnectionState state, string detail, int retryAfterMs = 0)
    : base(detail)
  {
    State = state;
    RetryAfterMs = retryAfterMs;
  }

  // Trying again without the player would only fail again.
  public bool NeedsPlayer =>
    State
      is ConnectionState.NeedsSignIn
        or ConnectionState.SignInDenied
        or ConnectionState.SignInTimedOut
        or ConnectionState.PortBusy
        or ConnectionState.BadApp
        or ConnectionState.NoAccess;
}

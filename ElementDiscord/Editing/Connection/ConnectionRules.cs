using ElementDiscord.Chat;
using ElementUI;

namespace ElementDiscord.Editing.Connection;

// What the session's state means for the panel.
[Pure]
internal static class ConnectionRules
{
  // Whether the lamp breathes: something is on its way.
  public static bool Busy(ConnectionState status) =>
    status is ConnectionState.SigningIn or ConnectionState.Connecting or ConnectionState.Retrying;

  // Whether servers and channels can be listed now.
  public static bool CanChoose(ConnectionState status) =>
    status is ConnectionState.Live or ConnectionState.NeedsChannel or ConnectionState.NoAccess;
}

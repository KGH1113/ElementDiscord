using System;

namespace ElementDiscord.Discord.Ipc;

// Discord answered a command with an error, or closed the connection with a code.
internal sealed class RpcError : Exception
{
  // Of a command. Discord's docs no longer list these; unknown ones are treated as passing.
  public const int InvalidGuild = 4003,
    InvalidChannel = 4005,
    InvalidPermissions = 4006,
    InvalidClientId = 4007,
    InvalidOrigin = 4008,
    InvalidToken = 4009,
    OAuth = 5000;

  // Of a closed connection, which counts from the same number.
  public const int CloseInvalidClientId = 4000,
    CloseInvalidOrigin = 4001,
    CloseRateLimited = 4002,
    CloseTokenRevoked = 4003;

  public readonly int Code;
  public readonly bool Closed;

  public RpcError(string what, int code, string message, bool closed = false)
    : base(what + ": " + message + " (" + code + ")")
  {
    Code = code;
    Closed = closed;
  }
}

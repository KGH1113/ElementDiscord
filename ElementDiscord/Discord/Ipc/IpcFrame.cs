namespace ElementDiscord.Discord.Ipc;

internal readonly struct IpcFrame
{
  public const int Handshake = 0,
    Message = 1,
    Close = 2,
    Ping = 3,
    Pong = 4;

  public readonly int Kind;
  public readonly string Json;

  public IpcFrame(int kind, string json)
  {
    Kind = kind;
    Json = json;
  }
}

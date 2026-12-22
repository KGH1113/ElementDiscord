using ElementDiscord.Chat;
using ElementKit;
using ElementUI;
using static ElementUI.UI;
using Color = UnityEngine.Color;

namespace ElementDiscord.Editing.Connection;

// The bar's lamp: the connection at a glance, breathing while something is on its way. Green is Discord's online.
internal static class ConnectionLamp
{
  private static readonly UiColor Off = new Color(.36f, .36f, .36f, 1f);
  private static readonly UiColor Waiting = new Color(.878f, .643f, .345f, 1f);
  private static readonly UiColor Live = new Color(.263f, .647f, .353f, 1f);
  private static readonly UiColor Bad = new Color(1f, .659f, .529f, 1f);
  private static readonly UiColor WaitingHalo = new Color(.878f, .643f, .345f, .16f);
  private static readonly UiColor LiveHalo = new Color(.263f, .647f, .353f, .2f);

  public static View Body(ConnectionStatus session)
  {
    Polled<ConnectionState> status = session.State;
    Timeline blink = Timeline.Periodic(.6f);
    return ZStack(
        Circle().Fill(() => Halo(status.Value)).Frame(width: 18, height: 18),
        If(
          () => status.Value != ConnectionState.Idle,
          () => Circle().Fill(() => Ink(status.Value)).Frame(width: 10, height: 10),
          () => Circle().Stroke(Off, 1.5f).Frame(width: 10, height: 10)
        )
      )
      .Frame(width: 22, height: 22)
      // The timeline only runs while something reads it, so a steady lamp costs nothing.
      .Opacity(() => ConnectionRules.Busy(status.Value) && !blink.Even ? .35f : 1f)
      .Animation(Motion.EaseInOut(.45f), value: () => ConnectionRules.Busy(status.Value) && blink.Even)
      .OnDispose(blink.Dispose);
  }

  [Pure]
  private static UiColor Ink(ConnectionState status) =>
    status == ConnectionState.Live ? Live
    : ConnectionRules.Busy(status)
    || status is ConnectionState.NeedsChannel or ConnectionState.DiscordClosed
      ? Waiting
    : Bad;

  [Pure]
  private static UiColor Halo(ConnectionState status) =>
    status == ConnectionState.Live ? LiveHalo
    : ConnectionRules.Busy(status) ? WaitingHalo
    : ChatChrome.None;
}

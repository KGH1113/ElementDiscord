using ElementDiscord.Chat;
using ElementKit;
using ElementUI;
using static ElementUI.UI;
using Color = UnityEngine.Color;

namespace ElementDiscord.Editing.Connection;

// One line, only while something needs the player: what happened and what to do.
internal static class ProblemLine
{
  private static readonly UiColor Fill = new Color(.165f, .11f, .082f, 1f);
  private static readonly UiColor Ink = new Color(1f, .722f, .612f, 1f);

  public static View Body(ConnectionStatus session, ConnectionText text)
  {
    Polled<ConnectionState> status = session.State;
    return If(
      () => text.Problem(status.Value).Length != 0,
      () =>
        Text(() => text.Problem(status.Value))
          .Font(Font.Caption.Sized(12.5f))
          .Foreground(Ink)
          .LineLimit(1)
          .Padding(new Insets(0, 44, 0, 14))
          .Frame(maxWidth: float.PositiveInfinity, height: ChatChrome.LineHeight, alignment: Alignment.Leading)
          .Background(Rectangle().Fill(Fill))
    );
  }
}

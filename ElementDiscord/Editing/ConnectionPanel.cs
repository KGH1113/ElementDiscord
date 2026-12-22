using ElementDiscord.Editing.Connection;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing;

/// <summary>
/// Where the chat comes from, as the top bar of the editing screen's chat
/// window: a lamp, then one button that opens the guide while signed out, or
/// the channel and what it is doing. Only when something needs the player, a
/// line under it says what.
/// </summary>
/// <remarks>
/// The sign-in and the channel are the session's, not <c>ChatSettings</c>':
/// they apply to every chat element at once and never enter Element's undo
/// history or an exported profile.
/// </remarks>
internal static class ConnectionPanel
{
  public static View Body(ConnectionParts parts)
  {
    Polled<bool> active = parts.Session.Active;
    View bar = HStack(
        8,
        ConnectionLamp.Body(parts.Session),
        If(
            () => active.Value,
            () => ConnectedSource.Body(parts.Session, parts.Commands, parts.Text),
            () =>
              ChatChrome.BarButton(parts.GuideText.Connect, () => parts.Guide.Open.Value = true, ButtonStyle.Prominent)
          )
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      )
      .Padding(new Insets(0, 14, 0, 9))
      .Frame(maxWidth: float.PositiveInfinity, height: ChatChrome.BarHeight);

    // Drawn the same wherever it stands, a property column included.
    return VStack(0, bar, ProblemLine.Body(parts.Session, parts.Text)).ControlStyle(null);
  }
}

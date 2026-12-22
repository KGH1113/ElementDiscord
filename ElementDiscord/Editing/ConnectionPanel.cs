using ElementDiscord.Editing.Connection;
using ElementDiscord.Session;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing;

/// <summary>
/// Where the chat comes from, as the top bar of the editing screen's chat
/// window: a lamp, then a field for the player's own Discord app while signed
/// out, or the channel and what it is doing. Under it stands one line at most:
/// what an app needs while there is none, or what went wrong.
/// </summary>
/// <remarks>
/// The sign-in and the channel are the session's, not <c>ChatSettings</c>':
/// they apply to every chat element at once and never enter Element's undo
/// history or an exported profile.
/// </remarks>
internal static class ConnectionPanel
{
  public static View Body<T>(EditorViewModel<T> vm)
    where T : class, new()
  {
    var text = new ConnectionText(vm.L);
    var form = new ConnectionForm(CurrentChat.Session.ClientId);
    var shake = new FieldShake();
    var commands = new ConnectionCommands(form, text, vm.Notice, shake.Shake);
    var session = ConnectionStatus.Poll(vm);
    Polled<bool> active = session.Active;

    View bar = HStack(
        8,
        ConnectionLamp.Body(session),
        If(
            () => active.Value,
            () => ConnectedSource.Body(session, commands, text),
            () => AppField.Body(form, shake, commands, text)
          )
          .Frame(maxWidth: float.PositiveInfinity)
      )
      .Padding(new Insets(0, 14, 0, 9))
      .Frame(maxWidth: float.PositiveInfinity, height: ChatChrome.BarHeight);

    // Drawn the same wherever it stands, a property column included.
    return VStack(0, bar, ProblemLine.Body(session, text), SetupLine.Body(session, commands, text)).ControlStyle(null);
  }
}

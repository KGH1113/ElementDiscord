using ElementDiscord.Editing.Guide;
using ElementDiscord.Session;
using ElementKit;

namespace ElementDiscord.Editing.Connection;

// What the connection bar and the guide over the screen share, made once for each opening of the editing screen.
internal sealed class ConnectionParts
{
  public ConnectionText Text { get; private set; }
  public GuideText GuideText { get; private set; }
  public ConnectionForm Form { get; private set; }
  public FieldShake Shake { get; private set; }
  public ConnectionCommands Commands { get; private set; }
  public ConnectionStatus Session { get; private set; }
  public GuideState Guide { get; private set; }

  private ConnectionParts() { }

  public static ConnectionParts Make<T>(EditorViewModel<T> vm)
    where T : class, new()
  {
    var text = new ConnectionText(vm.L);
    var form = new ConnectionForm(CurrentChat.Session.ClientId);
    var shake = new FieldShake();
    return new ConnectionParts
    {
      Text = text,
      GuideText = new GuideText(vm.L),
      Form = form,
      Shake = shake,
      Commands = new ConnectionCommands(form, text, vm.Notice, shake.Shake),
      Session = ConnectionStatus.Poll(vm),
      Guide = new GuideState(form.Holds.Value),
    };
  }
}

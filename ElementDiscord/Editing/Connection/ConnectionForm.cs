using ElementDiscord.Discord.Auth;
using ElementDiscord.Session;
using ElementUI;

namespace ElementDiscord.Editing.Connection;

// The app field's own state. Never part of undo.
internal sealed class ConnectionForm
{
  public State<string> Input { get; }

  // Whether the field holds an app's ID, so Sign in can be pressed.
  public State<bool> Holds { get; }

  public ConnectionForm(string clientId)
  {
    Input = new State<string>(clientId);
    Holds = new State<bool>(DiscordApp.ClientId(clientId) != null);
  }

  public void Type(string text) => Holds.Value = DiscordApp.ClientId(text) != null;

  // Puts the ID found in what was copied into the field; false when there is none.
  public bool Paste(string copied)
  {
    if (DiscordApp.ClientId(copied) is not { } found)
      return false;
    Input.Value = found;
    Holds.Value = true;
    return true;
  }

  public bool SignIn(IChatSession session)
  {
    if (!session.SignIn(Input.Value))
      return false;
    Input.Value = session.ClientId;
    return true;
  }
}

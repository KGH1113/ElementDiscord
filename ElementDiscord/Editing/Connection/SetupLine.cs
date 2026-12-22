using ElementDiscord.Chat;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Connection;

// While signed out: the two things a player's own Discord app needs, made and pointed at this device.
internal static class SetupLine
{
  public static View Body(ConnectionStatus session, ConnectionCommands commands, ConnectionText text)
  {
    Polled<bool> active = session.Active;
    return If(
      () => !active.Value,
      () =>
        HStack(
            8,
            ChatChrome.SmallButton(text.OpenPortal, commands.OpenPortal).Hint(text.OpenPortalHint),
            ChatChrome.SmallButton(text.CopyRedirect, commands.CopyRedirect).Hint(text.CopyRedirectHint),
            Spacer()
          )
          .Padding(new Insets(0, 44, 8, 14))
          .Frame(maxWidth: float.PositiveInfinity, height: ChatChrome.LineHeight)
    );
  }
}

using ElementDiscord.Chat;
using ElementDiscord.Overlay.Look;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Connection;

// The bar while signed in: the channel, which opens the list of them, what it is doing, and Sign out.
internal static class ConnectedSource
{
  public static View Body(ConnectionStatus session, ConnectionCommands commands, ConnectionText text)
  {
    Polled<ConnectionState> status = session.State;
    Polled<string> channel = session.Channel;
    Polled<bool> chat = session.HasChat;
    Polled<int> pictures = session.Pictures;
    Polled<bool> unopened = session.UnopenedVoice;
    State<bool> open = new(false);
    return HStack(
      8,
      HStack(
          9,
          If(
            () => status.Value != ConnectionState.SigningIn,
            () =>
              Button(
                  HStack(
                    9,
                    Text(() => ChatWords.Name(text.Channel(channel.Value), pictures.Value)).RichText().Font(Font.Caption.Sized(13)).LineLimit(1),
                    ChatChrome.OpensMark()
                  ),
                  () => open.Value = !open.Value
                )
                .Frame(height: 34)
                .Hint(text.ChannelHint)
                .Disabled(() => !ConnectionRules.CanChoose(status.Value))
                .Popover(open.ToBinding(), () => ChannelList.Body(session, commands, text, () => open.Value = false, 520, 380))
          ),
          Text(() => text.Doing(status.Value, chat.Value, unopened.Value))
            .Font(Font.Caption.Sized(13))
            .Foreground(Colors.Muted)
            .LineLimit(1)
            .LayoutPriority(1)
        )
        .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
      If(
        () => status.Value == ConnectionState.SigningIn,
        () => ChatChrome.BarButton(text.Cancel, commands.SignOut),
        () => ChatChrome.BarButton(text.SignOut, commands.SignOut)
      )
    );
  }
}

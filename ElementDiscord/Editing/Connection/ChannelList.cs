using System;
using ElementDiscord.Chat;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Connection;

// The player's servers, and beside them the text channels of the one picked, as Discord itself lays them out.
internal static class ChannelList
{
  private const float Height = 340,
    ServersWidth = 210,
    ChannelsWidth = 250;

  private static readonly NamedItem[] None = Array.Empty<NamedItem>();

  public static View Body(ConnectionStatus session, ConnectionCommands commands, ConnectionText text, Action close)
  {
    Polled<NamedItem[]> servers = session.Servers;
    Polled<NamedItem[]> channels = session.Channels;
    Polled<string> server = session.Server;
    Polled<string> chosen = session.ChannelId;
    return HStack(
        6,
        VAlignment.Top,
        ScrollView(
            VStack(
              2,
              HAlignment.Leading,
              ForEach(
                () => servers.Value,
                item => item.Id,
                item => Row(item, "", server, () => commands.Browse(item.Value))
              )
            )
          )
          .Frame(width: ServersWidth, height: Height),
        ZStack(
            Alignment.TopLeading,
            ScrollView(
              VStack(
                2,
                HAlignment.Leading,
                ForEach(
                  () => Listed(channels.Value),
                  item => item.Id,
                  item =>
                    Row(
                      item,
                      "# ",
                      chosen,
                      () =>
                      {
                        commands.Choose(item.Value);
                        close();
                      }
                    )
                )
              )
            ),
            If(
              () => server.Value.Length != 0 && channels.Value != null && channels.Value.Length == 0,
              () => Text(text.NoChannels).Font(Font.Caption.Sized(13)).Foreground(Colors.Muted).Padding(10)
            )
          )
          .Frame(width: ChannelsWidth, height: Height)
      )
      .Padding(4);
  }

  private static View Row(ItemSlot<NamedItem> item, string mark, Polled<string> picked, Action choose) =>
    Button(
        Text(() => mark + item.Value.Name)
          .Font(Font.Caption.Sized(13))
          .LineLimit(1)
          .Foreground(() => picked.Value == item.Value.Id ? Colors.Accent : Colors.Foreground)
          .Frame(maxWidth: float.PositiveInfinity, height: 32, alignment: Alignment.Leading),
        choose,
        ButtonStyle.Plain
      )
      .ButtonStyle(
        new ButtonSurfaceStyle(
          () => picked.Value == item.Value.Id ? ChatChrome.Picked : ChatChrome.None,
          8,
          new Insets(0, 10)
        )
      );

  [Pure]
  private static NamedItem[] Listed(NamedItem[] items) => items ?? None;
}

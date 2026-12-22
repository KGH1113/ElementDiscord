using System;
using ElementDiscord.Chat;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Pictures;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Connection;

// Laid out as Discord itself: a darker sidebar of servers, and beside it the text channels of the one picked under
// that server's name.
internal static class ChannelList
{
  private const float SidebarWidth = 220,
    HeadHeight = 46,
    RowHeight = 34,
    IconSide = 28;

  private static readonly NamedItem[] None = Array.Empty<NamedItem>();
  private static readonly UiColor Letter = UnityEngine.Color.white;

  public static View Body(
    ConnectionStatus session,
    ConnectionCommands commands,
    ConnectionText text,
    Action close,
    float width,
    float height
  ) =>
    HStack(
        0,
        VAlignment.Top,
        Sidebar(session, commands, text, height),
        Rectangle().Fill(ChatChrome.Hair).Frame(width: 1, height: height),
        Channels(session, commands, text, close, width - SidebarWidth - 1, height)
      )
      .Frame(width: width, height: height)
      .Background(Rectangle().Fill(ChatChrome.Bar))
      .ClipShape(RoundedRectangle(10))
      .Overlay(RoundedRectangle(10).Stroke(ChatChrome.Hair, 1).AllowsHitTesting(false));

  private static View Sidebar(ConnectionStatus session, ConnectionCommands commands, ConnectionText text, float height)
  {
    Polled<NamedItem[]> servers = session.Servers;
    Polled<string> server = session.Server;
    Polled<int> pictures = session.Pictures;
    return VStack(
        0,
        HAlignment.Leading,
        Head(Text(text.Servers).Foreground(Colors.Muted)),
        ScrollView(
            VStack(
                2,
                HAlignment.Leading,
                ForEach(() => servers.Value, item => item.Id, item => Server(item, server, pictures, commands))
              )
              .Padding(8)
          )
          .Frame(width: SidebarWidth, height: height - HeadHeight)
      )
      .Frame(width: SidebarWidth, height: height)
      .Background(Rectangle().Fill(ChatChrome.Well));
  }

  private static View Channels(
    ConnectionStatus session,
    ConnectionCommands commands,
    ConnectionText text,
    Action close,
    float width,
    float height
  )
  {
    Polled<NamedItem[]> servers = session.Servers;
    Polled<NamedItem[]> channels = session.Channels;
    Polled<string> server = session.Server;
    Polled<string> chosen = session.ChannelId;
    Polled<int> pictures = session.Pictures;
    return VStack(
      0,
      HAlignment.Leading,
      Head(Text(() => ChatWords.Name(NameOf(servers.Value, server.Value), pictures.Value)).RichText()),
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
                    Channel(
                      item,
                      chosen,
                      pictures,
                      () =>
                      {
                        commands.Choose(item.Value);
                        close();
                      }
                    )
                )
              )
              .Padding(8)
          ),
          If(
            () => server.Value.Length != 0 && channels.Value != null && channels.Value.Length == 0,
            () => Text(text.NoChannels).Font(Font.Caption.Sized(13)).Foreground(Colors.Muted).Padding(18)
          )
        )
        .Frame(width: width, height: height - HeadHeight)
    );
  }

  private static View Head(View words) =>
    VStack(
      0,
      words
        .Font(Font.Caption.Sized(14))
        .LineLimit(1)
        .Padding(new Insets(0, 18))
        .Frame(maxWidth: float.PositiveInfinity, height: HeadHeight - 1, alignment: Alignment.Leading),
      Rectangle().Fill(ChatChrome.Hair).Frame(maxWidth: float.PositiveInfinity, height: 1)
    );

  private static View Server(
    ItemSlot<NamedItem> item,
    Polled<string> picked,
    Polled<int> pictures,
    ConnectionCommands commands
  ) =>
    Row(
      HStack(
        10,
        Icon(item, picked, pictures),
        Text(() => ChatWords.Name(item.Value.Name, pictures.Value))
          .RichText()
          .Font(Font.Caption.Sized(13))
          .LineLimit(1)
          .Foreground(() => picked.Value == item.Value.Id ? Colors.Foreground : Colors.Muted)
      ),
      item,
      picked,
      RowHeight + 6,
      () => commands.Browse(item.Value)
    );

  // Its picture, or its first letter as Discord has it for a server without one.
  private static View Icon(ItemSlot<NamedItem> item, Polled<string> picked, Polled<int> pictures) =>
    If(
        () => CurrentPictures.Icon(item.Value.Icon, pictures.Value) != null,
        () =>
          Image(() => CurrentPictures.Icon(item.Value.Icon, pictures.Value), ContentMode.Fill)
            .Frame(width: IconSide, height: IconSide)
            .ClipShape(RoundedRectangle(9)),
        () =>
          ZStack(
            RoundedRectangle(9).Fill(() => picked.Value == item.Value.Id ? ChatRowStyle.Blurple : ChatChrome.Raised),
            Text(() => ChatRowStyle.Letter(item.Value.Name))
              .Font(Font.Caption.Sized(13))
              .Foreground(Letter)
              .LineLimit(1)
          )
      )
      .Frame(width: IconSide, height: IconSide);

  private static View Channel(ItemSlot<NamedItem> item, Polled<string> picked, Polled<int> pictures, Action choose) =>
    Row(
      HStack(
        8,
        If(
            () => item.Value.Voice,
            ChatChrome.SpeakerMark,
            () => Text("#").Font(Font.Caption.Sized(16)).Foreground(Colors.Muted).LineLimit(1)
          )
          .Frame(width: 16),
        Text(() => ChatWords.Name(item.Value.Name, pictures.Value))
          .RichText()
          .Font(Font.Caption.Sized(14))
          .LineLimit(1)
          .Foreground(() => picked.Value == item.Value.Id ? Colors.Accent : Colors.Foreground)
      ),
      item,
      picked,
      RowHeight,
      choose
    );

  private static View Row(View content, ItemSlot<NamedItem> item, Polled<string> picked, float height, Action choose) =>
    Button(
        content.Frame(maxWidth: float.PositiveInfinity, height: height, alignment: Alignment.Leading),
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

  [Pure]
  private static string NameOf(NamedItem[] items, string id)
  {
    foreach (NamedItem item in items)
      if (item.Id == id)
        return item.Name;
    return "";
  }
}

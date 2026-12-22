using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>The top of the panel: a hash and the channel's name, its server beside it when players want it, over a thin line.</summary>
internal static class ChannelHeader
{
  // The channel stands at the side the messages do, and its server beside it.
  public static View Body(ElementContext<ChatSettings> e, Polled<string> channel, Polled<string> server, Polled<int> pictures, bool right)
  {
    View name = HStack(
        0,
        Edged(e, Text("#").LineLimit(1).Foreground(() => e.Settings.TimeColor)),
        Edged(e, Text(() => ChatWords.Name(channel.Value, pictures.Value)).RichText().LineLimit(1).Foreground(() => e.Settings.NameColor))
          .Padding(() => new Insets(0, ChatMeasures.Between(e.Settings.FontSize), 0, 0))
      )
      .LayoutPriority(1);
    View home = If(
      () => e.Settings.ShowServer && server.Value.Length > 0,
      () =>
        Edged(e, Text(() => ChatWords.Name(server.Value, pictures.Value)).RichText().LineLimit(1).Foreground(() => e.Settings.TimeColor))
          .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.SmallSize(e.Settings.FontSize)))
          .Padding(() => Beside(right, ChatMeasures.Between(e.Settings.FontSize) * 1.5f))
    );
    return VStack(
      0,
      HAlignment.Leading,
      (right ? HStack(0, home, name) : HStack(0, name, home))
        .Padding(() =>
          new Insets(
            ChatMeasures.Between(e.Settings.FontSize) * 1.25f,
            ChatMeasures.Pad(e.Settings.FontSize, true)
          )
        )
        .Frame(maxWidth: float.PositiveInfinity, alignment: right ? Alignment.Trailing : Alignment.Leading),
      Rectangle()
        .Fill(() => e.Settings.TimeColor)
        .Opacity(.22f)
        .Frame(maxWidth: float.PositiveInfinity, height: 1)
    );
  }

  [ElementUI.Pure]
  private static Insets Beside(bool right, float room) => right ? new Insets(0, 0, 0, room) : new Insets(0, room, 0, 0);

  private static View Edged(ElementContext<ChatSettings> e, View words) => ChatEdge.Around(e, words);
}

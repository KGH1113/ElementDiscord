using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>The top of the panel: a hash and the channel's name, over a thin line.</summary>
internal static class ChannelHeader
{
  public static View Body(ElementContext<ChatSettings> e, Polled<string> channel) =>
    VStack(
      0,
      HAlignment.Leading,
      HStack(
          0,
          Edged(e, Text("#").LineLimit(1).Foreground(() => e.Settings.TimeColor)),
          Edged(e, Text(() => channel.Value).LineLimit(1).Foreground(() => e.Settings.NameColor))
            .Padding(() => new Insets(0, 0, 0, ChatMeasures.Between(e.Settings.FontSize)))
        )
        .Padding(() =>
          new Insets(
            ChatMeasures.Between(e.Settings.FontSize) * 1.25f,
            ChatMeasures.Pad(e.Settings.FontSize, true)
          )
        ),
      Rectangle()
        .Fill(() => e.Settings.TimeColor)
        .Opacity(.22f)
        .Frame(maxWidth: float.PositiveInfinity, height: 1)
    );

  private static View Edged(ElementContext<ChatSettings> e, View words) => ChatEdge.Around(e, words);
}

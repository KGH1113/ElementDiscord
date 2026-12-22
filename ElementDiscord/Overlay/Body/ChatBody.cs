using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementDiscord.Session;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>
/// The channel as Discord draws it: one panel, the channel's name on top, and
/// the newest messages one under another with the latest at the bottom. One
/// person's messages stand under one picture, name and time.
/// </summary>
/// <remarks>
/// The element keeps its width; its height follows the messages. Without a
/// message nothing is drawn. A frame without a new message costs one poll that
/// compares references (<see cref="ChatPoll"/>), and a new message rewrites one
/// row and moves the others (<see cref="ChatSlots"/>).
/// </remarks>
internal static class ChatBody
{
  public static View Body(ElementContext<ChatSettings> e, ChatStage stage)
  {
    ChatPoll poll = new(stage);
    Polled<ChatShown> shown = e.Poll(() => poll.Read(e.Settings, e.IsPreview, e.Korean));
    Polled<int> pictures = e.Poll(() => CurrentPictures.Revision);
    Polled<string> channel = e.Poll(() => ChannelOf(e.IsPreview, e.Korean));
    ChatLineHeights heights = new();
    return If(
        () => shown.Value.Count > 0,
        () => Panel(e, shown, channel, pictures, heights)
      )
      .Background(heights.Sizers(), Alignment.TopLeading)
      .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.Size(e.Settings.FontSize)))
      .Frame(
        width: () => ChatMeasures.Width(e.Settings.Width),
        minHeight: () => 1f,
        alignment: Alignment.BottomLeading
      );
  }

  // A replay does not say which channel its messages are from, and the one read now may be another.
  private static string ChannelOf(bool preview, bool korean) =>
    CurrentChat.Session.Playing ? ""
    : CurrentChat.Session.ChannelName is { Length: > 0 } name ? name
    : preview ? ChatSamples.Channel(korean)
    : "";

  private static View Panel(
    ElementContext<ChatSettings> e,
    Polled<ChatShown> shown,
    Polled<string> channel,
    Polled<int> pictures,
    ChatLineHeights heights
  ) =>
    VStack(
        0,
        HAlignment.Leading,
        If(() => e.Settings.ShowChannel && channel.Value.Length > 0, () => ChannelHeader.Body(e, channel)),
        // How a row is built depends on these; everything else follows the settings in place.
        Switch(
          () => Mode(e.Settings.Density, e.Settings.Lines),
          mode =>
          {
            var rows = new ChatRowView(e, heights, pictures, mode / 16, mode % 16 == ChatDensity.Compact);
            return VStack(0, HAlignment.Leading, ForEach(() => shown.Value.Rows, row => row.Key, row => rows.Row(row)))
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
              .Padding(() =>
                new Insets(
                  ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel),
                  ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel) * .5f
                )
              );
          }
        )
      )
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .Background(Backdrop(e));

  [ElementUI.Pure]
  private static int Mode(int density, int lines) =>
    ChatMeasures.Lines(lines) * 16 + (density == ChatDensity.Compact ? ChatDensity.Compact : ChatDensity.Cozy);

  // A shape's corners are fixed when it is made, so each rounding players pick is a shape of its own.
  private static View Backdrop(ElementContext<ChatSettings> e) =>
    Switch(
      () => ChatMeasures.Corner(e.Settings.ShowPanel, e.Settings.Rounding),
      corner => corner < 0 ? ZStack() : RoundedRectangle(corner).Fill(() => e.Settings.PanelColor)
    );
}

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
/// The element keeps its width, and its height too unless players let it follow
/// the messages (<see cref="ChatPane"/>). Without a message nothing is drawn. A frame without a new message costs one poll that
/// compares references (<see cref="ChatPoll"/>), and a new message rewrites one
/// row and moves the others (<see cref="ChatSlots"/>).
/// </remarks>
internal static class ChatBody
{
  // What decides how a row is built, as bits of the mode the rows are built again for.
  private const int CompactBit = 1,
    RightBit = 2,
    LinesStep = 4;

  public static View Body(ElementContext<ChatSettings> e, ChatStage stage)
  {
    ChatPoll poll = new(stage);
    Polled<ChatShown> shown = e.Poll(() => poll.Read(e.Settings, e.IsPreview, e.Korean));
    Polled<string> server = e.Poll(() => ServerOf(e.IsPreview, e.Korean));
    Polled<int> pictures = e.Poll(() => CurrentPictures.Revision);
    Polled<string> channel = e.Poll(() => ChannelOf(e.IsPreview, e.Korean));
    ChatLineHeights heights = new();
    return If(
        () => shown.Value.Count > 0,
        () => Panel(e, shown, channel, server, pictures, heights)
      )
      .Background(heights.Sizers(), Alignment.TopLeading)
      .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.Size(e.Settings.FontSize)))
      .Frame(
        width: () => ChatMeasures.Width(e.Settings.Width),
        height: () => e.Settings.FixedHeight ? ChatMeasures.Height(e.Settings.Height) : float.NaN,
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

  private static string ServerOf(bool preview, bool korean) =>
    CurrentChat.Session.Playing ? ""
    : CurrentChat.Session.ServerName is { Length: > 0 } name ? name
    : preview && CurrentChat.Session.ChannelName.Length == 0 ? ChatSamples.Server(korean)
    : "";

  private static View Panel(
    ElementContext<ChatSettings> e,
    Polled<ChatShown> shown,
    Polled<string> channel,
    Polled<string> server,
    Polled<int> pictures,
    ChatLineHeights heights
  )
  {
    var pane = new ChatPane(e);
    // What the header and the panel's own edges take from the element's height.
    State<float> header = new(0);
    State<float> head = new(0);
    return VStack(
        0,
        HAlignment.Leading,
        If(() => e.Settings.ShowChannel && channel.Value.Length > 0, () => Switch(() => e.Settings.Align == 1, right => ChannelHeader.Body(e, channel, server, pictures, right)))
          .OnGeometryChange(frame => header.Value = frame.Height),
        // How a row is built depends on these; everything else follows the settings in place.
        Switch(
          () => Mode(e.Settings.Density, e.Settings.Lines, e.Settings.LimitLines, e.Settings.Align),
          mode =>
          {
            bool right = (mode & RightBit) != 0;
            var rows = new ChatRowView(
              e,
              heights,
              pictures,
              pane,
              head,
              mode / LinesStep,
              (mode & CompactBit) != 0,
              right
            );
            HAlignment side = right ? HAlignment.Trailing : HAlignment.Leading;
            View column = VStack(0, side, ForEach(() => shown.Value.Rows, row => row.Key, row => rows.Row(row)))
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading);
            // The room above the messages goes with them, so what is cut off is cut at the header's line.
            return pane
              .Body(
                column.Padding(() => new Insets(ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel), 0, 0, 0)),
                head,
                right
              )
              .Padding(() =>
                new Insets(
                  0,
                  ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel) * .5f,
                  ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel),
                  ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel) * .5f
                )
              );
          }
        )
      )
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .OnChange(
        () => header.Value + ChatMeasures.Pad(e.Settings.FontSize, e.Settings.ShowPanel),
        taken => head.Value = taken,
        initial: true
      )
      .Background(Backdrop(e));
  }

  [ElementUI.Pure]
  private static int Mode(int density, int lines, bool limit, int align) =>
    ChatMeasures.Lines(lines, limit) * LinesStep
    | (density == ChatDensity.Compact ? CompactBit : 0)
    | (align == 1 ? RightBit : 0);

  // A shape's corners are fixed when it is made, so each rounding players pick is a shape of its own.
  private static View Backdrop(ElementContext<ChatSettings> e) =>
    Switch(
      () => ChatMeasures.Corner(e.Settings.ShowPanel, e.Settings.Rounding),
      corner => corner < 0 ? ZStack() : RoundedRectangle(corner).Fill(() => e.Settings.PanelColor)
    );
}

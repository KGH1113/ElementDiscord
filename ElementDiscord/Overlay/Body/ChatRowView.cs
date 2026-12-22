using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>One message in Discord's cozy or compact layout. Everything it shows follows its row and the settings.</summary>
internal sealed class ChatRowView
{
  private readonly ElementContext<ChatSettings> _element;
  private readonly ChatLineHeights _heights;
  private readonly Polled<int> _pictures;
  private readonly int _lines;
  private readonly bool _compact;
  private readonly bool _right;
  private readonly ChatPane _pane;
  private readonly State<float> _head;

  public ChatRowView(
    ElementContext<ChatSettings> element,
    ChatLineHeights heights,
    Polled<int> pictures,
    ChatPane pane,
    State<float> head,
    int lines,
    bool compact,
    bool right
  )
  {
    _element = element;
    _heights = heights;
    _pictures = pictures;
    _pane = pane;
    _head = head;
    _lines = lines;
    _compact = compact;
    _right = right;
  }

  private HAlignment Side => _right ? HAlignment.Trailing : HAlignment.Leading;
  private Alignment Top => _right ? Alignment.TopTrailing : Alignment.TopLeading;
  private Alignment Middle => _right ? Alignment.Trailing : Alignment.Leading;

  // Room on the side a message starts from.
  [ElementUI.Pure]
  private static Insets Before(bool right, float room) => right ? new Insets(0, 0, 0, room) : new Insets(0, room, 0, 0);

  // Without a message it takes no room.
  public View Row(ItemSlot<ChatRow> row) => If(() => row.Value.Shown, () => _pane.Fading(Shown(row), _head));

  private View Shown(ItemSlot<ChatRow> row) =>
    (_compact ? Compact(row) : Cozy(row))
      .Padding(() => ChatMeasures.RowPadding(_element.Settings.FontSize))
      .Frame(maxWidth: float.PositiveInfinity, alignment: Middle)
      .Background(If(() => row.Value.Mentioned && _element.Settings.MarkMentions, Mark))
      .Padding(() =>
        new Insets(
          ChatMeasures.Above(row.Value, _element.Settings.Spacing, _element.Settings.FontSize, _compact),
          0,
          0,
          0
        )
      );

  // The picture hangs over the room the words leave at their start, so a message of one line is no taller for it
  // than Discord's: the row is as tall as the picture at least.
  private View Cozy(ItemSlot<ChatRow> row) =>
    VStack(0, Side, If(() => row.Value.Starts && _element.Settings.ShowNames, () => Head(row)), Message(row), Media(row), Cards(row))
      .Padding(() => Before(_right, ChatMeasures.Indent(_element.Settings.FontSize, _element.Settings.ShowAvatars)))
      .Frame(
        minHeight: () =>
          row.Value.Starts && _element.Settings.ShowAvatars ? ChatMeasures.Avatar(_element.Settings.FontSize) : 0f,
        alignment: Top
      )
      .Overlay(
        If(
          () => row.Value.Starts && _element.Settings.ShowAvatars,
          () => AvatarView.Body(_element, row, _pictures)
        ),
        Top
      );

  // The name stands beside the picture, on whichever side that is.
  private View Head(ItemSlot<ChatRow> row)
  {
    View name = Edged(Text(() => ChatWords.Name(row.Value.Name, _pictures.Value)))
      .RichText()
      .LineLimit(1)
      .Foreground(() => ChatRowStyle.NameInk(row.Value.Line, _element.Settings));
    View tag = If(() => row.Value.App, Tag);
    View time = If(() => _element.Settings.ShowTimes, () => Time(row));
    return _right ? HStack(0, VAlignment.Center, time, tag, name) : HStack(0, VAlignment.Center, name, tag, time);
  }

  private View Time(ItemSlot<ChatRow> row) =>
    Edged(Text(() => ChatWords.Time(row.Value.Line, _element.Korean)))
      .Font(() => ElementUI.Font.Custom(_element.Settings.Font, ChatMeasures.SmallSize(_element.Settings.FontSize)))
      .Foreground(() => _element.Settings.TimeColor)
      .LineLimit(1)
      .Padding(() => Before(_right, ChatMeasures.Between(_element.Settings.FontSize)))
      .LayoutPriority(1);

  // Discord's tag on what an app wrote.
  private View Tag() =>
    Text(() => _element.Korean ? "앱" : "APP")
      .Font(() => ElementUI.Font.Custom(_element.Settings.Font, ChatMeasures.TagSize(_element.Settings.FontSize)))
      .Foreground(UnityEngine.Color.white)
      .LineLimit(1)
      .Padding(() => ChatMeasures.TagPadding(_element.Settings.FontSize))
      .Background(RoundedRectangle(ChatMeasures.TagCorner).Fill(ChatRowStyle.Blurple))
      .Padding(() => Before(_right, ChatMeasures.Between(_element.Settings.FontSize)))
      .LayoutPriority(1);

  private View Message(ItemSlot<ChatRow> row) =>
    If(
      () => row.Value.HasWords(_element.Settings.ShowPictures, _element.Settings.ShowCards),
      () =>
        Lines(
          Edged(
            Text(() =>
              ChatWords.Message(
                row.Value.Line,
                _element.Korean,
                _element.Settings.TimeColor,
                _element.Settings.MentionColor,
                _element.Settings.ShowPictures,
                _element.Settings.ShowCards,
                _pictures.Value
              )
            )
          )
        )
    );

  private View Media(ItemSlot<ChatRow> row) =>
    If(
      () => row.Value.HasMedia && _element.Settings.ShowPictures,
      () => MediaView.Body(_element, row, _pictures, _compact)
    );

  private View Cards(ItemSlot<ChatRow> row) =>
    If(
      () => row.Value.HasCards && _element.Settings.ShowCards,
      () =>
      {
        var cards = new CardView(_element, _heights, _pictures, _lines, _compact);
        return VStack(0, Side, ForEach(() => CardSlot.Of(row.Value.Line), card => card.Index, card => cards.Body(card)));
      }
    );

  private View Compact(ItemSlot<ChatRow> row) => VStack(0, Side, Run(row), Media(row), Cards(row));

  private View Run(ItemSlot<ChatRow> row) =>
    Lines(
      Edged(
        Text(() =>
          ChatWords.Run(
            row.Value.Line,
            _element.Korean,
            _element.Settings.ShowTimes,
            _element.Settings.ShowNames,
            _element.Settings.TimeColor,
            ChatRowStyle.NameInk(row.Value.Line, _element.Settings),
            _element.Settings.MentionColor,
            _element.Settings.ShowPictures,
            _element.Settings.ShowCards,
            _pictures.Value
          )
        )
      )
    );

  private View Edged(View words) => ChatEdge.Around(_element, words);

  // Cut with an ellipsis after the lines players allow.
  private View Lines(View words) =>
    words
      .RichText()
      .Foreground(() => _element.Settings.TextColor)
      .LineLimit(_lines)
      .TextAlignment(_right ? TextAlign.Trailing : TextAlign.Leading)
      .Frame(
        maxHeight: () =>
          ChatMeasures.LinesLimit(_lines, _heights.One.Value, _heights.Two.Value, _element.Settings.FontSize),
        alignment: Top
      );

  private View Mark() =>
    ZStack(
      Middle,
      Rectangle().Fill(ChatRowStyle.MentionFill),
      Rectangle()
        .Fill(ChatRowStyle.MentionBar)
        .Frame(width: () => ChatMeasures.MarkWidth(_element.Settings.FontSize), maxHeight: () => float.PositiveInfinity)
    );
}

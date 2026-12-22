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

  public ChatRowView(
    ElementContext<ChatSettings> element,
    ChatLineHeights heights,
    Polled<int> pictures,
    int lines,
    bool compact
  )
  {
    _element = element;
    _heights = heights;
    _pictures = pictures;
    _lines = lines;
    _compact = compact;
  }

  // Fainter at the top of a full element. Without a message it takes no room.
  public View Row(ItemSlot<ChatRow> row) =>
    If(
      () => row.Value.Shown,
      () =>
        (_compact ? Compact(row) : Cozy(row))
          .Padding(() => ChatMeasures.RowPadding(_element.Settings.FontSize))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
          .Background(If(() => row.Value.Mentioned && _element.Settings.MarkMentions, Mark))
          .Opacity(() => ChatRowStyle.Opacity(row.Value.Dim))
          .Padding(() =>
            new Insets(
              ChatMeasures.Above(row.Value, _element.Settings.Spacing, _element.Settings.FontSize, _compact),
              0,
              0,
              0
            )
          )
    );

  // The picture hangs over the room the words leave at their start, so a message of one line is no taller for it
  // than Discord's: the row is as tall as the picture at least.
  private View Cozy(ItemSlot<ChatRow> row) =>
    VStack(0, HAlignment.Leading, If(() => row.Value.Starts && _element.Settings.ShowNames, () => Head(row)), Message(row), Media(row))
      .Padding(() =>
        new Insets(0, ChatMeasures.Indent(_element.Settings.FontSize, _element.Settings.ShowAvatars), 0, 0)
      )
      .Frame(
        minHeight: () =>
          row.Value.Starts && _element.Settings.ShowAvatars ? ChatMeasures.Avatar(_element.Settings.FontSize) : 0f,
        alignment: Alignment.TopLeading
      )
      .Overlay(
        If(
          () => row.Value.Starts && _element.Settings.ShowAvatars,
          () => AvatarView.Body(_element, row, _pictures)
        ),
        Alignment.TopLeading
      );

  private View Head(ItemSlot<ChatRow> row) =>
    HStack(
      0,
      VAlignment.Center,
      Edged(Text(() => ChatWords.Name(row.Value.Name, _pictures.Value)))
        .RichText()
        .LineLimit(1)
        .Foreground(() => ChatRowStyle.NameInk(row.Value.Line, _element.Settings)),
      If(() => row.Value.App, Tag),
      If(
        () => _element.Settings.ShowTimes,
        () =>
          Edged(Text(() => ChatWords.Time(row.Value.Line, _element.Korean)))
            .Font(() =>
              ElementUI.Font.Custom(_element.Settings.Font, ChatMeasures.SmallSize(_element.Settings.FontSize))
            )
            .Foreground(() => _element.Settings.TimeColor)
            .LineLimit(1)
            .Padding(() => new Insets(0, ChatMeasures.Between(_element.Settings.FontSize), 0, 0))
            .LayoutPriority(1)
      )
    );

  // Discord's tag on what an app wrote.
  private View Tag() =>
    Text(() => _element.Korean ? "앱" : "APP")
      .Font(() => ElementUI.Font.Custom(_element.Settings.Font, ChatMeasures.TagSize(_element.Settings.FontSize)))
      .Foreground(UnityEngine.Color.white)
      .LineLimit(1)
      .Padding(() => ChatMeasures.TagPadding(_element.Settings.FontSize))
      .Background(RoundedRectangle(ChatMeasures.TagCorner).Fill(ChatRowStyle.Blurple))
      .Padding(() => new Insets(0, ChatMeasures.Between(_element.Settings.FontSize), 0, 0))
      .LayoutPriority(1);

  private View Message(ItemSlot<ChatRow> row) =>
    If(
      () => row.Value.HasWords(_element.Settings.ShowPictures),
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

  private View Compact(ItemSlot<ChatRow> row) => VStack(0, HAlignment.Leading, Run(row), Media(row));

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
      .Frame(
        maxHeight: () =>
          ChatMeasures.LinesLimit(_lines, _heights.One.Value, _heights.Two.Value, _element.Settings.FontSize),
        alignment: Alignment.TopLeading
      );

  private View Mark() =>
    ZStack(
      Alignment.Leading,
      Rectangle().Fill(ChatRowStyle.MentionFill),
      Rectangle()
        .Fill(ChatRowStyle.MentionBar)
        .Frame(width: () => ChatMeasures.MarkWidth(_element.Settings.FontSize), maxHeight: () => float.PositiveInfinity)
    );
}

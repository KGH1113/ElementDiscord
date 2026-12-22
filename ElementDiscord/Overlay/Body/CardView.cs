using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>
/// A card as Discord draws it: a colored bar at the side of a frame, and in it whose it is, a title, the words, small
/// headings, a picture and a foot. It reads from the left whichever side messages sit on.
/// </summary>
internal sealed class CardView
{
  private readonly ElementContext<ChatSettings> _element;
  private readonly ChatLineHeights _heights;
  private readonly Polled<int> _pictures;
  private readonly int _lines;
  private readonly bool _compact;

  public CardView(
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

  public View Body(ItemSlot<CardSlot> card) =>
    VStack(
        0,
        HAlignment.Leading,
        // The small picture stands beside the words; the large one under both.
        HStack(
          0,
          VAlignment.Top,
          Column(card),
          If(() => card.Value.Thumbnail != null, () => Thumbnail(card)).LayoutPriority(1)
        ),
        ForEach(
          () => MediaTile.One(card.Value.Image),
          tile => tile.Index,
          tile => Part(MediaView.Tile(_element, tile, _pictures, _compact, inCard: true))
        ),
        If(() => card.Value.HasFoot, () => Part(Foot(card)))
      )
      .Padding(() => ChatMeasures.CardPadding(_element.Settings.FontSize))
      .Background(Frame(card))
      .TextAlignment(TextAlign.Leading)
      .Padding(() => new Insets(ChatMeasures.MediaGap(_element.Settings.FontSize), 0, 0, 0));

  private View Column(ItemSlot<CardSlot> card) =>
    VStack(
      0,
      HAlignment.Leading,
      If(
        () => card.Value.Author.Length != 0,
        () =>
          Part(
            HStack(
              0,
              If(() => card.Value.AuthorIcon.Length != 0, () => Icon(Image(() => CurrentPictures.Round(card.Value.AuthorIcon, _pictures.Value), ContentMode.Fill))),
              Small(Text(() => ChatWords.Card(card.Value.Author, _element.Settings.MentionColor, _pictures.Value)))
                .LineLimit(1)
                .Foreground(() => _element.Settings.NameColor)
            )
          )
      ),
      If(
        () => card.Value.Title.Length != 0,
        () =>
          Part(
            Words(Text(() => ChatWords.Card(card.Value.Title, _element.Settings.MentionColor, _pictures.Value)))
              .Foreground(() => _element.Settings.NameColor)
          )
      ),
      If(
        () => card.Value.Text.Length != 0,
        () =>
          Part(
            Limited(Words(Text(() => ChatWords.Card(card.Value.Text, _element.Settings.MentionColor, _pictures.Value))))
              .Foreground(() => _element.Settings.TextColor)
          )
      ),
      ForEach(() => FieldSlot.Of(card.Value.Fields), field => field.Index, Field)
    );

  private View Field(ItemSlot<FieldSlot> field) =>
    Part(
      VStack(
        0,
        HAlignment.Leading,
        Small(Text(() => ChatWords.Card(field.Value.Name, _element.Settings.MentionColor, _pictures.Value)))
          .Foreground(() => _element.Settings.NameColor),
        Limited(Words(Text(() => ChatWords.Card(field.Value.Value, _element.Settings.MentionColor, _pictures.Value))))
          .Foreground(() => _element.Settings.TextColor)
      )
    );

  private View Foot(ItemSlot<CardSlot> card) =>
    HStack(
      0,
      If(() => card.Value.FootIcon.Length != 0, () => Icon(Image(() => CurrentPictures.Round(card.Value.FootIcon, _pictures.Value), ContentMode.Fill))),
      Small(
          Text(() => ChatWords.CardFoot(card.Value.Card, _element.Korean, _element.Settings.MentionColor, _pictures.Value))
        )
        .Foreground(() => _element.Settings.TimeColor)
    );

  private View Icon(View picture) =>
    picture
      .Frame(
        width: () => ChatMeasures.CardIcon(_element.Settings.FontSize),
        height: () => ChatMeasures.CardIcon(_element.Settings.FontSize)
      )
      .Padding(() => new Insets(0, 0, 0, ChatMeasures.Between(_element.Settings.FontSize)))
      .LayoutPriority(1);

  private View Thumbnail(ItemSlot<CardSlot> card) =>
    Image(() => CurrentPictures.Media(card.Value.Thumbnail, _pictures.Value), ContentMode.Fit)
      .Frame(
        width: () => ChatMeasures.CardThumbnail(_element.Settings.FontSize),
        height: () => ChatMeasures.CardThumbnail(_element.Settings.FontSize)
      )
      .Padding(() =>
        new Insets(ChatMeasures.MediaGap(_element.Settings.FontSize), ChatMeasures.Between(_element.Settings.FontSize), 0, 0)
      );

  // Between a part and the one above it.
  private View Part(View part) =>
    part.Padding(() => new Insets(ChatMeasures.MediaGap(_element.Settings.FontSize), 0, 0, 0));

  private View Words(View words) => ChatEdge.Around(_element, words).RichText();

  private View Small(View words) =>
    Words(words)
      .Font(() => ElementUI.Font.Custom(_element.Settings.Font, ChatMeasures.SmallSize(_element.Settings.FontSize)));

  private View Limited(View words) =>
    words
      .LineLimit(_lines)
      .Frame(
        maxHeight: () =>
          ChatMeasures.LinesLimit(_lines, _heights.One.Value, _heights.Two.Value, _element.Settings.FontSize),
        alignment: Alignment.TopLeading
      );

  private View Frame(ItemSlot<CardSlot> card) =>
    ZStack(
        Alignment.Leading,
        Rectangle().Fill(() => ChatRowStyle.CardFill(_element.Settings)).Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
        Rectangle()
          .Fill(() => ChatRowStyle.CardBar(card.Value.Color))
          .Frame(width: () => ChatMeasures.CardBar(_element.Settings.FontSize), maxHeight: () => float.PositiveInfinity)
      )
      .ClipShape(RoundedRectangle(ChatMeasures.TagCorner));
}

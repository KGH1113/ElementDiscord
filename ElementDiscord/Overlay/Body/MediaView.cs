using ElementDiscord.Chat;
using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>
/// The pictures of one message, side by side. Their room is known before they come, so nothing moves when they do.
/// </summary>
internal static class MediaView
{
  private static readonly UiColor White = UnityEngine.Color.white;

  public static View Body(ElementContext<ChatSettings> e, ItemSlot<ChatRow> row, Polled<int> pictures, bool compact) =>
    HStack(
        0,
        VAlignment.Top,
        ForEach(() => MediaTile.Of(row.Value.Line), tile => tile.Index, tile => Tile(e, tile, pictures, compact))
      )
      .Padding(() => new Insets(ChatMeasures.MediaGap(e.Settings.FontSize), 0, ChatMeasures.MediaGap(e.Settings.FontSize), 0));

  // inCard: in the narrower room a card leaves.
  public static View Tile(
    ElementContext<ChatSettings> e,
    ItemSlot<MediaTile> tile,
    Polled<int> pictures,
    bool compact,
    bool inCard = false
  ) =>
    If(
        () => CurrentPictures.Covered(tile.Value.Media, pictures.Value),
        () => Cover(e, tile),
        () => Picture(e, tile, pictures)
      )
      .Frame(
        width: () => Size(e.Settings, tile.Value, compact, inCard).x,
        height: () => Size(e.Settings, tile.Value, compact, inCard).y
      )
      .Padding(() => new Insets(0, tile.Value.Index == 0 ? 0 : ChatMeasures.MediaGap(e.Settings.FontSize), 0, 0));

  [ElementUI.Pure]
  private static Vector2 Size(ChatSettings settings, MediaTile tile, bool compact, bool inCard) =>
    ChatMeasures.Tile(
      tile,
      ChatMeasures.Content(settings.Width, settings.FontSize, settings.ShowPanel, settings.ShowAvatars, compact)
        - (inCard ? ChatMeasures.CardPadding(settings.FontSize).Horizontal : 0),
      settings.PictureHeight,
      settings.FontSize
    );

  private static View Picture(ElementContext<ChatSettings> e, ItemSlot<MediaTile> tile, Polled<int> pictures) =>
    ZStack(
        Rectangle()
          .Fill(() => Room(CurrentPictures.Media(tile.Value.Media, pictures.Value)))
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
        Image(() => CurrentPictures.Media(tile.Value.Media, pictures.Value), ContentMode.Fill)
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
        If(() => tile.Value.More > 0, () => More(e, tile)),
        If(() => tile.Value.More == 0 && KindOf(tile.Value.Media) == MediaKind.Video, Play)
      )
      .ClipShape(RoundedRectangle(ChatMeasures.MediaCorner));

  // A picture with holes shows the panel through them, not the room it had.
  [ElementUI.Pure]
  private static UiColor Room(Texture texture) => texture == null ? ChatRowStyle.MediaRoom : UnityEngine.Color.clear;

  [ElementUI.Pure]
  private static MediaKind KindOf(ChatMedia media) => media?.Kind ?? MediaKind.Picture;

  private static View Cover(ElementContext<ChatSettings> e, ItemSlot<MediaTile> tile) =>
    ZStack(
      RoundedRectangle(ChatMeasures.MediaCorner)
        .Fill(ChatRowStyle.SpoilerFill)
        .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity)
        .Configure<RectTransform>(place => SpoilerClicks.Watch(place, () => CurrentPictures.Pictures?.Uncover(tile.Value.Media))),
      Mark(e, Text(() => e.Korean ? "스포일러" : "SPOILER"))
    );

  private static View More(ElementContext<ChatSettings> e, ItemSlot<MediaTile> tile) =>
    ZStack(
      Rectangle()
        .Fill(ChatRowStyle.MarkFill)
        .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
      Text(() => Count(tile.Value.More))
        .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.Size(e.Settings.FontSize)))
        .Foreground(White)
        .LineLimit(1)
    );

  [ElementUI.Pure]
  private static string Count(int more) => "+" + (more + 1);

  private static View Mark(ElementContext<ChatSettings> e, View words) =>
    words
      .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.SmallSize(e.Settings.FontSize)))
      .Foreground(White)
      .LineLimit(1)
      .Padding(() => ChatMeasures.MarkPadding(e.Settings.FontSize))
      .Background(Capsule().Fill(ChatRowStyle.MarkFill));

  // A triangle is no shape of its own: the right half of a square stood on its corner.
  private static View Play() =>
    ZStack(
      Circle().Fill(ChatRowStyle.MarkFill).Frame(width: 40, height: 40),
      Rectangle()
        .Fill(White)
        .Frame(width: 14, height: 14)
        .RotationEffect(45)
        .Offset(x: -5)
        .Frame(width: 10, height: 20)
        .ClipShape(Rectangle())
        .Offset(x: 2)
    );
}

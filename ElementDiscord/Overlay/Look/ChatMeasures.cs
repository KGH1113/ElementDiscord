using ElementDiscord.Chat;
using ElementDiscord.Overlay.Feed;
using ElementUI;
using UnityEngine;

namespace ElementDiscord.Overlay.Look;

/// <summary>
/// The element's sizes and gaps in Discord's proportions, worked out from what
/// players set and kept within what draws well. Discord sets 16 unit text beside
/// a 40 unit picture with 16 between them; all of it follows the text size here.
/// </summary>
[ElementUI.Pure]
internal static class ChatMeasures
{
  /// <summary>The widest edge Element draws around words, in percent of their size.</summary>
  public const float OutlineMax = 5;
  public const int MostLines = 20;

  /// <summary>The app tag's corners. A shape's corners are fixed when it is made.</summary>
  public const float TagCorner = 4;

  private const float DefaultSize = 18;

  public static float Size(float size) => Kept(size, DefaultSize, 8, 96);

  public static float Width(float width) => Kept(width, 420, 120, 2400);

  /// <summary>How tall the element is, or may grow.</summary>
  public static float Height(float height) => Kept(height, 400, 40, 2400);

  /// <summary>As many messages as could fit that height if each took one line: more are never drawn.</summary>
  public static int MostRows(float height, float size) =>
    Mathf.Clamp(Mathf.CeilToInt(Height(height) / (Size(size) * 1.2f)) + 1, 1, ChatLine.Capacity);

  /// <summary>
  /// Room around the messages inside what cuts them off, so the edge around words at a side is not cut with them.
  /// </summary>
  public static float CutRoom(float size) => Mathf.Ceil(Size(size) * .2f);

  public static float Outline(float percent) => Kept(percent, 0, 0, OutlineMax);

  /// <summary>0 for as many as it needs.</summary>
  public static int Lines(int lines, bool limit) => limit ? Mathf.Clamp(lines, 1, MostLines) : 0;

  /// <summary>Inside the panel; none without one, so the messages start at the element's edge.</summary>
  public static float Pad(float size, bool panel) => panel ? Em(size, .75f) : 0;

  /// <summary>Above a row: the players' gap where another person starts, a sliver within a group.</summary>
  public static float Above(ChatRow row, float spacing, float size, bool compact) =>
    row.Top ? 0
    : row.Starts && !compact ? Mathf.Round(Kept(spacing, 12, 0, 64))
    : Em(size, .12f);

  public static float Avatar(float size) => Em(size, 2.5f);

  /// <summary>From the row's edge to its words: the picture and the gap after it.</summary>
  public static float Indent(float size, bool avatars) => avatars ? Avatar(size) + Em(size, .75f) : 0;

  /// <summary>The time, the app tag and the letter in a default picture.</summary>
  public static float SmallSize(float size) => Mathf.Max(6, Size(size) * .75f);

  public static float TagSize(float size) => Mathf.Max(6, Size(size) * .625f);

  public static float LetterSize(float size) => Size(size) * 1.1f;

  public static float Between(float size) => Em(size, .4f);

  public static Insets TagPadding(float size) => new(Em(size, .1f), Em(size, .28f));

  public static Insets MarkPadding(float size) => new(Em(size, .15f), Em(size, .5f));

  /// <summary>Around a row that mentions the player, and every other row, so marking one moves nothing.</summary>
  public static Insets RowPadding(float size) => new(Em(size, .12f), Em(size, .4f));

  public static float MarkWidth(float size) => Mathf.Max(2, Em(size, .13f));

  /// <summary>Between two pictures, and between them and the words above.</summary>
  public static float MediaGap(float size) => Mathf.Max(2, Em(size, .25f));

  public const float MediaCorner = 6;

  public static float CardBar(float size) => Mathf.Max(3, Em(size, .22f));

  /// <summary>Above the first part of a card stands its own gap as well.</summary>
  public static Insets CardPadding(float size) =>
    new(Em(size, .3f), CardBar(size) + Em(size, .65f), Em(size, .6f), Em(size, .7f));

  public static float CardIcon(float size) => Em(size, 1.2f);

  public static float CardThumbnail(float size) => Em(size, 3.4f);

  /// <summary>How tall a picture may be.</summary>
  public static float MediaHeight(float height) => Kept(height, 160, 40, 600);

  /// <summary>The room a message's words and pictures have beside each other's edge.</summary>
  public static float Content(float width, float size, bool panel, bool avatars, bool compact) =>
    Mathf.Max(
      40,
      Width(width) - 2 * Pad(size, panel) * .5f - 2 * Em(size, .4f) - (compact ? 0 : Indent(size, avatars))
    );

  /// <summary>One picture keeps its shape; several stand side by side as squares.</summary>
  public static Vector2 Tile(MediaTile tile, float room, float height, float size)
  {
    height = MediaHeight(height);
    if (tile.Count > 1)
    {
      float side = Mathf.Floor(Mathf.Min(height, (room - (tile.Count - 1) * MediaGap(size)) / tile.Count));
      return new Vector2(side, side);
    }
    ChatMedia media = tile.Media;
    if (media == null || media.Width <= 0 || media.Height <= 0)
      return Vector2.zero;
    // Never larger than it is, but for the tiny ones, which players could not see.
    float scale = Mathf.Min(room / media.Width, height / media.Height);
    scale = Mathf.Min(scale, Mathf.Max(1, 48f / Mathf.Max(media.Width, media.Height)));
    return new Vector2(Mathf.Max(8, Mathf.Round(media.Width * scale)), Mathf.Max(8, Mathf.Round(media.Height * scale)));
  }

  /// <summary>
  /// The most a message of <paramref name="lines"/> lines is tall, from one and two lines as measured in the
  /// font, or room enough before the first layout measured any.
  /// </summary>
  public static float LinesLimit(int lines, float one, float two, float size) =>
    lines == 0 ? float.NaN
    : one > 0 && two > one ? one + (lines - 1) * (two - one) + .5f
    : Mathf.Ceil(Size(size) * 1.5f * lines);

  /// <summary>The panel's corners in whole even units, so few shapes are ever made; -1 without a panel.</summary>
  public static int Corner(bool show, float rounding) =>
    show ? Mathf.RoundToInt(Kept(rounding, 8, 0, 48) * .5f) * 2 : -1;

  private static float Em(float size, float ems) => Mathf.Round(Size(size) * ems);

  // A number from a saved layout: its default when it isn't one, else within its limits.
  private static float Kept(float value, float fallback, float min, float max) =>
    float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
}

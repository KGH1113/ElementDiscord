using ElementDiscord.Chat;
using ElementDiscord.Overlay.Settings;
using UnityEngine;

namespace ElementDiscord.Overlay.Look;

/// <summary>Colors a row takes from who wrote it and what players set.</summary>
[ElementUI.Pure]
internal static class ChatRowStyle
{
  /// <summary>Discord's own purple, on an app's tag.</summary>
  public static readonly Color Blurple = Rgb(0x5865F2);

  /// <summary>Behind a message that mentions the player, and the bar at its start.</summary>
  public static readonly Color MentionFill = new(.94f, .70f, .20f, .10f),
    MentionBar = new(.94f, .70f, .20f, 1f);

  /// <summary>Where a picture is still to come, what covers a spoiler, and a mark on a picture.</summary>
  public static readonly Color MediaRoom = new(.5f, .52f, .58f, .22f),
    SpoilerFill = Rgb(0x1E1F22),
    MarkFill = new(0, 0, 0, .62f);

  /// <summary>
  /// Behind a card, which nothing shows through: a shade nearer the words than the panel, or than the background
  /// such words are made for while there is no panel.
  /// </summary>
  public static Color CardFill(ChatSettings settings)
  {
    Color words = settings.TextColor;
    Color behind =
      settings.ShowPanel ? settings.PanelColor
      : words.grayscale > .5f ? Rgb(0x1A1A1E)
      : Color.white;
    Color fill = Color.Lerp(behind, words, .06f);
    fill.a = 1;
    return fill;
  }

  /// <summary>The bar at a card's side, faint for a card without a color.</summary>
  public static Color CardBar(int color) => color < 0 ? new Color(.5f, .52f, .58f, .4f) : Rgb(color);

  // The backgrounds of Discord's default pictures.
  private static readonly Color[] Defaults =
  {
    Rgb(0x5865F2),
    Rgb(0x757E8A),
    Rgb(0x3BA55C),
    Rgb(0xFAA61A),
    Rgb(0xED4245),
    Rgb(0xEB459E),
  };

  public static Color NameInk(ChatLine line, ChatSettings settings) =>
    settings.RoleColors && line != null && line.Color >= 0 ? Rgb(line.Color) : settings.NameColor;

  /// <summary>The default picture's color, the one Discord gives this account.</summary>
  public static Color AvatarFill(ChatLine line) => Defaults[line?.Tint ?? 0];

  /// <summary>What stands in a default picture: the first letter of the name, past any sign or emoji before it.</summary>
  public static string Letter(string name)
  {
    foreach (char letter in name)
      if (char.IsLetterOrDigit(letter))
        return char.ToUpperInvariant(letter).ToString();
    return name.Length == 0 || char.IsSurrogate(name[0]) ? "" : name.Substring(0, 1);
  }

  /// <summary>
  /// How clear a row is while the top fades: the less of the element is left above its lower edge
  /// (<paramref name="below"/>), the fainter. Only a full element fades.
  /// </summary>
  public static float Opacity(bool fade, float below, float tall, float limit, float size) =>
    !fade || tall < limit - 1 ? 1 : Mathf.Lerp(.2f, 1, below / (ChatMeasures.Size(size) * 4));
  private static Color Rgb(int rgb) =>
    new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);
}

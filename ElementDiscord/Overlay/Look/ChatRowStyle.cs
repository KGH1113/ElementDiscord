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
  public static Color AvatarFill(ChatLine line) =>
    line != null && ulong.TryParse(line.AuthorId, out ulong id)
      // An account's ID starts with the time it was made; a sample's is a small number.
      ? Defaults[(id >> 22 == 0 ? id : id >> 22) % (ulong)Defaults.Length]
      : Defaults[0];

  /// <summary>What stands in a default picture: the first letter of the name.</summary>
  public static string Letter(string name) =>
    name.Length == 0 ? ""
    : char.IsHighSurrogate(name[0]) && name.Length > 1 ? name.Substring(0, 2)
    : name.Substring(0, 1).ToUpperInvariant();

  /// <summary>How clear a row is: the topmost of a full element the faintest (<see cref="Feed.ChatRow.Dim"/>).</summary>
  public static float Opacity(int dim) =>
    dim == 2 ? .36f
    : dim == 1 ? .7f
    : 1;

  private static Color Rgb(int rgb) =>
    new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);
}

using UnityEngine;

namespace ElementDiscord.Overlay.Settings;

/// <summary>
/// Discord's own four themes, and its look over a game: words with an edge and
/// nothing behind them. A theme changes colors and what is behind the words,
/// and leaves the rest as players set it.
/// </summary>
internal static class ChatThemes
{
  private const float PanelOpacity = .94f;

  public static void Dark(ChatSettings settings) =>
    Panel(settings, 0x1A1A1E, 0xDFE0E2, 0xFBFBFB, 0x94959C, 0xA9BBFF);

  public static void Ash(ChatSettings settings) =>
    Panel(settings, 0x323339, 0xDFE0E2, 0xFBFBFB, 0x9B9CA3, 0xA9BBFF);

  public static void Onyx(ChatSettings settings) =>
    Panel(settings, 0x070709, 0xDCDCDF, 0xF7F7F7, 0x84858D, 0xA9BBFF);

  public static void Light(ChatSettings settings) =>
    Panel(settings, 0xFBFBFB, 0x2F3035, 0x1E1F22, 0x6A6B73, 0x4654C0);

  public static void Clear(ChatSettings settings)
  {
    Panel(settings, 0x1A1A1E, 0xFFFFFF, 0xFFFFFF, 0xC7C8CE, 0xC4CFFF);
    settings.ShowPanel = false;
    settings.ShowChannel = false;
    settings.Outline = 4;
  }

  private static void Panel(ChatSettings settings, int panel, int text, int name, int time, int mention)
  {
    settings.ShowPanel = true;
    settings.ShowChannel = true;
    settings.PanelColor = Rgb(panel, PanelOpacity);
    settings.TextColor = Rgb(text);
    settings.NameColor = Rgb(name);
    settings.TimeColor = Rgb(time);
    settings.MentionColor = Rgb(mention);
    settings.Outline = 0;
    settings.OutlineColor = Color.black;
  }

  private static Color Rgb(int rgb, float opacity = 1) =>
    new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, opacity);
}

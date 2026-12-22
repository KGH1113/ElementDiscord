using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;

namespace ElementDiscord.Overlay.Body;

/// <summary>The edge players set around every word.</summary>
internal static class ChatEdge
{
  public static View Around(ElementContext<ChatSettings> e, View words) =>
    words.TextOutline(() => Ink(e.Settings.OutlineColor), () => ChatMeasures.Outline(e.Settings.Outline));

  // The edge takes a paint; the settings keep a color, which survives a save (ChatSettings).
  [ElementUI.Pure]
  private static Paint Ink(UnityEngine.Color color) => Paint.Solid(color);
}

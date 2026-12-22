using ElementDiscord.Chat;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Where the body finds the pictures: ElementKit makes the element, so it cannot be handed them. Only the
// composition root sets it. Each takes the revision its caller read, so the caller's expression follows a picture
// that comes later.
internal static class CurrentPictures
{
  public static IChatPictures Pictures { get; set; }

  public static int Revision => Pictures?.Revision ?? 0;

  [ElementUI.Pure]
  public static Texture Avatar(ChatLine line, int revision) => line == null ? null : Pictures?.Avatar(line);

  [ElementUI.Pure]
  public static Texture Round(string address, int revision) => Pictures?.Round(address);

  [ElementUI.Pure]
  public static Texture Icon(string address, int revision) => Pictures?.Icon(address);

  [ElementUI.Pure]
  public static Texture Media(ChatMedia media, int revision) => media == null ? null : Pictures?.Media(media);

  [ElementUI.Pure]
  public static bool Covered(ChatMedia media, int revision) =>
    media is { Spoiler: true } && (Pictures == null || Pictures.Covered(media));

  [ElementUI.Pure]
  public static string Emoji(string key, int revision) => Pictures?.Emoji(key);
}

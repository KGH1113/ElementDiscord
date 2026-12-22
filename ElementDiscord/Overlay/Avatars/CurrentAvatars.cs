using ElementDiscord.Chat;
using UnityEngine;

namespace ElementDiscord.Overlay.Avatars;

// Where the body finds the pictures: ElementKit makes the element, so it cannot be handed them. Only the
// composition root sets it.
internal static class CurrentAvatars
{
  public static IAvatarPictures Pictures { get; set; }

  public static int Revision => Pictures?.Revision ?? 0;

  // revision: read by the caller, so its expression follows a picture that comes later.
  [ElementUI.Pure]
  public static Texture Of(ChatLine line, int revision) => line == null ? null : Pictures?.Of(line);
}

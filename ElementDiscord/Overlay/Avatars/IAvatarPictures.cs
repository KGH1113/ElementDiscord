using ElementDiscord.Chat;
using UnityEngine;

namespace ElementDiscord.Overlay.Avatars;

// People's pictures as textures ready to draw, already round.
internal interface IAvatarPictures
{
  // Changes whenever Of may answer differently.
  int Revision { get; }

  // Null while there is none; its default picture stands in.
  Texture Of(ChatLine line);
}

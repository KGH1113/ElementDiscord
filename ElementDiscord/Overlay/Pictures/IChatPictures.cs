using ElementDiscord.Chat;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Everything in the chat that is no word, ready to draw. Asking for a picture is what fetches it.
internal interface IChatPictures
{
  // Changes whenever an answer here may.
  int Revision { get; }

  // Round. Null while there is none; the default picture stands in.
  Texture Avatar(ChatLine line);

  // Any small one, cut round. Null while there is none.
  Texture Round(string address);

  // A server's, square. Null while there is none.
  Texture Icon(string address);

  // Null until it comes, or for good when it cannot be had.
  Texture Media(ChatMedia media);

  // A spoiler nobody has clicked yet.
  bool Covered(ChatMedia media);
  void Uncover(ChatMedia media);

  // The tag that draws an emoji inside words; null when words must stand in.
  string Emoji(string key);
}

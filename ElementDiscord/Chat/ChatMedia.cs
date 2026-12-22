using System;

namespace ElementDiscord.Chat;

internal enum MediaKind
{
  Picture,

  // Moves by itself.
  Animation,

  // Shown by one still picture.
  Video,
}

// A picture, GIF or video in a message. Immutable.
internal sealed class ChatMedia
{
  public static readonly ChatMedia[] None = Array.Empty<ChatMedia>();

  public MediaKind Kind;

  // Where its picture is; empty for a sample, which has none.
  public string Address = "";

  // Where else to look when Address fails, the best first and a still one last.
  public string[] Others = Array.Empty<string>();

  // As Discord gives them, so its room is known before it comes.
  public int Width,
    Height;

  // Covered until the player clicks it.
  public bool Spoiler;

  // Stands in for it in a replay.
  public string Name = "";

  public bool Same(ChatMedia other) =>
    Kind == other.Kind && Spoiler == other.Spoiler && PathOf(Address) == PathOf(other.Address);

  public static bool Same(ChatMedia[] a, ChatMedia[] b)
  {
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (!a[i].Same(b[i]))
        return false;
    return true;
  }

  // Discord signs an address anew each time it gives it; the picture is the same.
  private static string PathOf(string address)
  {
    int query = address.IndexOf('?');
    return query < 0 ? address : address.Substring(0, query);
  }
}

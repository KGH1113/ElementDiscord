using System;

namespace ElementDiscord.Chat;

// What Discord calls an embed: the framed card an app writes or a link unfolds into. Immutable. Texts hold ChatLine's
// marks as a message does, and Text and the fields' values may have line breaks.
internal sealed class ChatCard
{
  public static readonly ChatCard[] None = Array.Empty<ChatCard>();

  // The bar at its side as 0xRRGGBB; -1 for none of its own.
  public int Color = -1;
  public string Author = "";
  public string Title = "";
  public string Text = "";
  public ChatCardField[] Fields = Array.Empty<ChatCardField>();
  public string Foot = "";

  // Where the small round pictures beside the author and the foot are; empty for none.
  public string AuthorIcon = "",
    FootIcon = "";

  // Beside the foot; default for none.
  public DateTime Time;

  // Under the words, and small at their side; null for none.
  public ChatMedia Image,
    Thumbnail;

  // In one line, for where cards do not show.
  public string Words =>
    (Author.Length != 0 && Title.Length == 0 && Text.Length == 0 ? Author : (Title + " " + Text).Trim()).Replace('\n', ' ');

  public static bool Same(ChatCard[] a, ChatCard[] b)
  {
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (!a[i].Same(b[i]))
        return false;
    return true;
  }

  private bool Same(ChatCard other)
  {
    if (
      (Color, Author, Title, Text, Foot, Time) != (other.Color, other.Author, other.Title, other.Text, other.Foot, other.Time)
      || Fields.Length != other.Fields.Length
      || !Same(Image, other.Image)
      || !Same(Thumbnail, other.Thumbnail)
    )
      return false;
    for (int i = 0; i < Fields.Length; i++)
      if ((Fields[i].Name, Fields[i].Value) != (other.Fields[i].Name, other.Fields[i].Value))
        return false;
    return true;
  }

  private static bool Same(ChatMedia a, ChatMedia b) => a == null || b == null ? a == b : a.Same(b);
}

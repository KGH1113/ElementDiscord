using System;

namespace ElementDiscord.Chat;

// One message as the overlay shows it, made on the connection's worker and read on the game thread.
// Immutable after publication, but for the arrival stamp. Arrays are ordered oldest first and replaced, never mutated.
internal sealed class ChatLine
{
  // How many rows an element shows at most.
  public const int Capacity = 32;

  // Around a mention in Text. ChatText.Clean takes both out of what people write.
  public const char MentionStart = '\uE000',
    MentionEnd = '\uE001';

  // Around an emoji's key in Text (ChatEmoji).
  public const char EmojiStart = '\uE002',
    EmojiEnd = '\uE003';

  public ulong Id;
  public string AuthorId = "";
  public string Name = "";
  public string Text = "";
  public ChatMedia[] Media = ChatMedia.None;
  public ChatCard[] Cards = ChatCard.None;
  public ChatNote Note;

  // Only a link, whose picture Discord sends a moment later.
  public bool PictureToCome;

  // The author's color in the server as 0xRRGGBB; -1 for none.
  public int Color = -1;

  // The hash of the author's picture; empty for one of Discord's default ones.
  public string Avatar = "";
  public bool App;

  // The message mentions the player.
  public bool Mentioned;
  public DateTime Sent;
  public long ArrivedMs;

  // How many default pictures Discord has, and which one it gives this author. An account's ID starts with the
  // time it was made; a sample's or a replay's is a small number.
  public const int Tints = 6;

  public int Tint =>
    ulong.TryParse(AuthorId, out ulong id) ? (int)((id >> 22 == 0 ? id : id >> 22) % Tints) : 0;

  // Nothing in it can be shown.
  public bool Blank =>
    string.IsNullOrEmpty(Text) && Note == ChatNote.None && Media is not { Length: > 0 } && Cards is not { Length: > 0 };

  // Whether a picture is one of its own or in one of its cards.
  public bool Holds(ChatMedia media)
  {
    if (Array.IndexOf(Media, media) >= 0)
      return true;
    foreach (ChatCard card in Cards)
      if (card.Image == media || card.Thumbnail == media)
        return true;
    return false;
  }

  public ChatLine Clone() => (ChatLine)MemberwiseClone();
}

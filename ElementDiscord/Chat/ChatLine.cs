using System;

namespace ElementDiscord.Chat;

// One message as the overlay shows it, made on the connection's worker and read on the game thread.
// Immutable after publication, but for the arrival stamp. Arrays are ordered oldest first and replaced, never mutated.
internal sealed class ChatLine
{
  // How many rows an element shows at most.
  public const int Capacity = 10;

  // Around a mention in Text. ChatText.Clean takes both out of what people write.
  public const char MentionStart = '\uE000',
    MentionEnd = '\uE001';

  public ulong Id;
  public string AuthorId = "";
  public string Name = "";
  public string Text = "";

  // The author's color in the server as 0xRRGGBB; -1 for none.
  public int Color = -1;

  // The hash of the author's picture; empty for one of Discord's default ones.
  public string Avatar = "";
  public bool App;

  // The message mentions the player.
  public bool Mentioned;
  public DateTime Sent;
  public long ArrivedMs;

  public ChatLine Clone() => (ChatLine)MemberwiseClone();
}

namespace ElementDiscord.Replay;

// The serialized types contain only what the chat shows and relative ages, never Discord's IDs: a replay is shared.
internal sealed class ReplayLine
{
  public string Name,
    Text;

  // Which of the default pictures the author has. The real one could only be found again by the account's ID.
  public int Tint;
  public int Color = -1;
  public bool App,
    Mentioned;

  // A ChatNote.
  public int Note;
  public long SentMs;
  public long AgeMs;
}

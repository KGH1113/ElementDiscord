namespace ElementDiscord.Chat;

// What a message is when Discord hands over nothing of what it says. Replays save the numbers.
internal enum ChatNote
{
  None,

  // Passed on from elsewhere. Discord's apps connection leaves out the words of the original.
  Forwarded,

  // Something people sent that only Discord itself can show.
  Unreadable,
}

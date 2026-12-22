using System;

namespace ElementDiscord.Chat;

// Fetches people's pictures without holding up the game thread, which calls all of this.
internal interface IAvatarSource : IDisposable
{
  void Request(string authorId, string hash);

  // A picture that came, as PNG; null data when it could not be had.
  bool TryTake(out string authorId, out string hash, out byte[] png);
}

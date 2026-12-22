using System;

namespace ElementDiscord.Chat;

// Fetches pictures without holding up the game thread, which calls all of this.
internal interface IPictureSource : IDisposable
{
  void Request(string address);

  // A picture's file as it came; null data when it could not be had.
  bool TryTake(out string address, out byte[] data);
}

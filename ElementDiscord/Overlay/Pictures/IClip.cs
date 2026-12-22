using System;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// A moving picture that shows through one texture. Game thread.
internal interface IClip : IDisposable
{
  // Null until there is a first picture. It stays the same while the clip moves.
  Texture Texture { get; }

  void Tick(long nowMs);

  // Stops for good on what it shows now and lets go of the rest.
  void Freeze();
}

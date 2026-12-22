using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Feed;

/// <summary>One picture's place beside the others of its message.</summary>
internal readonly struct MediaTile : IEquatable<MediaTile>
{
  /// <summary>How many stand side by side at most; the last says how many more there are.</summary>
  public const int Most = 4;

  private static readonly MediaTile[] None = Array.Empty<MediaTile>();

  public readonly int Index;
  public readonly int Count;

  /// <summary>How many of the message's pictures have no place.</summary>
  public readonly int More;
  public readonly ChatMedia Media;

  private MediaTile(int index, int count, int more, ChatMedia media)
  {
    Index = index;
    Count = count;
    More = more;
    Media = media;
  }

  [ElementUI.Pure]
  public static MediaTile[] Of(ChatLine line)
  {
    if (line == null || line.Media.Length == 0)
      return None;
    int count = Math.Min(Most, line.Media.Length);
    var tiles = new MediaTile[count];
    for (int i = 0; i < count; i++)
      tiles[i] = new MediaTile(i, count, i == count - 1 ? line.Media.Length - count : 0, line.Media[i]);
    return tiles;
  }

  /// <summary>A picture that stands by itself, or nothing.</summary>
  [ElementUI.Pure]
  public static MediaTile[] One(ChatMedia media) => media == null ? None : new[] { new MediaTile(0, 1, 0, media) };

  public bool Equals(MediaTile other) =>
    Index == other.Index && Count == other.Count && More == other.More && ReferenceEquals(Media, other.Media);

  public override bool Equals(object obj) => obj is MediaTile other && Equals(other);

  public override int GetHashCode() => Index;
}

using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Feed;

/// <summary>
/// One row of the element: the view it keeps (<see cref="Key"/>) and the
/// message in it now, or none. Its members read only the row, so a body's
/// expressions read them straight; without a message they answer empty.
/// </summary>
internal readonly struct ChatRow : IEquatable<ChatRow>
{
  /// <summary>Which of the element's row views shows it: 0 to <see cref="ChatLine.Capacity"/> - 1.</summary>
  public readonly int Key;

  /// <summary>The message; null while the row shows nothing.</summary>
  public readonly ChatLine Line;

  /// <summary>The oldest message shown: nothing is above it, so it keeps no gap there.</summary>
  public readonly bool Top;

  /// <summary>The first of its author's messages in a row: it has the picture, the name and the time.</summary>
  public readonly bool Starts;

  /// <summary>
  /// How faint the row is while the top of the element fades: 2 in the topmost
  /// row of a full element, 1 in the one under it, 0 everywhere else.
  /// </summary>
  public readonly byte Dim;

  public ChatRow(int key, ChatLine line, bool top, bool starts, byte dim = 0)
  {
    Key = key;
    Line = line;
    Top = top;
    Starts = starts;
    Dim = dim;
  }

  public bool Shown => Line != null;

  public string Name => Line?.Name ?? "";

  /// <summary>Whether there is anything to write: words, a kind of message to name, or pictures that do not show.</summary>
  [ElementUI.Pure]
  public bool HasWords(bool pictures) =>
    Line != null && (Line.Text.Length != 0 || Line.Note != ChatNote.None || (HasMedia && !pictures));

  public bool HasMedia => Line != null && Line.Media.Length != 0;

  public bool App => Line?.App == true;

  public bool Mentioned => Line?.Mentioned == true;

  public bool Equals(ChatRow other) =>
    Key == other.Key
    && ReferenceEquals(Line, other.Line)
    && Top == other.Top
    && Starts == other.Starts
    && Dim == other.Dim;

  public override bool Equals(object obj) => obj is ChatRow other && Equals(other);

  public override int GetHashCode() => Key;
}

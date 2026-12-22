using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Feed;

/// <summary>One small heading's place in its card.</summary>
internal readonly struct FieldSlot : IEquatable<FieldSlot>
{
  private static readonly FieldSlot[] None = Array.Empty<FieldSlot>();

  public readonly int Index;
  private readonly ChatCardField _field;

  private FieldSlot(int index, ChatCardField field)
  {
    Index = index;
    _field = field;
  }

  public string Name => _field?.Name ?? "";
  public string Value => _field?.Value ?? "";

  [ElementUI.Pure]
  public static FieldSlot[] Of(ChatCardField[] fields)
  {
    if (fields.Length == 0)
      return None;
    var slots = new FieldSlot[fields.Length];
    for (int i = 0; i < slots.Length; i++)
      slots[i] = new FieldSlot(i, fields[i]);
    return slots;
  }

  public bool Equals(FieldSlot other) => Index == other.Index && ReferenceEquals(_field, other._field);

  public override bool Equals(object obj) => obj is FieldSlot other && Equals(other);

  public override int GetHashCode() => Index;
}

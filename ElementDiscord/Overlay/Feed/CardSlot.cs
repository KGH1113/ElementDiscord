using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Feed;

/// <summary>One card's place in its message. Without a card its members answer empty.</summary>
internal readonly struct CardSlot : IEquatable<CardSlot>
{
  private static readonly CardSlot[] None = Array.Empty<CardSlot>();
  private static readonly ChatCardField[] NoFields = Array.Empty<ChatCardField>();

  public readonly int Index;
  public readonly ChatCard Card;

  private CardSlot(int index, ChatCard card)
  {
    Index = index;
    Card = card;
  }

  public int Color => Card?.Color ?? -1;
  public string Author => Card?.Author ?? "";
  public string AuthorIcon => Card?.AuthorIcon ?? "";
  public string Title => Card?.Title ?? "";
  public string Text => Card?.Text ?? "";
  public string FootIcon => Card?.FootIcon ?? "";
  public ChatMedia Image => Card?.Image;
  public ChatMedia Thumbnail => Card?.Thumbnail;
  public ChatCardField[] Fields => Card?.Fields ?? NoFields;
  public bool HasFoot => Card != null && (Card.Foot.Length != 0 || Card.Time != default);

  [ElementUI.Pure]
  public static CardSlot[] Of(ChatLine line)
  {
    if (line == null || line.Cards.Length == 0)
      return None;
    var slots = new CardSlot[line.Cards.Length];
    for (int i = 0; i < slots.Length; i++)
      slots[i] = new CardSlot(i, line.Cards[i]);
    return slots;
  }

  public bool Equals(CardSlot other) => Index == other.Index && ReferenceEquals(Card, other.Card);

  public override bool Equals(object obj) => obj is CardSlot other && Equals(other);

  public override int GetHashCode() => Index;
}

using System;
using System.Collections.Generic;
using System.Globalization;
using ElementDiscord.Chat;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Messages;

// The cards of a message. Worker thread.
internal static class CardReader
{
  private const int Most = 6,
    MostFields = 12,
    MostTitle = 256,
    MostText = 1200,
    MostValue = 400;

  // Null when the object says nothing about them.
  public static ChatCard[] Read(JObject message, IReadOnlyDictionary<string, string> channels)
  {
    if (message["embeds"] is not JArray embeds)
      return null;
    var cards = new List<ChatCard>();
    foreach (JToken item in embeds)
      if (cards.Count < Most && item is JObject embed && Read(embed, message, channels) is { } card)
        cards.Add(card);
    return cards.Count == 0 ? ChatCard.None : cards.ToArray();
  }

  // Whether an embed is a card rather than a bare picture.
  public static bool IsCard(JObject embed)
  {
    if (MediaReader.IsOnlyPicture(embed))
      return false;
    return MessageReader.Text(embed, "title").Length != 0
      || MessageReader.Text(embed, "description").Length != 0
      || MessageReader.Text(embed["author"], "name").Length != 0
      || MessageReader.Text(embed["footer"], "text").Length != 0
      || embed["fields"] is JArray { Count: > 0 };
  }

  private static ChatCard Read(JObject embed, JObject message, IReadOnlyDictionary<string, string> channels)
  {
    if (!IsCard(embed))
      return null;
    string Words(JToken from, string name, int max) =>
      MessageText.Lines(MessageReader.Text(from, name), message, channels, max);
    string author = Words(embed["author"], "name", MostTitle);
    // A link's card says whose page it is instead.
    if (author.Length == 0)
      author = Words(embed["provider"], "name", MostTitle);
    var card = new ChatCard
    {
      Color = Color(embed["color"]),
      Author = author,
      AuthorIcon = MediaReader.Icon(MessageReader.Text(embed["author"], "proxy_icon_url")),
      Title = Words(embed, "title", MostTitle),
      Text = Words(embed, "description", MostText),
      Fields = Fields(embed["fields"], Words),
      Foot = Words(embed["footer"], "text", MostTitle),
      FootIcon = MediaReader.Icon(MessageReader.Text(embed["footer"], "proxy_icon_url")),
      Time = DateTimeOffset.TryParse(
        MessageReader.Text(embed, "timestamp"),
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal,
        out DateTimeOffset time
      )
        ? time.LocalDateTime
        : default,
    };
    MediaReader.CardPictures(embed, out card.Image, out card.Thumbnail);
    return card;
  }

  private static ChatCardField[] Fields(JToken given, Func<JToken, string, int, string> words)
  {
    var fields = new List<ChatCardField>();
    if (given is JArray array)
      foreach (JToken item in array)
      {
        var field = new ChatCardField { Name = words(item, "name", MostTitle), Value = words(item, "value", MostValue) };
        if (fields.Count < MostFields && field.Name.Length + field.Value.Length != 0)
          fields.Add(field);
      }
    return fields.ToArray();
  }

  // White is how Discord says a card has no color.
  private static int Color(JToken given) =>
    given is JValue { Type: JTokenType.Integer } value && (long)value is >= 0 and < 0xFFFFFF and var color ? (int)color : -1;
}

using System;
using System.Collections.Generic;
using System.Globalization;
using ElementDiscord.Chat;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Messages;

// Reads Discord's message objects. Worker thread. Nothing in one is trusted to be there or to be of its type.
internal static class MessageReader
{
  private const int MaxName = 40,
    MaxText = 2000;

  // Kinds of message that people and apps write: plain, a reply, and an app's answers to a command.
  private const int Plain = 0,
    Reply = 19,
    Command = 20,
    MenuCommand = 23;

  // Discord leaves out what a forwarded message says; a mark on it and on what it refers to is all there is.
  private const int HasSnapshot = 1 << 14,
    ForwardReference = 1;

  // A message to show, or null for a notice of Discord's own: someone joined, a call, a pin.
  public static ChatLine Read(JToken data, string selfId, IReadOnlyDictionary<string, string> channels = null)
  {
    ChatLine line = ReadUpdate(data, selfId, channels);
    if (line == null || line.Name == null)
      return null;
    line.Text ??= "";
    line.Media ??= ChatMedia.None;
    line.Cards ??= ChatCard.None;
    // Nothing a person wrote goes missing without a trace.
    if (line.Blank && Number(data, "type") is Plain or Reply or Command or MenuCommand)
      line.Note = ChatNote.Unreadable;
    return line.Blank ? null : line;
  }

  // What an update says: null text, pictures or name where it says nothing. Null without an ID.
  public static ChatLine ReadUpdate(
    JToken data,
    string selfId,
    IReadOnlyDictionary<string, string> channels = null
  )
  {
    if (data is not JObject message || !TryId(message, out ulong id))
      return null;
    var author = message["author"] as JObject;
    string text = MessageText.Read(message, selfId, channels, MaxText, out bool mentioned);
    var line = new ChatLine
    {
      Id = id,
      Text = text,
      Media = MediaReader.Read(message),
      Cards = CardReader.Read(message, channels),
      PictureToCome =
        text is { Length: > 0 } && message["embeds"] is not JArray { Count: > 0 } && MediaReader.PictureToCome(Text(message, "content")),
      Note = Forwarded(message) ? ChatNote.Forwarded : ChatNote.None,
      Mentioned = mentioned,
      Name = null,
      Sent = Sent(message, id),
    };
    if (author == null)
      return line;
    line.AuthorId = Text(author, "id");
    line.Name = Name(message, author);
    line.Avatar = AvatarHash(Text(author, "avatar"));
    line.App = author["bot"] is JValue { Type: JTokenType.Boolean } bot && (bool)bot;
    line.Color = Color(Text(message, "author_color"));
    return line;
  }

  public static bool TryId(JToken data, out ulong id)
  {
    id = 0;
    return ulong.TryParse(Text(data, "id"), NumberStyles.None, CultureInfo.InvariantCulture, out id);
  }

  // A channel's messages, oldest first whatever order they came in. Null when Discord gave none.
  public static ChatLine[] ReadPage(
    JToken messages,
    string selfId,
    IReadOnlyDictionary<string, string> channels = null
  )
  {
    if (messages is not JArray array)
      return null;
    var lines = new List<ChatLine>();
    foreach (JToken message in array)
      if (Read(message, selfId, channels) is { } line)
        lines.Add(line);
    lines.Sort((a, b) => a.Id.CompareTo(b.Id));
    return lines.ToArray();
  }

  internal static string Text(JToken data, string name) =>
    (data as JObject)?[name] is JValue { Type: JTokenType.String } value ? (string)value : "";

  private static bool Forwarded(JObject message) =>
    (Number(message, "flags") & HasSnapshot) != 0 || Number(message["message_reference"], "type") == ForwardReference;

  // 0 for none, as for a plain message's type.
  private static int Number(JToken data, string name) =>
    (data as JObject)?[name] is JValue { Type: JTokenType.Integer } value
    && (long)value is >= int.MinValue and <= int.MaxValue and var number
      ? (int)number
      : 0;

  // The name in the server, else the display name, else the account's.
  private static string Name(JObject message, JObject author)
  {
    foreach (string name in new[] { Text(message, "nick"), Text(author, "global_name"), Text(author, "username") })
      if (ChatText.Clean(name, MaxName) is { Length: > 0 } clean)
        return clean;
    return "?";
  }

  // It goes into an address, so only what a hash is made of.
  private static string AvatarHash(string hash)
  {
    if (hash.Length > 64)
      return "";
    foreach (char c in hash)
      if (c is not (>= '0' and <= '9' or >= 'a' and <= 'z' or '_'))
        return "";
    return hash;
  }

  private static int Color(string hex) =>
    hex.Length == 7
    && hex[0] == '#'
    && int.TryParse(hex.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int color)
    && color != 0
      ? color
      : -1;

  private static DateTime Sent(JObject message, ulong id)
  {
    if (
      DateTimeOffset.TryParse(
        Text(message, "timestamp"),
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal,
        out DateTimeOffset sent
      )
    )
      return sent.LocalDateTime;
    // An ID counts milliseconds from the first second of 2015.
    return DateTimeOffset.FromUnixTimeMilliseconds((long)(id >> 22) + 1420070400000).LocalDateTime;
  }
}

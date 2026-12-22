using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ElementDiscord.Chat;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Messages;

// A message as one run of plain words: mentions by name and emoji by key between ChatLine's marks, files that are no
// pictures by their names, spoilers covered, and the marks of bold, italic and the like taken off.
internal static class MessageText
{
  private static readonly Regex Token = new(
    @"<@!?(?<user>\d{5,20})>|<@&(?<role>\d{5,20})>|<#(?<channel>\d{5,20})>|<a?:(?<emoji>\w{1,32}):(?<emojiId>\d{5,20})>"
      + @"|<t:(?<time>-?\d{1,12})(:[a-zA-Z])?>|(?<all>@everyone|@here)|\|\|(?<spoiler>.+?)\|\|"
      + @"|\[(?<label>[^\]\n]{1,200})\]\(<?https?://[^\s)]+\)|(?<link>https?://[^\s<>]+)|(?<style>\*{1,3}|__|~~|`{1,3})",
    RegexOptions.CultureInvariant | RegexOptions.Singleline,
    TimeSpan.FromMilliseconds(50)
  );

  private static readonly char[] Spaces = { ' ', '\n', '\t' };

  // Null when the object says nothing about its content.
  public static string Read(JObject message, string selfId, IReadOnlyDictionary<string, string> channels, int max, out bool mentioned)
  {
    mentioned = message["mention_everyone"] is JValue { Type: JTokenType.Boolean } all && (bool)all;
    if (message["content"] is not JValue { Type: JTokenType.String } content)
      return null;
    Dictionary<string, string> names = Mentions(message["mentions"]);
    mentioned |= selfId.Length != 0 && names.ContainsKey(selfId);
    string source = OnlyPicture(message, (string)content) ? "" : (string)content;
    var words = new StringBuilder();
    Write(words, source, names, channels, selfId, ref mentioned);
    Extras(words, message);
    return Cut(words.ToString().Trim(), max);
  }

  // A card's words, which keep their lines; what marks a heading, a quote or small print at a line's start goes.
  public static string Lines(string source, JObject message, IReadOnlyDictionary<string, string> channels, int max)
  {
    if (source.Length == 0)
      return "";
    Dictionary<string, string> names = Mentions(message["mentions"]);
    var all = new StringBuilder();
    var words = new StringBuilder();
    bool mentioned = false;
    foreach (string line in source.Split('\n'))
    {
      words.Clear();
      Write(words, line.TrimStart('#', '>', ' ', '\r'), names, channels, "", ref mentioned);
      string clean = words.ToString().Trim();
      // No more than one empty line, and none at the start.
      if (clean.Length == 0 && (all.Length < 2 || all[all.Length - 2] == '\n'))
        continue;
      all.Append(clean).Append('\n');
    }
    return Cut(all.ToString().Trim(), max);
  }

  private static void Write(
    StringBuilder words,
    string source,
    Dictionary<string, string> names,
    IReadOnlyDictionary<string, string> channels,
    string selfId,
    ref bool mentioned
  )
  {
    try
    {
      int from = 0;
      foreach (Match match in Token.Matches(source))
      {
        Plain(words, source.Substring(from, match.Index - from));
        Special(words, match, names, channels, selfId, ref mentioned);
        from = match.Index + match.Length;
      }
      Plain(words, source.Substring(from));
    }
    catch (RegexMatchTimeoutException)
    {
      words.Clear();
      Plain(words, source);
    }
  }

  private static void Special(
    StringBuilder words,
    Match match,
    Dictionary<string, string> names,
    IReadOnlyDictionary<string, string> channels,
    string selfId,
    ref bool mentioned
  )
  {
    GroupCollection groups = match.Groups;
    if (groups["user"].Success)
    {
      string id = groups["user"].Value;
      mentioned |= id == selfId;
      Mention(words, "@" + (names.TryGetValue(id, out string name) ? name : "user"));
    }
    else if (groups["role"].Success)
      Mention(words, "@role");
    else if (groups["channel"].Success)
      Mention(
        words,
        "#" + (channels != null && channels.TryGetValue(groups["channel"].Value, out string channel) ? channel : "channel")
      );
    else if (groups["all"].Success)
      Mention(words, groups["all"].Value);
    else if (groups["emoji"].Success)
      words.Append(ChatEmoji.Server(groups["emojiId"].Value, groups["emoji"].Value));
    else if (groups["time"].Success)
      words.Append(Time(groups["time"].Value));
    // Covered for good: nobody can click it open over a game.
    else if (groups["spoiler"].Success)
      words.Append('■', Math.Min(6, groups["spoiler"].Length));
    else if (groups["label"].Success)
      Plain(words, groups["label"].Value);
    else if (groups["link"].Success)
      Plain(words, groups["link"].Value);
  }

  private static void Mention(StringBuilder words, string name) =>
    words.Append(ChatLine.MentionStart).Append(name).Append(ChatLine.MentionEnd);

  // What people wrote, made safe but with the spaces at its ends, which Clean trims.
  private static void Plain(StringBuilder words, string part)
  {
    if (part.Length == 0)
      return;
    string clean = ChatEmoji.Mark(ChatText.Clean(part, part.Length));
    if (char.IsWhiteSpace(part[0]) && (words.Length == 0 || words[words.Length - 1] != ' '))
      words.Append(' ');
    words.Append(clean);
    if (clean.Length != 0 && char.IsWhiteSpace(part[part.Length - 1]))
      words.Append(' ');
  }

  private static Dictionary<string, string> Mentions(JToken mentions)
  {
    var names = new Dictionary<string, string>();
    if (mentions is not JArray array)
      return names;
    foreach (JToken item in array)
    {
      // A user object in the public API; Discord's own client may list bare IDs.
      if (item is JValue { Type: JTokenType.String } bare)
      {
        names[(string)bare] = "user";
        continue;
      }
      string id = MessageReader.Text(item, "id");
      string name = MessageReader.Text(item, "global_name");
      if (name.Length == 0)
        name = MessageReader.Text(item, "username");
      name = ChatText.Clean(name, 40);
      if (id.Length != 0)
        names[id] = name.Length != 0 ? name : "user";
    }
    return names;
  }

  private static string Time(string seconds)
  {
    long value = long.Parse(seconds, CultureInfo.InvariantCulture);
    return value is < -62135596800 or > 253402300799
      ? ""
      : DateTimeOffset.FromUnixTimeSeconds(value).LocalDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
  }

  private static bool OnlyPicture(JObject message, string content)
  {
    content = content.Trim();
    return content.StartsWith("http", StringComparison.Ordinal)
      && content.IndexOfAny(Spaces) < 0
      && message["embeds"] is JArray { Count: 1 } embeds
      && embeds[0] is JObject embed
      && MediaReader.IsOnlyPicture(embed)
      && MediaReader.Embed(embed) != null;
  }

  // What is no picture, by name; and without any words, what a poll asks.
  private static void Extras(StringBuilder words, JObject message)
  {
    Names(words, message["attachments"], "filename", item => MediaReader.Attachment(item) == null);
    Names(words, message["sticker_items"], "name", item => MediaReader.Sticker(item) == null);
    if (words.Length == 0)
      Plain(words, MessageReader.Text((message["poll"] as JObject)?["question"], "text"));
  }

  private static void Names(StringBuilder words, JToken list, string field, Func<JObject, bool> wanted)
  {
    if (list is not JArray array)
      return;
    foreach (JToken item in array)
      if (
        item is JObject entry
        && wanted(entry)
        && ChatText.Clean(MessageReader.Text(entry, field), 60) is { Length: > 0 } name
      )
        words.Append(words.Length == 0 ? "[" : " [").Append(name).Append(']');
  }

  // An emoji counts as one letter and is never cut through, nor is a pair of surrogates; no mention is left open.
  private static string Cut(string text, int max)
  {
    int at = 0;
    for (int count = 0; at < text.Length && count < max; count++)
    {
      int end = text[at] == ChatLine.EmojiStart ? text.IndexOf(ChatLine.EmojiEnd, at) : -1;
      at = end >= 0 ? end + 1 : at + (char.IsHighSurrogate(text[at]) && at + 1 < text.Length ? 2 : 1);
    }
    if (at >= text.Length)
      return text;
    text = text.Substring(0, at);
    return text.LastIndexOf(ChatLine.MentionStart) > text.LastIndexOf(ChatLine.MentionEnd)
      ? text + ChatLine.MentionEnd
      : text;
  }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ElementDiscord.Chat;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Messages;

// A message as one run of plain words: mentions by name between ChatLine's marks, custom emoji and attachments by
// their names, spoilers covered, and the marks of bold, italic and the like taken off.
internal static class MessageText
{
  private static readonly Regex Token = new(
    @"<@!?(?<user>\d{5,20})>|<@&(?<role>\d{5,20})>|<#(?<channel>\d{5,20})>|<a?:(?<emoji>\w{1,32}):\d{5,20}>"
      + @"|<t:(?<time>-?\d{1,12})(:[a-zA-Z])?>|(?<all>@everyone|@here)|\|\|(?<spoiler>.+?)\|\|"
      + @"|(?<link>https?://[^\s<>]+)|(?<style>\*{1,3}|__|~~|`{1,3})",
    RegexOptions.CultureInvariant | RegexOptions.Singleline,
    TimeSpan.FromMilliseconds(50)
  );

  // Null when the object says nothing about its content.
  public static string Read(JObject message, string selfId, int max, out bool mentioned)
  {
    mentioned = message["mention_everyone"] is JValue { Type: JTokenType.Boolean } all && (bool)all;
    if (message["content"] is not JValue { Type: JTokenType.String } content)
      return null;
    Dictionary<string, string> names = Mentions(message["mentions"]);
    mentioned |= selfId.Length != 0 && names.ContainsKey(selfId);
    string source = (string)content;
    var words = new StringBuilder();
    try
    {
      int from = 0;
      foreach (Match match in Token.Matches(source))
      {
        Plain(words, source.Substring(from, match.Index - from));
        Special(words, match, names, selfId, ref mentioned);
        from = match.Index + match.Length;
      }
      Plain(words, source.Substring(from));
    }
    catch (RegexMatchTimeoutException)
    {
      words.Clear();
      Plain(words, source);
    }
    Extras(words, message);
    return Cut(words.ToString().Trim(), max);
  }

  private static void Special(
    StringBuilder words,
    Match match,
    Dictionary<string, string> names,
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
      Mention(words, "#channel");
    else if (groups["all"].Success)
      Mention(words, groups["all"].Value);
    else if (groups["emoji"].Success)
      words.Append(':').Append(groups["emoji"].Value).Append(':');
    else if (groups["time"].Success)
      words.Append(Time(groups["time"].Value));
    // Covered for good: nobody can click it open over a game.
    else if (groups["spoiler"].Success)
      words.Append('■', Math.Min(6, groups["spoiler"].Length));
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
    string clean = ChatText.Clean(part, part.Length);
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

  // Pictures, files and stickers by name, and an embed's title when there are no words.
  private static void Extras(StringBuilder words, JObject message)
  {
    Names(words, message["attachments"], "filename");
    Names(words, message["sticker_items"], "name");
    if (words.Length == 0)
      Names(words, message["embeds"], "title");
  }

  private static void Names(StringBuilder words, JToken list, string field)
  {
    if (list is not JArray array)
      return;
    foreach (JToken item in array)
      if (ChatText.Clean(MessageReader.Text(item, field), 60) is { Length: > 0 } name)
        words.Append(words.Length == 0 ? "[" : " [").Append(name).Append(']');
  }

  // Never through a pair of surrogates, and never leaving a mention open.
  private static string Cut(string text, int max)
  {
    if (text.Length <= max)
      return text;
    int end = char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;
    text = text.Substring(0, end);
    return text.LastIndexOf(ChatLine.MentionStart) > text.LastIndexOf(ChatLine.MentionEnd)
      ? text + ChatLine.MentionEnd
      : text;
  }
}

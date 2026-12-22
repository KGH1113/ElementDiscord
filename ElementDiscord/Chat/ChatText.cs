using System;
using System.Text;

namespace ElementDiscord.Chat;

internal static class ChatText
{
  // Everything people write passes here once, on the worker.
  // Keep the ordinary path allocation free. Do not allow TMP tags, hard line breaks,
  // escaped control strings, unpaired surrogates or direction overrides.
  public static string Clean(string source, int max) => Clean(source, max, false);

  // For a message read back from a replay: the same, but its mentions stay marked, and none is left open.
  public static string CleanMessage(string source, int max)
  {
    string clean = Clean(source, max, true);
    return clean.LastIndexOf(ChatLine.MentionStart) > clean.LastIndexOf(ChatLine.MentionEnd)
      ? clean + ChatLine.MentionEnd
      : clean;
  }

  private static string Clean(string source, int max, bool marks)
  {
    if (string.IsNullOrEmpty(source) || max <= 0)
      return "";

    int count = Math.Min(max, source.Length);
    if (char.IsHighSurrogate(source[count - 1]))
      count--;
    StringBuilder changed = null;
    for (int i = 0; i < count; i++)
    {
      char c = source[i];
      if (char.IsHighSurrogate(c) && i + 1 < count && char.IsLowSurrogate(source[i + 1]))
      {
        char plain = i + 2 < count && source[i + 2] == '\uFE0F' ? '\0' : FancyLetters.Plain(c, source[i + 1]);
        if (plain != '\0')
          (changed ??= new StringBuilder(count).Append(source, 0, i)).Append(plain);
        else
          changed?.Append(c).Append(source[i + 1]);
        i++;
        continue;
      }
      char safe = c switch
      {
        '<' => '‹',
        '>' => '›',
        '\\' => '＼',
        ChatLine.MentionStart or ChatLine.MentionEnd when marks => c,
        >= '\uE000' and <= '\uF8FF' => ' ', // private use: ChatLine's mention marks
        '\u2028' or '\u2029' or '\u200B' or '\u200E' or '\u200F' or '\uFEFF' => ' ',
        >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069' => ' ',
        _ when char.IsControl(c) || char.IsSurrogate(c) => ' ',
        _ => FancyLetters.Plain(c) is not '\0' and var plain ? plain : c,
      };
      if (safe != c && changed == null)
        changed = new StringBuilder(count).Append(source, 0, i);
      changed?.Append(safe);
    }
    return (changed?.ToString() ?? (count == source.Length ? source : source.Substring(0, count))).Trim();
  }
}

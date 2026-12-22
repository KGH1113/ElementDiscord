using System;
using System.Globalization;
using System.Text;

namespace ElementDiscord.Chat;

// Emoji inside a text: each stands between ChatLine's emoji marks as a key. "c<id>:<name>" is a server's own, and
// "u<code>-<code>" one of Unicode's, spelled as the picture set names its files.
internal static class ChatEmoji
{
  // Twemoji, the pictures Discord draws Unicode's emoji with.
  private const string UnicodeSet = "https://cdn.jsdelivr.net/gh/jdecked/twemoji@16.0.1/assets/72x72/";
  private const string ServerSet = "https://cdn.discordapp.com/emojis/";

  private const int Joiner = 0x200D,
    Colored = 0xFE0F,
    Keycap = 0x20E3;

  // Those below the emoji planes that are pictures without being asked to be one.
  private const string Pictures =
    "\u231A\u231B\u23E9\u23EA\u23EB\u23EC\u23F0\u23F3\u25FD\u25FE\u2614\u2615\u2648\u2649\u264A\u264B\u264C\u264D"
    + "\u264E\u264F\u2650\u2651\u2652\u2653\u267F\u2693\u26A1\u26AA\u26AB\u26BD\u26BE\u26C4\u26C5\u26CE\u26D4\u26EA"
    + "\u26F2\u26F3\u26F5\u26FA\u26FD\u2705\u270A\u270B\u2728\u274C\u274E\u2753\u2754\u2755\u2757\u2795\u2796\u2797"
    + "\u27B0\u27BF\u2B1B\u2B1C\u2B50\u2B55";

  public static string Server(string id, string name) =>
    ChatLine.EmojiStart + "c" + id + ":" + name + ChatLine.EmojiEnd;

  // The picture's address; null for a key that is none.
  public static string Address(string key)
  {
    if (key.Length < 2)
      return null;
    int name = key.IndexOf(':');
    return key[0] == 'c' && name > 1 ? ServerSet + key.Substring(1, name - 1) + ".png?size=64"
      : key[0] == 'u' ? UnicodeSet + key.Substring(1) + ".png"
      : null;
  }

  // What stands for it without a picture: its name, or the character itself.
  public static string Words(string key)
  {
    if (key.Length < 2)
      return "";
    if (key[0] == 'c')
      return key.Substring(Math.Max(1, key.IndexOf(':'))) + ":";
    var words = new StringBuilder();
    foreach (string code in key.Substring(1).Split('-'))
      if (
        int.TryParse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value)
        && value is > 0 and < 0xD800 or > 0xDFFF and <= 0x10FFFF
      )
        words.Append(char.ConvertFromUtf32(value));
    return words.ToString();
  }

  // The text with every emoji as words, for where pictures cannot go.
  public static string Unmark(string text)
  {
    if (text.IndexOf(ChatLine.EmojiStart) < 0)
      return text;
    var words = new StringBuilder(text.Length);
    for (int i = 0; i < text.Length; i++)
    {
      int end = text[i] == ChatLine.EmojiStart ? text.IndexOf(ChatLine.EmojiEnd, i) : -1;
      if (end < 0)
      {
        words.Append(text[i]);
        continue;
      }
      words.Append(Words(text.Substring(i + 1, end - i - 1)));
      i = end;
    }
    return words.ToString();
  }

  // Marks Unicode's emoji in a cleaned text. The ordinary text comes back as it is.
  public static string Mark(string text)
  {
    StringBuilder marked = null;
    int from = 0,
      at = 0;
    while (at < text.Length)
    {
      // Letters, digits and Hangul, but for a digit that starts a keycap.
      int length = text[at] < 0x2000 && !Keycaps(text, at) ? 0 : Length(text, at);
      if (length == 0)
      {
        at += char.IsHighSurrogate(text[at]) && at + 1 < text.Length ? 2 : 1;
        continue;
      }
      marked ??= new StringBuilder(text.Length + 16);
      marked.Append(text, from, at - from);
      marked.Append(ChatLine.EmojiStart).Append('u');
      Key(marked, text, at, length);
      marked.Append(ChatLine.EmojiEnd);
      from = at += length;
    }
    return marked == null ? text : marked.Append(text, from, text.Length - from).ToString();
  }

  private static bool Keycaps(string text, int at) =>
    text[at] is >= '0' and <= '9' or '#' or '*'
    && (Code(text, at + 1) == Keycap || (Code(text, at + 1) == Colored && Code(text, at + 2) == Keycap));

  // How many characters the emoji that starts here takes; 0 for none.
  private static int Length(string text, int at)
  {
    if (Keycaps(text, at))
      return Code(text, at + 1) == Keycap ? 2 : 3;
    int code = Code(text, at);
    if (IsFlagLetter(code))
      return IsFlagLetter(Code(text, at + 2)) ? 4 : 0;
    int end = One(text, at);
    if (end == at)
      return 0;
    // A family, a job, a flag with a sign on it: several joined into one.
    while (Code(text, end) == Joiner)
    {
      int next = One(text, end + 1, joined: true);
      if (next == end + 1)
        break;
      end = next;
    }
    return end - at;
  }

  // The end of one emoji with its color and skin; where it starts when there is none.
  private static int One(string text, int at, bool joined = false)
  {
    int code = Code(text, at);
    int end = at + (code > 0xFFFF ? 2 : 1);
    bool colored = Code(text, end) == Colored;
    bool picture =
      code is >= 0x1F300 and <= 0x1FAFF or 0x1F004 or 0x1F0CF or 0x1F18E or >= 0x1F191 and <= 0x1F19A
      || code is 0x1F201 or 0x1F21A or 0x1F22F or >= 0x1F232 and <= 0x1F23A or 0x1F250 or 0x1F251
      || (code is > 0 and <= 0xFFFF && Pictures.IndexOf((char)code) >= 0)
      // Signs that are words unless asked to be a picture, or part of one.
      || ((colored || joined) && code is 0xA9 or 0xAE or >= 0x203C and <= 0x3299 or >= 0x1F170 and <= 0x1F17F);
    if (!picture)
      return at;
    if (colored)
      end++;
    if (Code(text, end) is >= 0x1F3FB and <= 0x1F3FF)
      end += 2;
    // England, Scotland and Wales spell their names in tags.
    while (Code(text, end) is >= 0xE0020 and <= 0xE007F)
      end += 2;
    return end;
  }

  private static bool IsFlagLetter(int code) => code is >= 0x1F1E6 and <= 0x1F1FF;

  // 0 past the end and for half a pair.
  private static int Code(string text, int at) =>
    at >= text.Length ? 0
    : !char.IsSurrogate(text[at]) ? text[at]
    : char.IsHighSurrogate(text[at]) && at + 1 < text.Length && char.IsLowSurrogate(text[at + 1])
      ? char.ConvertToUtf32(text[at], text[at + 1])
    : 0;

  // The file names leave the color sign out, but for joined emoji.
  private static void Key(StringBuilder key, string text, int at, int length)
  {
    bool joined = text.IndexOf((char)Joiner, at, length) >= 0;
    bool first = true;
    for (int i = at; i < at + length; i++)
    {
      int code = Code(text, i);
      if (code > 0xFFFF)
        i++;
      if (code == Colored && !joined)
        continue;
      if (!first)
        key.Append('-');
      first = false;
      key.Append(code.ToString("x", CultureInfo.InvariantCulture));
    }
  }
}

namespace ElementDiscord.Chat;

// The letters people decorate their names with (𝐒𝐤𝐲, 🅢, ⓢ, ꜱ). They are symbols few fonts have, so each is
// written as the plain letter it stands for.
internal static class FancyLetters
{
  private const string SmallCapitals = "ᴀʙᴄᴅᴇꜰɢʜɪᴊᴋʟᴍɴᴏᴘǫʀꜱᴛᴜᴠᴡxʏᴢ";

  // '\0' for anything else.
  public static char Plain(char high, char low) => Plain(char.ConvertToUtf32(high, low));

  public static char Plain(char letter) =>
    letter switch
    {
      >= '\u24B6' and <= '\u24CF' => (char)('A' + letter - '\u24B6'),
      >= '\u24D0' and <= '\u24E9' => (char)('a' + letter - '\u24D0'),
      // Letters the mathematical set below leaves to older symbols.
      '\u212C' => 'B',
      '\u2102' or '\u212D' => 'C',
      '\u2130' => 'E',
      '\u2131' => 'F',
      '\u210B' or '\u210C' or '\u210D' => 'H',
      '\u2110' or '\u2111' => 'I',
      '\u2112' => 'L',
      '\u2133' => 'M',
      '\u2115' => 'N',
      '\u2119' => 'P',
      '\u211A' => 'Q',
      '\u211B' or '\u211C' or '\u211D' => 'R',
      '\u2124' or '\u2128' => 'Z',
      '\u212F' => 'e',
      '\u210A' => 'g',
      '\u210E' => 'h',
      '\u2134' => 'o',
      _ => letter >= '\u01EB' && SmallCapitals.IndexOf(letter) is >= 0 and var at ? (char)('a' + at) : '\0',
    };

  private static char Plain(int code)
  {
    // Thirteen alphabets of capitals and small letters, bold to typewriter, then five sets of digits.
    if (code is >= 0x1D400 and <= 0x1D6A3)
    {
      int letter = (code - 0x1D400) % 52;
      return (char)(letter < 26 ? 'A' + letter : 'a' + letter - 26);
    }
    if (code is >= 0x1D7CE and <= 0x1D7FF)
      return (char)('0' + (code - 0x1D7CE) % 10);
    // In boxes and circles. 🅰 and its like are emoji only when asked to be, which a sign after them does.
    if (code is >= 0x1F130 and <= 0x1F149)
      return (char)('A' + code - 0x1F130);
    if (code is >= 0x1F150 and <= 0x1F169)
      return (char)('A' + code - 0x1F150);
    if (code is >= 0x1F170 and <= 0x1F189)
      return (char)('A' + code - 0x1F170);
    return '\0';
  }
}

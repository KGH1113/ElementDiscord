using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Reads a GIF into whole frames, bottom row first as Unity wants them. Any thread. The file comes from strangers:
// every size and index is checked, and one cut short gives the frames before the cut.
internal sealed class GifFile
{
  // More than this in frames is played at a lower rate, and larger ones are made smaller.
  public const int MostFrames = 90;
  private const int MostPixels = 3 * 1024 * 1024;
  private const int LargestSide = 2048,
    MostWork = 400 * 1024 * 1024;

  public int Width { get; private set; }
  public int Height { get; private set; }

  public readonly List<Color32[]> Frames = new();

  // When each frame ends, in milliseconds from the start.
  public readonly List<int> Ends = new();

  private readonly byte[] _data;
  private int _at;
  private int _screenWidth,
    _screenHeight;

  private GifFile(byte[] data) => _data = data;

  public static bool Is(byte[] data) => data is { Length: > 13 } && data[0] == 'G' && data[1] == 'I' && data[2] == 'F';

  // Null for data without one good frame.
  public static GifFile Read(byte[] data)
  {
    if (!Is(data))
      return null;
    var gif = new GifFile(data);
    try
    {
      gif.Read();
    }
    catch (IndexOutOfRangeException)
    {
      // Cut short.
    }
    return gif.Frames.Count == 0 ? null : gif;
  }

  private void Read()
  {
    _at = 6;
    _screenWidth = Short();
    _screenHeight = Short();
    int packed = Byte();
    _at += 2;
    if (_screenWidth == 0 || _screenHeight == 0 || _screenWidth > LargestSide || _screenHeight > LargestSide)
      return;
    Color32[] shared = (packed & 0x80) != 0 ? Palette(2 << (packed & 7)) : null;
    int count = Math.Min(CountFrames(), MostWork / (_screenWidth * _screenHeight));
    int step = Math.Max(1, (count + MostFrames - 1) / MostFrames);
    int kept = Math.Max(1, (count + step - 1) / step);
    float scale = Mathf.Min(1, Mathf.Sqrt(MostPixels / (float)kept / (_screenWidth * _screenHeight)));
    Width = Math.Max(1, (int)(_screenWidth * scale));
    Height = Math.Max(1, (int)(_screenHeight * scale));

    var canvas = new Color32[_screenWidth * _screenHeight];
    Color32[] before = null;
    int clock = 0,
      delay = 100,
      disposal = 0,
      clear = -1;
    for (int index = 0; index < count; )
      switch (Byte())
      {
        case 0x21 when Byte() == 0xF9:
          _at++;
          int flags = Byte();
          // Browsers play a GIF that asks for no pause at ten frames a second.
          delay = Short() * 10 is > 10 and var asked ? asked : 100;
          clear = Byte();
          if ((flags & 1) == 0)
            clear = -1;
          disposal = (flags >> 2) & 7;
          _at++;
          break;
        case 0x21:
          SkipBlocks();
          break;
        case 0x2C:
          int left = Short(),
            top = Short(),
            width = Short(),
            height = Short(),
            local = Byte();
          Color32[] palette = (local & 0x80) != 0 ? Palette(2 << (local & 7)) : shared;
          if (disposal == 3)
            before = (Color32[])canvas.Clone();
          Draw(canvas, left, top, width, height, (local & 0x40) != 0, palette, clear);
          clock += delay;
          if (index % step == 0)
          {
            Frames.Add(Whole(canvas));
            Ends.Add(clock);
          }
          else
            Ends[^1] = clock;
          index++;
          if (disposal == 2)
            Clear(canvas, left, top, width, height);
          else if (disposal == 3 && before != null)
            canvas = before;
          (delay, disposal, clear) = (100, 0, -1);
          break;
        default:
          return;
      }
  }

  private Color32[] Whole(Color32[] canvas)
  {
    var upright = new Color32[canvas.Length];
    for (int y = 0; y < _screenHeight; y++)
      Array.Copy(canvas, y * _screenWidth, upright, (_screenHeight - 1 - y) * _screenWidth, _screenWidth);
    return Width == _screenWidth && Height == _screenHeight
      ? upright
      : PixelScale.Down(upright, _screenWidth, _screenHeight, Width, Height);
  }

  private void Clear(Color32[] canvas, int left, int top, int width, int height)
  {
    int across = Math.Min(width, _screenWidth - left);
    for (int y = top; across > 0 && y < Math.Min(top + height, _screenHeight); y++)
      Array.Clear(canvas, y * _screenWidth + left, across);
  }

  private void Draw(
    Color32[] canvas,
    int left,
    int top,
    int width,
    int height,
    bool interlaced,
    Color32[] palette,
    int clear
  )
  {
    var lines = new Lines(height, interlaced);
    int x = 0;
    int y = lines.Next();
    foreach (byte color in Pixels(width * (long)height))
    {
      int column = left + x,
        row = top + y;
      if (color != clear && palette != null && color < palette.Length && column < _screenWidth && row < _screenHeight)
        canvas[row * _screenWidth + column] = palette[color];
      if (++x < width)
        continue;
      x = 0;
      y = lines.Next();
      if (y < 0)
        break;
    }
    SkipBlocks();
  }

  // The colors of one picture, unpacked from its LZW codes. Leaves off in the block it ended in.
  private byte[] Pixels(long count)
  {
    int first = Byte();
    if (first is < 1 or > 11 || count > LargestSide * (long)LargestSide)
      return Array.Empty<byte>();
    var result = new byte[count];
    var prefix = new short[4096];
    var suffix = new byte[4096];
    var stack = new byte[4097];
    int clear = 1 << first,
      end = clear + 1;
    for (int i = 0; i < clear; i++)
      suffix[i] = (byte)i;
    int size = first + 1,
      free = end + 1,
      previous = -1,
      bits = 0,
      held = 0,
      left = 0,
      head = 0;
    long written = 0;
    while (written < count)
    {
      while (held < size)
      {
        if (left == 0 && (left = Byte()) == 0)
        {
          // The end of the data; SkipBlocks looks for it again.
          _at--;
          return result;
        }
        bits |= Byte() << held;
        held += 8;
        left--;
      }
      int code = bits & ((1 << size) - 1);
      bits >>= size;
      held -= size;
      if (code == clear)
      {
        (size, free, previous) = (first + 1, end + 1, -1);
        continue;
      }
      if (code == end || code > free || (code == free && previous < 0))
        break;
      int depth = 0,
        walk = code;
      if (code == free)
      {
        stack[depth++] = (byte)head;
        walk = previous;
      }
      for (; walk > end && depth < 4096; walk = prefix[walk])
        stack[depth++] = suffix[walk];
      head = suffix[walk];
      stack[depth++] = (byte)head;
      while (depth > 0 && written < count)
        result[written++] = stack[--depth];
      if (previous >= 0 && free < 4096)
      {
        prefix[free] = (short)previous;
        suffix[free] = (byte)head;
        if (++free == 1 << size && size < 12)
          size++;
      }
      previous = code;
    }
    _at += left;
    return result;
  }

  // Walks the file once without unpacking anything.
  private int CountFrames()
  {
    int start = _at,
      count = 0;
    try
    {
      while (true)
      {
        int kind = Byte();
        if (kind == 0x21)
          _at++;
        else if (kind == 0x2C)
        {
          _at += 8;
          int packed = Byte();
          _at += (packed & 0x80) != 0 ? 3 * (2 << (packed & 7)) : 0;
          _at++;
          count++;
        }
        else
          break;
        SkipBlocks();
      }
    }
    catch (IndexOutOfRangeException)
    {
      // Cut short: the frames up to there still count.
    }
    _at = start;
    return count;
  }

  private void SkipBlocks()
  {
    for (int length = Byte(); length != 0; length = Byte())
      _at += length;
  }

  private Color32[] Palette(int count)
  {
    var colors = new Color32[count];
    for (int i = 0; i < count; i++)
      colors[i] = new Color32((byte)Byte(), (byte)Byte(), (byte)Byte(), 255);
    return colors;
  }

  private int Byte() => _data[_at++];

  private int Short() => Byte() | (Byte() << 8);

  // The order a picture's rows come in: from the top, or every eighth, fourth and second first.
  private sealed class Lines
  {
    private static readonly int[] Starts = { 0, 4, 2, 1 },
      Steps = { 8, 8, 4, 2 };
    private readonly int _height;
    private readonly bool _interlaced;
    private int _pass;
    private int _next;

    public Lines(int height, bool interlaced)
    {
      _height = height;
      _interlaced = interlaced;
    }

    // -1 after the last.
    public int Next()
    {
      if (!_interlaced)
        return _next < _height ? _next++ : -1;
      while (_next >= _height)
      {
        if (++_pass > 3)
          return -1;
        _next = Starts[_pass];
      }
      int line = _next;
      _next += Steps[_pass];
      return line;
    }
  }
}

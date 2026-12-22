using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Makes a picture smaller by averaging what falls into each new pixel. Any thread.
internal static class PixelScale
{
  // A texture's smaller levels: each half the one before it, the last a single pixel.
  public static IEnumerable<Color32[]> Smaller(Color32[] pixels, int width, int height)
  {
    while (width > 1 || height > 1)
    {
      int toWidth = Math.Max(1, width / 2),
        toHeight = Math.Max(1, height / 2);
      pixels = Down(pixels, width, height, toWidth, toHeight);
      (width, height) = (toWidth, toHeight);
      yield return pixels;
    }
  }

  public static Color32[] Down(Color32[] source, int width, int height, int toWidth, int toHeight)
  {
    var result = new Color32[toWidth * toHeight];
    for (int y = 0; y < toHeight; y++)
    {
      int top = y * height / toHeight,
        bottom = Math.Max(top + 1, (y + 1) * height / toHeight);
      for (int x = 0; x < toWidth; x++)
      {
        int left = x * width / toWidth,
          right = Math.Max(left + 1, (x + 1) * width / toWidth);
        int r = 0,
          g = 0,
          b = 0,
          a = 0;
        for (int row = top; row < bottom; row++)
        for (int at = row * width + left; at < row * width + right; at++)
        {
          Color32 pixel = source[at];
          // What cannot be seen has no color to give.
          r += pixel.r * pixel.a;
          g += pixel.g * pixel.a;
          b += pixel.b * pixel.a;
          a += pixel.a;
        }
        int count = (bottom - top) * (right - left);
        if (a != 0)
          result[y * toWidth + x] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / count));
      }
    }
    return result;
  }
}

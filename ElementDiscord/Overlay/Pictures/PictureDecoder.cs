using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// A PNG or JPEG file as a texture. Game thread.
internal static class PictureDecoder
{
  // Of a stranger's picture.
  private const int LongestSide = 1024;

  // Readable, for a picture still to be worked on. Null for data that is no picture, or one with a longer side.
  public static Texture2D Read(byte[] data, int longestSide = LongestSide)
  {
    var texture = Make(2, 2, mips: false);
    if (texture.LoadImage(data) && texture.width <= longestSide && texture.height <= longestSide)
      return texture;
    Object.Destroy(texture);
    return null;
  }

  // Ready to draw, also smaller than it is.
  public static Texture2D Whole(byte[] data) => Whole(data, LongestSide);

  public static Texture2D Whole(byte[] data, int longestSide)
  {
    Texture2D read = Read(data, longestSide);
    if (read == null)
      return null;
    Texture2D texture = From(read.GetPixels32(), read.width, read.height);
    Object.Destroy(read);
    return texture;
  }

  // Fills the smaller levels itself. Left to Unity, they stayed a new texture's gray on a Windows PC, and lay over
  // every picture drawn smaller than it is.
  public static Texture2D From(Color32[] pixels, int width, int height, bool mips = true)
  {
    Texture2D texture = Make(width, height, mips);
    texture.SetPixels32(pixels);
    int level = 0;
    if (mips)
      foreach (Color32[] smaller in PixelScale.Smaller(pixels, width, height))
        texture.SetPixels32(smaller, ++level);
    texture.Apply(false, true);
    return texture;
  }

  public static Texture2D Make(int width, int height, bool mips) =>
    new(width, height, TextureFormat.RGBA32, mips)
    {
      hideFlags = HideFlags.HideAndDontSave,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear,
    };
}

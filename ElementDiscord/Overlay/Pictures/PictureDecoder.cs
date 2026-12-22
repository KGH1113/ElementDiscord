using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// A PNG or JPEG file as a texture. Game thread.
internal static class PictureDecoder
{
  private const int LargestSide = 1024;

  // Readable, for a picture still to be worked on. Null for data that is no picture of a sensible size.
  public static Texture2D Read(byte[] data)
  {
    var texture = Make(2, 2, mips: false);
    if (texture.LoadImage(data) && texture.width <= LargestSide && texture.height <= LargestSide)
      return texture;
    Object.Destroy(texture);
    return null;
  }

  // Ready to draw, also smaller than it is.
  public static Texture2D Whole(byte[] data)
  {
    Texture2D read = Read(data);
    if (read == null)
      return null;
    Texture2D texture = From(read.GetPixels32(), read.width, read.height);
    Object.Destroy(read);
    return texture;
  }

  public static Texture2D From(Color32[] pixels, int width, int height, bool mips = true)
  {
    Texture2D texture = Make(width, height, mips);
    texture.SetPixels32(pixels);
    texture.Apply(mips, true);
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

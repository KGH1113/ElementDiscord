using UnityEngine;

namespace ElementDiscord.Overlay.Avatars;

// Cuts a picture round in its own pixels, so its edge is smooth and drawing it needs no mask.
internal static class RoundPicture
{
  private const int LargestSide = 256;

  // Null for data that is no picture of a sensible size.
  public static Texture2D Decode(byte[] png)
  {
    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave };
    if (!texture.LoadImage(png) || texture.width > LargestSide || texture.height > LargestSide)
    {
      Object.Destroy(texture);
      return null;
    }
    Color32[] pixels = texture.GetPixels32();
    Cut(pixels, texture.width, texture.height);
    // LoadImage picks the format, and a JPEG would come without room for the edge.
    var round = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, true)
    {
      hideFlags = HideFlags.HideAndDontSave,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Trilinear,
    };
    round.SetPixels32(pixels);
    round.Apply(true, true);
    Object.Destroy(texture);
    return round;
  }

  internal static void Cut(Color32[] pixels, int width, int height)
  {
    float radius = Mathf.Min(width, height) * .5f;
    for (int y = 0; y < height; y++)
    for (int x = 0; x < width; x++)
    {
      float dx = x + .5f - width * .5f,
        dy = y + .5f - height * .5f;
      float cover = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
      ref Color32 pixel = ref pixels[y * width + x];
      pixel.a = (byte)(pixel.a * cover);
    }
  }
}

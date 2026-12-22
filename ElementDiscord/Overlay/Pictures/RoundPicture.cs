using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Cuts a picture round in its own pixels, so its edge is smooth and drawing it needs no mask.
internal static class RoundPicture
{
  public static Texture2D Decode(byte[] data)
  {
    Texture2D read = PictureDecoder.Read(data);
    if (read == null)
      return null;
    Color32[] pixels = read.GetPixels32();
    Cut(pixels, read.width, read.height);
    Texture2D round = PictureDecoder.From(pixels, read.width, read.height);
    Object.Destroy(read);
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

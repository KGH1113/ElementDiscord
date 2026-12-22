using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Editing.Guide;

// The guide's pictures of Discord's pages, inside the mod's DLL. Each is decoded when its step first shows and all
// are let go when the guide closes.
internal sealed class GuidePictures : IDisposable
{
  private readonly Dictionary<string, Texture2D> _made = new();

  // Where a picture's bytes come from; the Unity preview compiles the sources without the DLL's resources.
  internal static Func<string, Stream> Source { get; set; } =
    name => typeof(GuidePictures).Assembly.GetManifestResourceStream("ElementDiscord.Guide." + name + ".jpg");

  // Null when the picture is missing: the step still has its words.
  public Texture Of(string name)
  {
    if (_made.TryGetValue(name, out Texture2D made))
      return made;
    using Stream stream = Source(name);
    if (stream == null)
      return null;
    using var bytes = new MemoryStream();
    stream.CopyTo(bytes);
    var texture = new Texture2D(2, 2, TextureFormat.RGB24, true)
    {
      hideFlags = HideFlags.HideAndDontSave,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Trilinear,
    };
    texture.LoadImage(bytes.ToArray(), true);
    return _made[name] = texture;
  }

  public void Dispose()
  {
    foreach (Texture2D texture in _made.Values)
      if (Application.isPlaying)
        Object.Destroy(texture);
      else
        Object.DestroyImmediate(texture);
    _made.Clear();
  }
}

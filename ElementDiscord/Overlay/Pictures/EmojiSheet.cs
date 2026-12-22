using System;
using System.Collections.Generic;
using ElementDiscord.Chat;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// Emoji as TextMeshPro draws them inside words: one sheet of cells, each lent to an emoji while it is in use. An
// emoji has its cell before its picture comes, so nothing in the text moves when it does. Game thread.
internal sealed class EmojiSheet : IDisposable
{
  private const string Name = "ElementDiscord Emoji";
  private const int Side = 1024,
    Cell = 64,
    // Around each picture, so a neighbor never shows at its edge.
    Edge = 2,
    Across = Side / Cell,
    Levels = 4;

  // As large beside the words as in Discord, and how far one hangs below the line.
  private const float Scale = 1.22f,
    Above = .84f;

  // A chat with more emoji on screen than cells: how long before the unused ones are looked for.
  private const long CrowdedMs = 10000;

  private readonly PictureLoader _loader;
  private readonly Action _changed;
  private readonly Dictionary<string, Lent> _lent = new();
  private readonly Stack<int> _free = new();
  private Texture2D _sheet;
  private Texture2D _blank;
  private Material _material;
  private TMP_SpriteAsset _sprites;
  private bool _crowded;
  private long _lookedMs;

  // Goes up when every text writes its emoji anew; a cell not written since is unused.
  private int _round;

  public EmojiSheet(PictureLoader loader, Action changed)
  {
    _loader = loader;
    _changed = changed;
    for (int cell = Across * Across - 1; cell >= 0; cell--)
      _free.Push(cell);
  }

  public string Tag(string key)
  {
    if (_lent.TryGetValue(key, out Lent lent))
    {
      lent.Round = _round;
      return lent.Tag;
    }
    string address = ChatEmoji.Address(key);
    if (address == null || !Ready())
      return null;
    if (_free.Count == 0 && !TakeUnused())
    {
      _crowded = true;
      return null;
    }
    int cell = _free.Pop();
    _lent[key] = lent = new Lent
    {
      Cell = cell,
      Round = _round,
      Tag = "<sprite=\"" + Name + "\" index=" + cell + ">",
    };
    Copy(_blank, cell);
    _loader.Load(address, data => Came(key, lent, data));
    return lent.Tag;
  }

  public void Tick(long nowMs)
  {
    if (!_crowded || nowMs - _lookedMs < CrowdedMs)
      return;
    _lookedMs = nowMs;
    _crowded = false;
    _round++;
    _changed();
  }

  public void Dispose()
  {
    _lent.Clear();
    // TextMeshPro keeps the asset it was told of by name, so the next session takes this one up again.
    if (_blank != null)
      Object.Destroy(_blank);
    _blank = null;
  }

  private void Came(string key, Lent lent, byte[] data)
  {
    // Its cell may be another emoji's by now.
    if (_blank == null || !_lent.TryGetValue(key, out Lent now) || now != lent)
      return;
    Texture2D read = data == null ? null : PictureDecoder.Read(data);
    if (read == null)
    {
      // Words stand in from now on.
      if (lent.Tag != null)
        _free.Push(lent.Cell);
      lent.Tag = null;
      _changed();
      return;
    }
    Texture2D cell = PictureDecoder.From(Fit(read), Cell, Cell);
    Copy(cell, lent.Cell);
    Object.Destroy(cell);
    Object.Destroy(read);
  }

  // In the middle of its cell, as large as fits.
  private static Color32[] Fit(Texture2D read)
  {
    const int room = Cell - 2 * Edge;
    float scale = Mathf.Min(1, room / (float)Mathf.Max(read.width, read.height));
    int width = Mathf.Max(1, Mathf.RoundToInt(read.width * scale)),
      height = Mathf.Max(1, Mathf.RoundToInt(read.height * scale));
    Color32[] small = PixelScale.Down(read.GetPixels32(), read.width, read.height, width, height);
    var cell = new Color32[Cell * Cell];
    int left = (Cell - width) / 2,
      bottom = (Cell - height) / 2;
    for (int y = 0; y < height; y++)
      Array.Copy(small, y * width, cell, (bottom + y) * Cell + left, width);
    return cell;
  }

  private bool TakeUnused()
  {
    string unused = null;
    foreach (var pair in _lent)
      if (pair.Value.Round < _round && pair.Value.Tag != null)
      {
        unused = pair.Key;
        break;
      }
    if (unused == null)
      return false;
    _free.Push(_lent[unused].Cell);
    _lent.Remove(unused);
    return true;
  }

  // On the graphics card, so the sheet is never uploaded whole.
  private void Copy(Texture2D from, int cell)
  {
    for (int level = 0; level < Levels; level++)
    {
      int side = Cell >> level;
      Graphics.CopyTexture(from, 0, level, 0, 0, side, side, _sheet, 0, level, cell % Across * side, cell / Across * side);
    }
  }

  private bool Ready()
  {
    if (_blank != null)
      return _sprites != null;
    _blank = PictureDecoder.From(new Color32[Cell * Cell], Cell, Cell);
    int hash = TMP_TextUtilities.GetHashCode(Name);
    if (MaterialReferenceManager.TryGetSpriteAsset(hash, out _sprites) && _sprites != null)
    {
      _sheet = (Texture2D)_sprites.spriteSheet;
      return true;
    }
    Shader shader = Shader.Find("TextMeshPro/Sprite") ?? Shader.Find("UI/Default");
    if (shader == null)
      return false;
    _sheet = new Texture2D(Side, Side, TextureFormat.RGBA32, Levels, false)
    {
      hideFlags = HideFlags.HideAndDontSave,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Trilinear,
    };
    _sheet.Apply(false, true);
    _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = _sheet };
    _sprites = Sprites(hash);
    MaterialReferenceManager.AddSpriteAsset(hash, _sprites);
    return true;
  }

  private TMP_SpriteAsset Sprites(int hash)
  {
    var sprites = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
    sprites.name = Name;
    sprites.hideFlags = HideFlags.HideAndDontSave;
    sprites.hashCode = hash;
    sprites.spriteSheet = _sheet;
    var metrics = new GlyphMetrics(Cell, Cell, 0, Cell * Above, Cell);
    for (int cell = 0; cell < Across * Across; cell++)
    {
      var place = new GlyphRect(cell % Across * Cell, cell / Across * Cell, Cell, Cell);
      var glyph = new TMP_SpriteGlyph((uint)cell, metrics, place, Scale, 0);
      sprites.spriteGlyphTable.Add(glyph);
      sprites.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, sprites, glyph) { name = "e" + cell });
    }
    sprites.UpdateLookupTables();
    // Last: with a material but no version, TextMeshPro takes an asset for an old one and rewrites its tables.
    sprites.material = _material;
    return sprites;
  }

  private sealed class Lent
  {
    public int Cell;
    public int Round;

    // Null once its picture could not be had.
    public string Tag;
  }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// Clicks on covered pictures. Element's overlay takes no clicks, so that none is kept from the game: this looks
// where the pointer is instead, and the game gets the click too. Game thread.
internal static class SpoilerClicks
{
  private static readonly List<Cover> Covers = new();

  // Where the mouse button went down this frame, if it did. The preview's project has no such mouse.
  internal static Func<Vector2?> Pressed { get; set; } = Mouse;

  // Until the answer is disposed of, a click inside place calls clicked.
  public static IDisposable Watch(RectTransform place, Action clicked)
  {
    var cover = new Cover { Place = place, Clicked = clicked };
    Covers.Add(cover);
    return cover;
  }

  public static void Tick()
  {
    if (Covers.Count != 0 && Pressed() is { } at)
      Click(at);
  }

  // While a level hides the pointer, the mouse button plays the game.
  private static Vector2? Mouse() =>
    Cursor.visible && Input.GetMouseButtonDown(0) ? Input.mousePosition : (Vector2?)null;

  internal static void Click(Vector2 at)
  {
    // One that is clicked goes away with its cover.
    for (int i = Covers.Count - 1; i >= 0; i--)
      if (i < Covers.Count && Covers[i].Holds(at))
        Covers[i].Clicked();
  }

  private sealed class Cover : IDisposable
  {
    public RectTransform Place;
    public Action Clicked;

    public bool Holds(Vector2 at)
    {
      if (Place == null || !Place.gameObject.activeInHierarchy)
        return false;
      Canvas canvas = Place.GetComponentInParent<Canvas>();
      Camera camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
      return RectTransformUtility.RectangleContainsScreenPoint(Place, at, camera);
    }

    public void Dispose() => Covers.Remove(this);
  }
}

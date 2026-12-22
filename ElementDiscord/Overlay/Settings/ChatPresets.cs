using System;
using System.Reflection;
using ElementDiscord.Overlay.Look;
using UnityEngine;

namespace ElementDiscord.Overlay.Settings;

/// <summary>
/// What one click changes on a chat element: a look (<see cref="ChatThemes"/>),
/// the way back to the defaults, and what the editing screen's other previews
/// are told to show.
/// </summary>
internal static class ChatPresets
{
  /// <summary>What <see cref="ChatSettings.Look"/> holds after each look.</summary>
  public const int DarkLook = 0,
    AshLook = 1,
    OnyxLook = 2,
    LightLook = 3,
    ClearLook = 4;

  // A small preview's width in text sizes.
  private const float ThumbnailEms = 13;

  private static readonly FieldInfo[] Fields = typeof(ChatSettings).GetFields(
    BindingFlags.Instance | BindingFlags.Public
  );

  private static readonly Action<ChatSettings>[] Looks =
  {
    ChatThemes.Dark,
    ChatThemes.Ash,
    ChatThemes.Onyx,
    ChatThemes.Light,
    ChatThemes.Clear,
  };

  public static void Apply(ChatSettings settings, int look)
  {
    Looks[look](settings);
    settings.Look = look;
  }

  /// <summary>
  /// For a look's small preview only: two short messages in an element just
  /// wide enough for them. Never applied to an element.
  /// </summary>
  public static void Thumbnail(ChatSettings settings)
  {
    settings.Height = 2400;
    settings.FixedHeight = false;
    settings.Align = 0;
    settings.Lines = 1;
    settings.LimitLines = true;
    settings.Width = Mathf.Round(ChatMeasures.Size(settings.FontSize) * ThumbnailEms);
    settings.Spacing = 6;
    settings.Density = ChatDensity.Cozy;
    settings.ShowAvatars = true;
    settings.ShowNames = true;
    settings.ShowTimes = false;
    settings.ShowChannel = false;
    settings.FadeTop = false;
    settings.HideOld = false;
    settings.Sample = ChatSampleMode.Specimen;
  }

  /// <summary>For the editing screen's second scene only: the same element, showing what the first scene shows.</summary>
  public static void Mirror(ChatSettings settings) => settings.Sample = ChatSampleMode.Mirror;

  /// <summary>Everything back to how a new chat element starts.</summary>
  public static void Reset(ChatSettings settings)
  {
    ChatSettings fresh = new();
    foreach (FieldInfo field in Fields)
      field.SetValue(settings, field.GetValue(fresh));
  }
}

using System;
using ElementDiscord.Overlay.Look;
using UnityEngine;

namespace ElementDiscord.Overlay.Settings;

/// <summary>
/// What players change on the chat element. Element saves it with the layout
/// and profiles, so nothing here names an account, a server or a channel. The
/// connection is the session's (the editing screen's <c>ConnectionPanel</c>).
/// The field initializers are the defaults, Discord's Dark theme
/// (<see cref="ChatThemes.Dark"/>).
/// </summary>
/// <remarks>
/// Colors are Unity's own type rather than ElementKit's Paint: in the game
/// Unity's JsonUtility leaves Paint fields out of a save.
/// </remarks>
[Serializable]
public sealed class ChatSettings
{
  // ---- Messages ----


  /// <summary>With <see cref="LimitLines"/>, how many lines one message takes at most: 1 to <see cref="ChatMeasures.MostLines"/>.</summary>
  public int Lines = 3;

  /// <summary>Off, a message takes as many lines as it needs.</summary>
  public bool LimitLines = true;

  /// <summary>Off, messages stay until newer ones push them out.</summary>
  public bool HideOld;

  /// <summary>With <see cref="HideOld"/>, how long a message shows.</summary>
  public float HideAfterSeconds = 30;

  /// <summary>Messages grow fainter as they near the top of a full element.</summary>
  public bool FadeTop;

  // ---- Layout ----

  /// <summary><see cref="ChatDensity.Cozy"/> or <see cref="ChatDensity.Compact"/>.</summary>
  public int Density = ChatDensity.Cozy;

  public float Width = 420;

  /// <summary>How tall the element is; without <see cref="FixedHeight"/>, how tall it may grow.</summary>
  public float Height = 400;

  /// <summary>As tall with one message as with many.</summary>
  public bool FixedHeight = true;

  /// <summary>The side messages sit on: 0 left, 1 right, which mirrors Discord's layout.</summary>
  public int Align;

  /// <summary>Between two people's messages.</summary>
  public float Spacing = 12;

  // ---- Pictures ----

  /// <summary>Pictures, GIFs, stickers and what stands for a video. Off, a message of nothing else has only its name.</summary>
  public bool ShowPictures = true;

  /// <summary>The framed cards apps write and links unfold into. Off, a message of nothing else has their words in one line.</summary>
  public bool ShowCards = true;

  /// <summary>How tall one may be.</summary>
  public float PictureHeight = 160;

  // ---- Text ----

  /// <summary>A font of the overlay's; empty is the one players picked for the overlay.</summary>
  public string Font = "";

  public float FontSize = 18;
  public Color TextColor = new(.875f, .878f, .886f, 1f);

  /// <summary>A mention inside a message.</summary>
  public Color MentionColor = new(.663f, .733f, 1f, 1f);

  /// <summary>The edge around every word, in percent of the text size: 0 for none.</summary>
  public float Outline;
  public Color OutlineColor = Color.black;

  // ---- Names ----

  public bool ShowAvatars = true;
  public bool ShowNames = true;
  public bool ShowTimes = true;

  /// <summary>Names in the color their role has in the server.</summary>
  public bool RoleColors = true;

  /// <summary>A name without a role's color, and every name while <see cref="RoleColors"/> is off.</summary>
  public Color NameColor = new(.984f, .984f, .984f, 1f);

  /// <summary>Times.</summary>
  public Color TimeColor = new(.58f, .584f, .612f, 1f);

  // ---- Background ----

  /// <summary>One panel behind all the messages.</summary>
  public bool ShowPanel = true;
  public Color PanelColor = new(.102f, .102f, .118f, .94f);
  public float Rounding = 8;

  /// <summary>The channel's name over the messages.</summary>
  public bool ShowChannel = true;

  /// <summary>With <see cref="ShowChannel"/>, the server's name beside it. Off, as it may tell viewers more than players mean to.</summary>
  public bool ShowServer;

  /// <summary>A tint and a bar on messages that mention the player.</summary>
  public bool MarkMentions = true;

  // ---- Saved with the element, though no control sets them ----

  /// <summary>The look picked last (<see cref="ChatPresets"/>): the editing screen marks it.</summary>
  public int Look;

  /// <summary>
  /// Always 0 in a placed element. The editing screen's other previews set it in
  /// their copy of the settings (<see cref="ChatSampleMode"/>).
  /// </summary>
  public int Sample;

  /// <summary>Which version of these settings saved the element.</summary>
  public int Format = 1;
}

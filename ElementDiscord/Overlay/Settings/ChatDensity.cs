namespace ElementDiscord.Overlay.Settings;

/// <summary>What <see cref="ChatSettings.Density"/> holds: Discord's two ways to show messages.</summary>
internal static class ChatDensity
{
  /// <summary>A picture beside the name and time, with the words under them.</summary>
  public const int Cozy = 0;

  /// <summary>Time, name and words on one line.</summary>
  public const int Compact = 1;
}

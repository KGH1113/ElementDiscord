using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Overlay.Body;

/// <summary>An author's round picture, or a circle in their default color with their first letter until it comes.</summary>
internal static class AvatarView
{
  private static readonly UiColor Letter = UnityEngine.Color.white;

  public static View Body(ElementContext<ChatSettings> e, ItemSlot<ChatRow> row, Polled<int> pictures) =>
    ZStack(
        If(
          () => CurrentPictures.Avatar(row.Value.Line, pictures.Value) != null,
          () => Image(() => CurrentPictures.Avatar(row.Value.Line, pictures.Value), ContentMode.Fill),
          () =>
            ZStack(
              Circle().Fill(() => ChatRowStyle.AvatarFill(row.Value.Line)),
              Text(() => ChatRowStyle.Letter(row.Value.Name))
                .Font(() => ElementUI.Font.Custom(e.Settings.Font, ChatMeasures.LetterSize(e.Settings.FontSize)))
                .Foreground(Letter)
                .LineLimit(1)
            )
        )
      )
      .Frame(
        width: () => ChatMeasures.Avatar(e.Settings.FontSize),
        height: () => ChatMeasures.Avatar(e.Settings.FontSize)
      );
}

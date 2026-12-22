using ElementDiscord.Editing;
using ElementDiscord.Overlay.Body;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;

namespace ElementDiscord.Overlay;

/// <summary>
/// A Discord channel's messages on the overlay. Element finds it, places it and saves
/// its <see cref="ChatSettings"/>; it only reads the session's chat
/// (<see cref="Session.IChatSession.Display"/>), so nothing else in the mod drives it.
/// </summary>
[Element(ChatElement.Key, "Discord 채팅", "Discord chat", Scales = true)]
public sealed class ChatElement : OverlayElement<ChatSettings>
{
  internal const string Key = "discord-chat";

  // Element makes the editing screen on the element whose body is its preview, so both read one stage.
  private readonly ChatStage _stage = new();

  protected override View Body(ElementContext<ChatSettings> e) => ChatBody.Body(e, _stage);

  protected override View Toolbar(EditorViewModel<ChatSettings> vm) => ChatToolbar.Body(vm);

  protected override View Editor(EditorViewModel<ChatSettings> vm) => ChatEditor.Body(vm, _stage);
}

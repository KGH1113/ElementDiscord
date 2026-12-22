using ElementDiscord.Chat;
using ElementDiscord.Editing.Connection;
using ElementUI;

namespace ElementDiscord.Editing.Guide;

// Whether the guide is open and where the player is in it. It outlives closing, since they go back and forth
// between the game and the browser.
internal sealed class GuideState
{
  public State<bool> Open { get; } = new(false);
  public State<GuideStep> Step { get; }

  // hasApp: the app was made on another day, so only signing in is left.
  public GuideState(bool hasApp) => Step = new State<GuideStep>(hasApp ? GuideStep.SignIn : GuideStep.Create);

  public void Next() => Step.Value++;

  public void Back() => Step.Value--;

  // Signing in moves on to the channel by itself, and losing the sign-in moves back.
  [Pure]
  public static GuideStep Shown(GuideStep step, bool active, ConnectionState status) =>
    active && status != ConnectionState.SigningIn ? GuideStep.Channel
    : step == GuideStep.Channel ? GuideStep.SignIn
    : step;
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Market.Unity
{
    public sealed partial class MarketDirector
    {
        bool lookHintDone;

        bool CanChangeView() => Top == null && UiScreen.Width >= UiScreen.Height &&
            (Current == State.Explore || Current == State.Sitting);

        void HandleViewKeys(float dt)
        {
            var keys = Keyboard.current;
            if (keys == null || Time.unscaledTime < inputLockUntil) return;
            if (keys.rKey.wasPressedThisFrame)
            {
                rig.ResetView();
                FinishLookHint();
                return;
            }
            var turn = (keys.lKey.isPressed ? 1f : 0f) - (keys.jKey.isPressed ? 1f : 0f);
            var tilt = (keys.kKey.isPressed ? 1f : 0f) - (keys.iKey.isPressed ? 1f : 0f);
            if (turn != 0f || tilt != 0f) RotateView(turn * 110f * dt, tilt * 68f * dt);
            var closer = keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed;
            var farther = keys.minusKey.isPressed || keys.numpadMinusKey.isPressed;
            if (closer != farther) ZoomView((closer ? 1f : -1f) * dt);
        }

        void RotateView(float around, float tilt)
        {
            if (CanChangeView() && rig.Turn(around, tilt)) FinishLookHint();
        }

        void ZoomView(float amount)
        {
            if (CanChangeView() && rig.Zoom(amount)) FinishLookHint();
        }

        void TickLookHint()
        {
            if (lookHintDone || Current != State.Explore || Top != null || !walkHintDone) return;
            if (hints.Showing == HintPlate.Kind.Look && hints.ShownFor >= 6f) FinishLookHint();
            else if (hints.Showing == HintPlate.Kind.None && focus == null) hints.Show(HintPlate.Kind.Look);
        }

        void FinishLookHint()
        {
            lookHintDone = true;
            if (hints.Showing == HintPlate.Kind.Look) hints.Hide();
        }
    }
}

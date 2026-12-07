using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>Immersive VR with a simulated headset: the title's Enter VR, controller pointing, stick walking, snap turns, hops, A and B.</summary>
    public sealed class MarketVrPlaytests
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static bool Has(MarketReadout s, string text) => s.visibleText.Exists(t => t.Contains(text));

        static IEnumerator Pull(PlaytestSession<MarketReadout> p, int hand)
        {
            XrBridge.Sim.Hands[hand].Trigger = 1f;
            yield return p.Wait(0.25f);
            XrBridge.Sim.Hands[hand].Trigger = 0f;
            yield return p.Wait(0.3f);
        }

        static IEnumerator Press(PlaytestSession<MarketReadout> p, string label)
        {
            MarketPreview.VrAimButton(1, label);
            yield return p.Wait(0.3f);
            yield return Pull(p, 1);
        }

        static IEnumerator Button(PlaytestSession<MarketReadout> p, System.Action<XrSim.Hand> set, System.Action<XrSim.Hand> unset, int hand)
        {
            set(XrBridge.Sim.Hands[hand]);
            yield return p.Wait(0.25f);
            unset(XrBridge.Sim.Hands[hand]);
            yield return p.Wait(0.3f);
        }

        [UnityTest]
        public IEnumerator ImmersiveVrPlaysWithControllers()
        {
            XrBridge.Simulate = true;
            var sim = XrBridge.Sim;
            sim.Head = new Vector3(0, 1.6f, 0);
            sim.HeadRotation = Quaternion.identity;
            foreach (var h in sim.Hands) { h.Trigger = 0; h.Stick = Vector2.zero; h.A = h.B = false; }
            MarketDirector d = null;
            try
            {
                using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                    new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 25f });
                yield return p.Start(Scene);
                yield return p.WaitUntil("title shows", s => s.state == "Title");
                d = Object.FindAnyObjectByType<MarketDirector>();
                p.Check("the browser offers VR", _ => d.VrAvailable && !d.InVr);
                yield return p.Wait(0.5f);
                yield return p.Tap("ui:Enter VR");
                yield return p.WaitUntil("in VR", _ => d.InVr);
                yield return p.Wait(0.6f);
                p.Check("the title has no Enter VR button in VR", s => !Has(s, "Enter VR"));

                // The controller's trigger presses Start on the floating panel; the walk in is a blink.
                yield return Press(p, "Start");
                yield return p.WaitUntil("entered", s => s.state == "Explore", 10f);
                yield return p.Wait(0.4f);
                p.Check("the walk hint teaches the sticks", s => Has(s, "Push the left stick to walk"));
                p.Check("the player's own sprite is hidden in VR", _ => d.HeadsetPointer && d.InVr);

                // Point at a stall and pull: blink to its counter and its menu opens.
                var cafe = d.World.Interactables.Find(i => i.Id == "r3-thai");
                Assert.IsNotNull(cafe, "a stall");
                var aim = float.IsNaN(cafe.Base) ? (Vector3)cafe.Hit.center : WorldLook.Lift(cafe.Hit.center, cafe.Base);
                MarketPreview.VrAimStreet(1, aim.x, aim.y, -aim.z);
                yield return p.Wait(0.3f);
                yield return Pull(p, 1);
                yield return p.WaitUntil("the stall's menu opens", s => s.overlay == "MenuOverlay", 10f);
                yield return p.Wait(0.5f);
                yield return p.Capture("vr-menu");

                // B goes back to the street; A uses what is in reach.
                yield return Button(p, h => h.B = true, h => h.B = false, 1);
                yield return p.WaitUntil("menu closed", s => s.overlay == "");
                yield return p.WaitUntil("in reach", s => !string.IsNullOrEmpty(s.focus) && s.focus != "-");
                yield return Button(p, h => h.A = true, h => h.A = false, 1);
                yield return p.WaitUntil("A opened the menu", s => s.overlay == "MenuOverlay", 10f);
                yield return Button(p, h => h.B = true, h => h.B = false, 0);
                yield return p.WaitUntil("menu closed again", s => s.overlay == "");

                // Point at the open street by the gate and pull: a hop back there.
                var gate = new Vector2(22f, 9f);
                MarketPreview.VrAimStreet(1, gate.x, gate.y);
                yield return p.Wait(0.3f);
                yield return Pull(p, 1);
                yield return p.Wait(0.5f);
                p.Check("hopped back to the gate street", _ => Vector2.Distance(d.PlayerPosition, gate) < 0.3f);

                // Left stick: walk where the head looks (north, up the street).
                var start = d.PlayerPosition;
                sim.Hands[0].Stick = new Vector2(0, 1);
                yield return p.Wait(1f);
                sim.Hands[0].Stick = Vector2.zero;
                yield return p.Wait(0.3f);
                p.Check("the left stick walked forward", _ => d.PlayerPosition.y > start.y + 1.2f);

                // Right stick: one 45° snap turn per flick, each way.
                var yaw = d.Xr.Yaw;
                sim.Hands[1].Stick = new Vector2(1, 0);
                yield return p.Wait(0.5f);
                sim.Hands[1].Stick = Vector2.zero;
                yield return p.Wait(0.2f);
                p.Check("one snap turn", _ => Mathf.Abs(Mathf.DeltaAngle(d.Xr.Yaw, yaw + 45f)) < 0.5f);
                sim.Hands[1].Stick = new Vector2(-1, 0);
                yield return p.Wait(0.2f);
                sim.Hands[1].Stick = Vector2.zero;
                yield return p.Wait(0.2f);
                p.Check("and back", _ => Mathf.Abs(Mathf.DeltaAngle(d.Xr.Yaw, yaw)) < 0.5f);

                // Point at the street ahead and pull: a hop there.
                var here = d.PlayerPosition;
                var spot = here + new Vector2(0, 2.5f);
                MarketPreview.VrAimStreet(1, spot.x, spot.y);
                yield return p.Wait(0.3f);
                yield return Pull(p, 1);
                yield return p.Wait(0.5f);
                p.Check("hopped to the street spot", _ => Vector2.Distance(d.PlayerPosition, spot) < 0.3f);
                yield return p.Capture("vr-street");

                // B in the street pauses; the VR row is there; Seated play toggles; Exit VR goes back to the window.
                yield return Button(p, h => h.B = true, h => h.B = false, 1);
                yield return p.WaitUntil("paused", s => s.overlay == "PauseOverlay");
                yield return p.Wait(0.3f);
                p.Check("Pause offers Exit VR, Recenter and Seated play", s => Has(s, "Exit VR") && Has(s, "Recenter view") && Has(s, "Seated play"));
                yield return Press(p, "Seated play");
                p.Check("seated play on", _ => d.Options.Seated);
                yield return p.Capture("vr-pause");
                yield return Press(p, "Controls");
                yield return p.Wait(0.3f);
                p.Check("the guide teaches the controllers", s => Has(s, "Snap turn left or right"));
                yield return Button(p, h => h.B = true, h => h.B = false, 1);
                yield return p.Wait(0.3f);
                yield return Press(p, "Exit VR");
                yield return p.WaitUntil("back in the window", _ => !d.InVr);
                yield return p.Wait(0.5f);
                p.Check("Pause offers Enter VR again", s => Has(s, "Enter VR") && !Has(s, "Recenter view"));
                yield return p.Tap("ui:Resume");
                yield return p.WaitUntil("resumed", s => s.overlay == "");
            }
            finally
            {
                if (d != null && d.InVr) d.ToggleVr();
                XrBridge.Simulate = false;
                d?.SetSeated(false);
            }
        }
    }
}

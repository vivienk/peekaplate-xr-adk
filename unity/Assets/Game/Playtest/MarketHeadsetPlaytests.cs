using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Playtest
{
    /// <summary>A VR headset's browser (PICO and the like): the controller's pointer clicks with its trigger, and no key is ever pressed.</summary>
    public sealed class MarketHeadsetPlaytests
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static Vector2 ScreenPoint(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);

        /// <summary>Clicks a target until the condition holds (a far target takes a few clicks, each walking nearer).</summary>
        static IEnumerator ClickUntil(PlaytestSession<MarketReadout> p, string target, string what, System.Func<MarketReadout, bool> done, float timeout = 30f)
        {
            for (var i = 0; i < 5; i++)
            {
                yield return p.Tap(target);
                yield return p.Wait(0.5f);
                yield return p.WaitUntil("walking to " + target, s => done(s) || !s.hasDestination, 25f);
                yield return p.Wait(0.6f);
                var ok = false;
                p.Check("click " + target, s => { ok = done(s); return true; });
                if (ok) yield break;
            }
            yield return p.WaitUntil(what, done, timeout);
        }

        [UnityTest]
        public IEnumerator HeadsetPointerPlaysWithoutKeys()
        {
            BrowserDevice.Override = true;
            try
            {
                using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                    new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 25f });
                yield return p.Start(Scene);
                yield return p.WaitUntil("title shows", s => s.state == "Title");
                yield return p.Wait(0.5f);
                yield return p.Capture("headset-title");
                p.Check("the title shows no Enter key", s => !s.visibleText.Contains("Start a new market"));
                yield return p.Tap("center");
                yield return p.Tap("ui:Start");
                yield return p.WaitUntil("entered", s => s.state == "Explore");
                yield return p.Wait(0.5f);
                yield return p.Capture("headset-walk-hint");
                p.Check("the walk hint teaches the trigger", s => s.visibleText.Contains("Point at the street and pull the trigger to walk."));
                p.Check("no touch controls for a pointer", s => !s.touchMode && !s.touchVisible);

                // Rin, beside the gate: a click walks there and talks.
                yield return p.Tap("world:23.5,18.7");
                yield return p.WaitUntil("Rin talks", s => s.dialogueOpen, 20f);
                yield return p.Wait(1.2f);
                yield return p.Capture("headset-dialogue");
                p.Check("dialogue says click to continue", s => s.visibleText.Contains("Click to continue"));
                for (var i = 0; i < 8; i++)
                {
                    var open = true;
                    p.Check("dialogue", s => { open = s.dialogueOpen; return true; });
                    if (!open) break;
                    yield return p.Tap("center");
                    yield return p.Wait(0.3f);
                }
                yield return p.WaitUntil("dialogue closed", s => !s.dialogueOpen);
                yield return p.Wait(0.5f);
                yield return p.Capture("headset-prompt");

                // A slow trigger click (held for half a second) still walks.
                Assert.IsTrue(new MarketPlaytestAdapter().TryAim("world:24,13", out var upper), "upper street on screen");
                yield return p.Set("<Mouse>/position", upper);
                yield return p.Set("<Mouse>/leftButton", 1f);
                yield return p.Wait(0.5f);
                yield return p.Set("<Mouse>/leftButton", 0f);
                yield return p.WaitUntil("on the upper street", s => s.playerY < 14f && !s.hasDestination, 20f);
                yield return ClickUntil(p, "it:r2-cafe", "cafe menu opens", s => s.overlay == "MenuOverlay");
                yield return p.Wait(0.4f);
                yield return p.Capture("headset-menu");
                p.Check("menu shows no key footer", s => !s.visibleText.Contains("Close menu"));
                yield return p.Tap("close");
                yield return p.WaitUntil("closed", s => s.overlay == "");

                // Hold the trigger and drag on the street: the view turns, and nobody walks.
                var d = Object.FindAnyObjectByType<MarketDirector>();
                var camera = d.Rig;
                var yaw = camera.Yaw;
                var start = d.PlayerPosition;
                yield return p.Set("<Mouse>/position", ScreenPoint(0.42f, 0.45f));
                yield return p.Set("<Mouse>/leftButton", 1f);
                yield return p.Set("<Mouse>/position", ScreenPoint(0.50f, 0.50f));
                yield return p.Set("<Mouse>/position", ScreenPoint(0.60f, 0.55f));
                yield return p.Set("<Mouse>/leftButton", 0f);
                yield return p.WaitUntil("a trigger drag turned the view", _ => Mathf.Abs(Mathf.DeltaAngle(camera.Yaw, yaw)) > 20f);
                yield return p.Wait(0.3f);
                p.Check("looking did not walk", s => !s.hasDestination && Vector2.Distance(d.PlayerPosition, start) < 0.05f);
                yield return p.Capture("headset-turned");

                yield return p.Tap("ui:Pause");
                yield return p.WaitUntil("pause", s => s.overlay == "PauseOverlay");
                yield return p.Tap("ui:Controls");
                yield return p.Wait(0.4f);
                yield return p.Capture("headset-controls");
                p.Check("the guide teaches the trigger", s => s.visibleText.Contains("Click what you point at"));

                // A pointer drag scrolls the guide (no wheel or arrow keys on a headset's controller).
                ScrollRect list = null;
                foreach (var sr in Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
                    if (sr.isActiveAndEnabled && sr.transform.parent != null && sr.transform.parent.name == "ControlsGuide") list = sr;
                Assert.IsNotNull(list, "the guide's list");
                var top = list.verticalNormalizedPosition;
                var rect = list.GetComponent<RectTransform>();
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var from = (Vector2)((corners[0] + corners[2]) * 0.5f);
                yield return p.Set("<Mouse>/position", from);
                yield return p.Set("<Mouse>/leftButton", 1f);
                for (var i = 1; i <= 6; i++) yield return p.Set("<Mouse>/position", from + new Vector2(0f, Screen.height * 0.05f * i));
                yield return p.Set("<Mouse>/leftButton", 0f);
                yield return p.Wait(0.3f);
                yield return p.Capture("headset-controls-scrolled");
                p.Check("dragging the guide scrolled it", _ => list.verticalNormalizedPosition < top - 0.1f);
                yield return p.Tap("ui:Back");
                yield return p.Wait(0.3f);
                yield return p.Tap("ui:Resume");
                yield return p.WaitUntil("resumed", s => s.overlay == "");
            }
            finally
            {
                BrowserDevice.Override = null;
            }
        }
    }
}

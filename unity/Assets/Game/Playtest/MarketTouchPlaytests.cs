using System.Collections;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    public sealed class MarketTouchPlaytests
    {
        /// <summary>Taps a target until the condition holds (a far target takes a few taps, each walking nearer).</summary>
        static IEnumerator TapUntil(PlaytestSession<MarketReadout> p, string target, string what, System.Func<MarketReadout, bool> done, float timeout = 30f)
        {
            for (var i = 0; i < 5; i++)
            {
                yield return p.Tap(target);
                yield return p.Wait(0.5f);
                yield return p.WaitUntil("walking to " + target, s => done(s) || !s.hasDestination, 25f);
                yield return p.Wait(0.6f);
                var ok = false;
                p.Check("tap " + target, s => { ok = done(s); return true; });
                if (ok) yield break;
            }
            yield return p.WaitUntil(what, done, timeout);
        }

        const string Scene = "Assets/Game/Scenes/Market.unity";

        [UnityTest]
        public IEnumerator FirstTouchOnStartEnters()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Touch, Timeout = 15f });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title shows", s => s.state == "Title");
            yield return p.Wait(0.5f);
            yield return p.Tap("ui:Start");
            yield return p.WaitUntil("the first touch on Start entered the market", s => s.state == "Entering" || s.state == "Explore");
        }

        [UnityTest]
        public IEnumerator TouchCoreLoop()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Touch, Timeout = 25f });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title shows", s => s.state == "Title");
            yield return p.Tap("center");
            yield return p.Tap("ui:Start");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
            yield return p.Wait(0.4f);
            p.Check("touch controls show after a touch", s => s.touchMode && s.touchVisible);
            yield return p.Capture("touch-walk-hint");
            var w = Screen.width;
            var h = Screen.height;
            yield return p.Drag(new Vector2(w * 0.15f, h * 0.3f), new Vector2(w * 0.08f, h * 0.3f), 1.6f);
            p.Check("the joystick walked the player west", s => s.playerX < 21f);
            yield return p.Drag(new Vector2(w * 0.15f, h * 0.3f), new Vector2(w * 0.22f, h * 0.3f), 1.3f);
            yield return p.Tap("world:23.5,18.7");
            yield return p.WaitUntil("Rin talks", s => s.dialogueOpen, 20f);
            yield return p.Wait(1.2f);
            yield return p.Capture("touch-dialogue");
            yield return p.Tap("center");
            yield return p.Tap("center");
            yield return p.Tap("center");
            yield return p.Tap("center");
            yield return p.WaitUntil("dialogue closed", s => !s.dialogueOpen);
            yield return p.Wait(0.4f);
            yield return p.Capture("touch-hud-find");
            p.Check("Rin counted as a find", s => s.finds == 1);
            yield return p.Capture("touch-prompt-rin");
            yield return p.Tap("action");
            yield return p.WaitUntil("Rin talks again", s => s.dialogueOpen);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("dialogue closed", s => !s.dialogueOpen);
            p.Check("a repeat talk adds no find", s => s.finds == 1);
            yield return p.Wait(0.3f);
            yield return p.Tap("world:24,13");
            yield return p.WaitUntil("on the upper street", s => s.playerY < 14f && !s.hasDestination, 20f);
            yield return TapUntil(p, "it:r2-cafe", "cafe menu opens", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("touch-menu");
            yield return p.Tap("close");
            yield return p.WaitUntil("closed", s => s.overlay == "");
            yield return p.Wait(0.6f);
            yield return p.Capture("touch-street-prompt");
            yield return p.Tap("ui:Pause");
            yield return p.WaitUntil("pause", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("touch-pause");
            yield return p.Tap("ui:Resume");
            yield return p.WaitUntil("resumed", s => s.overlay == "");
        }
    }
}

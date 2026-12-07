using System.Collections;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    public sealed class MarketFlowPlaytests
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

        static IEnumerator Hold(PlaytestSession<MarketReadout> p, string key, System.Func<MarketReadout, bool> until)
        {
            yield return p.Set(key, 1f);
            yield return p.WaitUntil("walk with " + key, until, 15f);
            yield return p.Set(key, 0f);
        }

        [UnityTest]
        public IEnumerator DesktopCoreLoop()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 25f });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title shows", s => s.state == "Title");
            yield return p.Wait(0.5f);
            yield return p.Capture("title");
            yield return p.Press("<Keyboard>/space"); yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
            yield return p.Wait(0.4f);
            yield return p.Capture("walk-hint");
            yield return p.Press("<Keyboard>/e");
            p.Check("E with nothing in reach does nothing", s => s.overlay == "" && !s.dialogueOpen);

            yield return TapUntil(p, "it:kiosk", "kiosk opens", s => s.overlay == "KioskOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("kiosk");
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/enter");
            yield return p.Wait(0.3f);
            yield return p.Capture("kiosk-teal");
            p.Check("teal raincoat", s => s.outfit == "teal-hood");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("kiosk closes", s => s.overlay == "");

            yield return Hold(p, "<Keyboard>/a", s => s.playerX < 3.7f);
            yield return Hold(p, "<Keyboard>/w", s => s.playerY < 13f);
            yield return TapUntil(p, "it:r1-ramen", "ramen menu opens", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.25f);
            yield return p.Capture("menu-ramen-stamp");
            p.Check("first stamp", s => s.stamps == 1);
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/enter");
            yield return p.Wait(0.3f);
            yield return p.Capture("dish-detail");
            yield return p.Tap("ui:Save");
            yield return p.Wait(0.3f);
            p.Check("dish saved", s => s.tasting == 1);
            yield return p.Capture("dish-saved");
            yield return p.Press("<Keyboard>/escape");
            yield return p.Wait(0.2f);
            yield return p.Capture("menu-after-back");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("back on the street", s => s.overlay == "");

            yield return TapUntil(p, "it:cat-1", "cat dialogue", s => s.dialogueOpen);
            yield return p.Wait(1.5f);
            yield return p.Capture("dialogue-cat");
            yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("dialogue closed", s => !s.dialogueOpen);
            yield return p.Wait(0.3f);
            yield return p.Capture("find-toast");
            p.Check("one find", s => s.finds == 1);

            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("pause", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("pause");
            yield return p.Press("<Keyboard>/escape");
            yield return p.Wait(0.3f);
            yield return p.Press("<Keyboard>/tab");
            yield return p.WaitUntil("passport", s => s.overlay == "PassportOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("passport");
            yield return p.Press("<Keyboard>/m");
            yield return p.WaitUntil("map", s => s.overlay == "MapOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("map");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("closed", s => s.overlay == "");
            yield return p.Tap("ui:TastingList");
            yield return p.WaitUntil("tasting list", s => s.overlay == "TastingOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("tasting");
            yield return p.Press("<Keyboard>/escape");
            yield return p.Wait(0.3f);

            yield return Hold(p, "<Keyboard>/d", s => s.playerX > 25f);
            yield return TapUntil(p, "it:r2-cafe", "cafe menu", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("menu-cafe");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("closed", s => s.overlay == "");
            yield return Hold(p, "<Keyboard>/a", s => s.playerX < 22.5f);
            yield return Hold(p, "<Keyboard>/s", s => s.playerY > 24.5f);
            yield return Hold(p, "<Keyboard>/d", s => s.playerX > 28f);
            yield return TapUntil(p, "it:r3-thai", "thai menu", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("menu-thai");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("the third stamp's toast shows before the card",
                s => s.overlay == "" && s.visibleText.Exists(t => t.StartsWith("Stamp 3/7")));
            yield return p.WaitUntil("finale", s => s.overlay == "DistrictFinaleOverlay");
            yield return p.Wait(1.0f);
            yield return p.Capture("finale");
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("back to wandering", s => s.overlay == "");
            yield return p.Wait(0.5f);
            yield return p.Capture("street-after-finale");
        }
    }
}

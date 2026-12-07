using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>The full game's additions: district travel, the AR Portal, demo ordering and holograms, and the Market code round trip.</summary>
    public sealed class FullGamePlaytests
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static IEnumerator Hold(PlaytestSession<MarketReadout> p, string key, System.Func<MarketReadout, bool> until, float timeout = 15f)
        {
            yield return p.Set(key, 1f);
            yield return p.WaitUntil("walk with " + key, until, timeout);
            yield return p.Set(key, 0f);
        }

        /// <summary>Taps a target and re-taps when an umbrella walker blocked the walk (the click route drops after 0.6 s without progress).</summary>
        static IEnumerator TapUntil(PlaytestSession<MarketReadout> p, string target, string what, System.Func<MarketReadout, bool> done)
        {
            for (var i = 0; i < 4; i++)
            {
                yield return p.Tap(target);
                yield return p.Wait(0.5f);
                yield return p.WaitUntil("walking to " + target, s => done(s) || !s.hasDestination, 25f);
                yield return p.Wait(0.6f);
                var ok = false;
                p.Check("tap " + target, s => { ok = done(s); return true; });
                if (ok) yield break;
                yield return p.Wait(2.2f);
            }
            yield return p.WaitUntil(what, done, 1f);
        }

        static IEnumerator Enter(PlaytestSession<MarketReadout> p)
        {
            yield return p.Start(Scene);
            yield return p.WaitUntil("title shows", s => s.state == "Title");
            yield return p.Press("<Keyboard>/space");
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
        }

        [UnityTest]
        public IEnumerator TravelArPortalAndOrder()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 30f });
            yield return Enter(p);
            // Up the connector alley to the upper street, then west off its end.
            yield return Hold(p, "<Keyboard>/w", s => s.playerY < 11.9f);
            yield return Hold(p, "<Keyboard>/a", s => s.state == "Travel", 25f);
            yield return p.Wait(0.5f);
            yield return p.Capture("district-card");
            yield return p.WaitUntil("arrived in Lantern Steps", s => s.state == "Explore" && s.district == "d2-lantern-steps");
            yield return p.WaitUntil("the first arrival is announced", s => s.visibleText.Contains("New district: Lantern Steps"), 3f);
            yield return p.Wait(0.3f);
            yield return p.Capture("lantern-steps-arrival");
            p.Check("arrive point", s => System.Math.Abs(s.playerX - 37.5f) < 0.6f && System.Math.Abs(s.playerY - 22.5f) < 0.6f);

            yield return TapUntil(p, "it:r5-ember", "ember menu", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("menu-ember");
            p.Check("stamp counted", s => s.stamps == 1);
            yield return p.Press("<Keyboard>/enter");
            yield return p.Wait(0.4f);
            yield return p.Capture("detail-ember");
            yield return p.Press("<Keyboard>/v");
            yield return p.WaitUntil("AR portal", s => s.overlay == "ArPortalOverlay");
            yield return p.Wait(1.2f);
            yield return p.Capture("ar-portal");
            yield return p.Press("<Keyboard>/leftArrow");
            yield return p.Wait(0.4f);
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("added to the tray", s => s.trayLines == 1);
            yield return p.Wait(0.4f);
            yield return p.Capture("ar-portal-in-order");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("back to detail", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("detail-in-order");
            yield return p.Press("<Keyboard>/escape");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("street", s => s.overlay == "");
            yield return p.Wait(0.3f);
            yield return p.Press("<Keyboard>/o");
            yield return p.WaitUntil("tray", s => s.overlay == "OrderTrayOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("order-tray");
            yield return p.Press("<Keyboard>/o");
            yield return p.WaitUntil("tray closed", s => s.overlay == "");
            yield return p.Wait(0.3f);

            yield return TapUntil(p, "it:order-portal", "order portal", s => s.overlay == "OrderPortalOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("order-portal");
            yield return p.Tap("ui:Place demo order");
            yield return p.Wait(0.4f);
            yield return p.Capture("order-confirm");
            yield return p.Tap("ui:Place order");
            yield return p.WaitUntil("order placed", s => s.orders == 1 && s.trayLines == 0);
            yield return p.Wait(0.5f);
            yield return p.Capture("order-ticket");
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("ticket closed", s => s.overlay == "");
            yield return p.Wait(0.3f);
            yield return p.WaitUntil("holograms after 8 s", s => s.holograms, 12f);
            yield return p.Wait(0.8f);
            yield return p.Capture("order-holograms");
            yield return p.Wait(0.3f);

            yield return p.Press("<Keyboard>/m");
            yield return p.WaitUntil("map", s => s.overlay == "MapOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("map-d2");
            yield return p.Press("<Keyboard>/tab");
            yield return p.WaitUntil("passport", s => s.overlay == "PassportOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("passport-d2");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("street", s => s.overlay == "");
            yield return p.Wait(0.3f);
            yield return p.Capture("hud-d2");

            // Back east to Rain Alley, then down to the lower street and east to Fogline Pier.
            yield return p.Tap("world:30.5,22.5");
            yield return p.WaitUntil("crossed Lantern Row", s => s.playerX > 29.9f && !s.hasDestination, 15f);
            yield return p.Tap("world:36.0,22.5");
            yield return p.WaitUntil("walked to the east exit", s => s.playerX > 35.5f && !s.hasDestination, 15f);
            yield return Hold(p, "<Keyboard>/d", s => s.state == "Travel", 10f);
            yield return p.WaitUntil("back in Rain Alley", s => s.state == "Explore" && s.district == "d1-rain-alley", 10f);
            p.Check("arrive point in Rain Alley", s => System.Math.Abs(s.playerX - 3.5f) < 0.6f);
            yield return p.Wait(0.3f);
            yield return Hold(p, "<Keyboard>/d", s => s.playerX > 21.8f, 20f);
            yield return Hold(p, "<Keyboard>/s", s => s.playerY > 23.7f, 20f);
            yield return Hold(p, "<Keyboard>/d", s => s.state == "Travel", 25f);
            yield return p.WaitUntil("arrived on the pier", s => s.state == "Explore" && s.district == "d3-fogline-pier", 10f);
            yield return p.Wait(0.5f);
            yield return p.Capture("fogline-pier-arrival");
            yield return Hold(p, "<Keyboard>/d", s => s.playerX > 14.5f, 20f);
            var camera = Object.FindAnyObjectByType<MarketDirector>().Rig;
            yield return Hold(p, "<Keyboard>/l", _ => camera.Yaw > 172f, 6f);
            yield return p.Wait(0.3f);
            yield return p.Tap("world:18.5,18.0");
            yield return p.WaitUntil("walked out on the pier", s => s.playerY > 17.5f && !s.hasDestination, 30f);
            yield return p.Capture("fogline-pier-centre");
        }

        [UnityTest]
        public IEnumerator MarketCodeRoundTrip()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 30f });
            yield return Enter(p);
            yield return TapUntil(p, "body:npc-kenta", "Kenta talks", s => s.dialogueOpen);
            p.Check("it was Kenta who talked", s => s.visibleText.Contains("Kenta"));
            for (var i = 0; i < 4; i++) { yield return p.Press("<Keyboard>/e"); yield return p.Wait(0.2f); }
            yield return p.WaitUntil("find", s => s.finds == 1 && !s.dialogueOpen);
            yield return p.Wait(0.3f);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("pause", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.3f);
            yield return p.Capture("pause");
            yield return p.Tap("ui:Market code");
            yield return p.WaitUntil("market code", s => s.overlay == "MarketCodeOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("market-code");
            string code = null;
            p.Check("code readable", s => { code = s.marketCode; return code != null && code.Length == 20; });
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("back to pause", s => s.overlay == "PauseOverlay");
            yield return p.Tap("ui:Restart market");
            yield return p.Wait(0.3f);
            yield return p.Tap("ui:Restart");
            yield return p.WaitUntil("title", s => s.state == "Title" && s.finds == 0);
            yield return p.Wait(0.3f);
            yield return p.Tap("ui:Continue with code");
            yield return p.WaitUntil("code entry", s => s.overlay == "CodeEntryOverlay");
            yield return p.Wait(0.4f);
            yield return p.Capture("code-entry");
            var chars = code.Replace("-", "");
            var wrong = chars.Substring(0, 17) + (chars[17] == 'Z' ? 'Y' : 'Z');
            foreach (var c in wrong) yield return p.Press(Key(c));
            yield return p.Press("<Keyboard>/enter");
            yield return p.Wait(0.5f);
            yield return p.Capture("code-entry-error");
            p.Check("bad code keeps the title", s => s.state == "Title" && s.finds == 0);
            yield return p.Press("<Keyboard>/backspace");
            yield return p.Press(Key(chars[17]));
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("restored and entered", s => s.state == "Explore" && s.finds == 1, 15f);
            yield return p.Wait(0.4f);
            yield return p.Capture("welcome-back");
        }

        [UnityTest]
        public IEnumerator GrandFinaleAfterTheSeventhStamp()
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 30f });
            // A code with six stamps (all but Lemongrass Lane), 3 finds and Teal + Cat beanie... locked items stay as saved.
            var save = new Game.Market.Logic.MarketSave();
            for (var i = 0; i < 7; i++) save.Stamps[i] = i != 2;
            for (var i = 0; i < 9; i++) save.Finds[i] = true;
            save.Tasting[27] = true;
            save.Coat = 4;
            save.Hat = 2;
            save.Orders = 2;
            save.VisitedSteps = save.VisitedPier = true;
            var code = Game.Market.Logic.MarketCodes.EncodeMarket(save).Replace("-", "");
            yield return p.Start(Scene);
            yield return p.WaitUntil("title shows", s => s.state == "Title");
            yield return p.Press("<Keyboard>/space");
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("code entry", s => s.overlay == "CodeEntryOverlay");
            yield return p.Wait(0.3f);
            foreach (var c in code) yield return p.Press(Key(c));
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("restored", s => s.state == "Explore" && s.stamps == 6, 15f);
            p.Check("outfit restored", s => s.outfit == "mint-catbeanie");
            yield return p.Wait(0.5f);
            yield return p.Capture("restored-mint-catbeanie");
            yield return Hold(p, "<Keyboard>/w", s => s.playerY < 25.6f);
            yield return Hold(p, "<Keyboard>/d", s => s.playerX > 30f);
            yield return TapUntil(p, "world:32.5,22.7", "thai menu", s => s.overlay == "MenuOverlay");
            p.Check("seventh stamp", s => s.stamps == 7);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("grand finale, not the district card", s => s.overlay == "FinaleOverlay");
            yield return p.Wait(1.6f);
            yield return p.Capture("grand-finale");
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/rightArrow");
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("market code from the finale", s => s.overlay == "MarketCodeOverlay");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("back to the finale", s => s.overlay == "FinaleOverlay");
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("wandering", s => s.overlay == "" && s.finaleShown);
        }

        static string Key(char c) => "<Keyboard>/" + char.ToLowerInvariant(c);
    }
}

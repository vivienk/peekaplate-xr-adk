using System.Collections;
using Game.Market.Logic;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>Captures every full-game screen for comparison with the UI targets (desktop keyboard, or touch).</summary>
    public sealed class FullGameUiCaptures
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";
        static MarketDirector D => Object.FindAnyObjectByType<MarketDirector>();

        [UnityTest] public IEnumerator FullUiDesktop() => Run(false);
        [UnityTest] public IEnumerator FullUiTouch() => Run(true);

        static void GoTo(string district)
        {
            if (D.DistrictId == district) return;
            var layout = D.LayoutOf(district);
            typeof(MarketDirector).GetMethod("SwitchDistrict", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(D, new object[] { MarketDistricts.IndexOf(district), layout.Spawn, Vector2.left, false });
        }

        static IEnumerator Shot(PlaytestSession<MarketReadout> p, string name, float wait = 0.6f)
        {
            yield return p.Wait(wait);
            yield return p.Capture(name);
        }

        static IEnumerator Close(PlaytestSession<MarketReadout> p)
        {
            for (var i = 0; i < 4 && D.OverlayStack.Count > 0; i++) { D.CloseTop(); yield return p.Wait(0.3f); }
        }

        static IEnumerator Run(bool touch)
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = touch ? PlaytestPointer.Touch : PlaytestPointer.Mouse, Timeout = 25f });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title", s => s.state == "Title");
            if (touch) yield return p.Tap("center"); else yield return p.Press("<Keyboard>/space");
            yield return Shot(p, "title");
            if (touch) yield return p.Tap("ui:Continue with code");
            else { yield return p.Press("<Keyboard>/rightArrow"); yield return p.Press("<Keyboard>/enter"); }
            yield return p.WaitUntil("code entry", s => s.overlay == "CodeEntryOverlay");
            if (touch) { foreach (var k in new[] { "Key 8", "Key 0", "Key 0", "Key K" }) yield return p.Tap("ui:" + k); }
            else foreach (var k in new[] { "8", "0", "0", "k", "3", "a" }) yield return p.Press("<Keyboard>/" + k);
            yield return Shot(p, "code-entry");
            D.CloseTop();
            yield return p.Wait(0.4f);
            if (touch) yield return p.Tap("ui:Start"); else { yield return p.Press("<Keyboard>/leftArrow"); yield return p.Press("<Keyboard>/enter"); }
            yield return p.WaitUntil("entered", s => s.state == "Explore");

            // Some progress so the screens have content.
            var c = D.Catalog;
            D.Progress.AddStamp("r1-ramen");
            D.Progress.AddStamp("r2-cafe");
            D.Progress.AddStamp("r4-pearl");
            foreach (var f in new[] { "cat-1", "cat-2", "charm-koi", "npc-suzu", "ad-1", "cat-4", "npc-mei", "wish-board", "charm-jade" }) D.Progress.AddFind(f);
            D.Progress.ToggleSaved("r1-2");
            D.Progress.ToggleSaved("r7-1");
            yield return Shot(p, "hud-d1");

            GoTo(MarketDistricts.LanternSteps);
            yield return Shot(p, "hud-d2", 1f);
            D.Open(OverlayId.OrderTray);
            yield return Shot(p, "order-tray-empty");
            yield return Close(p);
            D.AddToOrder(c.Dish("r4-2"));
            D.AddToOrder(c.Dish("r5-1"));
            D.StepOrder(c.Dish("r5-1"), 1);
            D.AddToOrder(c.Dish("r7-1"));
            yield return p.Wait(2.8f);
            yield return Shot(p, "hud-d2-tray");
            D.Open(OverlayId.OrderTray);
            yield return Shot(p, "order-tray");
            yield return Close(p);
            D.Open(OverlayId.OrderPortal);
            yield return Shot(p, "order-portal");
            yield return p.Tap("ui:Place demo order");
            yield return Shot(p, "order-confirm");
            yield return p.Tap("ui:Place order");
            yield return Shot(p, "order-ticket");
            yield return Close(p);
            D.Open(OverlayId.OrderPortal);
            yield return p.Wait(0.4f);
            yield return p.Tap("ui:Tab Wardrobe");
            yield return Shot(p, "order-portal-wardrobe");
            yield return Close(p);
            D.Open(OverlayId.Passport);
            yield return Shot(p, "passport-d2");
            yield return Close(p);
            D.Open(OverlayId.Map);
            yield return Shot(p, "map-d2");
            yield return Close(p);

            GoTo(MarketDistricts.FoglinePier);
            yield return Shot(p, "hud-d3", 1f);
            D.OpenRestaurant(c.Restaurant("r7-kaigan"));
            yield return Shot(p, "menu-kaigan");
            D.OpenDish(c.Dish("r7-1"), false);
            yield return Shot(p, "dish-detail-chirashi");
            D.OpenArPortal(c.Dish("r7-1"));
            yield return Shot(p, "ar-portal", 1.2f);
            yield return Close(p);

            GoTo(MarketDistricts.RainAlley);
            yield return p.Wait(0.5f);
            D.Open(OverlayId.Kiosk);
            yield return Shot(p, "kiosk-wardrobe");
            yield return Close(p);
            D.Open(OverlayId.Passport);
            yield return Shot(p, "passport-d1");
            yield return Close(p);
            D.Open(OverlayId.Map);
            yield return Shot(p, "map-d1");
            yield return Close(p);
            D.Open(OverlayId.Pause);
            yield return Shot(p, "pause");
            D.Open(OverlayId.MarketCode, true);
            yield return Shot(p, "market-code");
            yield return Close(p);
            D.Progress.AddStamp("r5-ember");
            D.Get<DistrictFinaleOverlay>(OverlayId.DistrictFinale).ShowDistrict(MarketDistricts.LanternSteps);
            D.Open(OverlayId.DistrictFinale);
            yield return Shot(p, "district-finale", 1.2f);
            yield return Close(p);
            foreach (var r in c.Restaurants) D.Progress.AddStamp(r.Id);
            D.Open(OverlayId.Finale);
            yield return Shot(p, "grand-finale", 1.6f);
            yield return Close(p);
        }
    }
}

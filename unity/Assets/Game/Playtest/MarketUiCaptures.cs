using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>Visits every screen for side-by-side review with the UI targets.</summary>
    public sealed class MarketUiCaptures
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static MarketDirector D => Object.FindAnyObjectByType<MarketDirector>();

        static void Place(string id)
        {
            var it = D.World.Interactables.Find(i => i.Id == id);
            D.World.Player.transform.position = new Vector3(it.Zone.center.x, it.Zone.center.y, 0);
        }

        static IEnumerator CloseDialogue(PlaytestSession<MarketReadout> p, bool touch)
        {
            for (var i = 0; i < 8 && D.Dialogue.IsOpen; i++)
            {
                if (touch) { yield return p.Tap("center"); yield return p.Tap("ui:Start"); } else yield return p.Press("<Keyboard>/e");
                yield return p.Wait(0.15f);
            }
            yield return p.Wait(0.4f);
        }

        [UnityTest]
        public IEnumerator UiCapturesDesktop() => Run(false);

        [UnityTest]
        public IEnumerator UiCapturesTouch() => Run(true);

        static IEnumerator Run(bool touch)
        {
            using var p = new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = touch ? PlaytestPointer.Touch : PlaytestPointer.Mouse, Timeout = 25f });
            yield return p.Start(Scene);
            var tag = Screen.width + "x" + Screen.height;
            yield return p.WaitUntil("title", s => s.state == "Title");
            yield return p.Wait(0.6f);
            yield return p.Capture("title-" + tag);
            if (touch) { yield return p.Tap("center"); yield return p.Tap("ui:Start"); } else yield return p.Press("<Keyboard>/space"); yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
            yield return p.Wait(0.5f);
            yield return p.Capture("hint-walk-" + tag);

            // Crowded HUD: name label + prompt + two toasts by Yuge Ramen.
            Place("r1-ramen");
            yield return p.Wait(1.0f);
            yield return p.Capture("hint-interact-" + tag);
            D.Toast("Find 4/12: Black cat", D.Art.Icon("cat"), Palette.Ink);
            D.Toast("A fizzy yuzu soda. Refreshing!", D.Art.Icon("charm"), Palette.Ink);
            yield return p.Wait(0.6f);
            yield return p.Capture("hud-crowded-" + tag);

            if (touch) yield return p.Tap("action"); else yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("menu", s => s.overlay == "MenuOverlay");
            yield return p.Wait(0.08f);
            yield return p.Capture("menu-stamp-landing-" + tag);
            yield return p.Wait(1.6f);
            yield return p.Capture("menu-list-" + tag);
            D.OpenDish(D.Catalog.Restaurants[2].Dishes[1], false);
            yield return p.Wait(0.5f);
            yield return p.Capture("dish-detail-thai-" + tag);
            D.ToggleSave(D.Catalog.Restaurants[2].Dishes[1]);
            D.ToggleSave(D.Catalog.Restaurants[0].Dishes[0]);
            D.ToggleSave(D.Catalog.Restaurants[1].Dishes[3]);
            D.ToggleSave(D.Catalog.Restaurants[2].Dishes[3]);
            D.OpenDish(D.Catalog.Restaurants[2].Dishes[1], false);
            yield return p.Wait(0.3f);
            yield return p.Capture("dish-detail-saved-" + tag);
            D.Open(OverlayId.Tasting);
            yield return p.Wait(0.5f);
            yield return p.Capture("tasting-list-" + tag);
            D.Open(OverlayId.Passport);
            yield return p.Wait(0.5f);
            yield return p.Capture("passport-" + tag);
            D.Open(OverlayId.Map);
            yield return p.Wait(0.5f);
            yield return p.Capture("map-" + tag);
            D.Open(OverlayId.Kiosk);
            yield return p.Wait(0.5f);
            yield return p.Capture("kiosk-wardrobe-" + tag);
            D.Get<KioskOverlay>(OverlayId.Kiosk).ShowTab(1);
            yield return p.Wait(0.4f);
            yield return p.Capture("kiosk-guide-" + tag);
            D.CloseTop();
            yield return p.Wait(0.4f);
            D.Open(OverlayId.Pause);
            yield return p.Wait(0.5f);
            yield return p.Capture("pause-" + tag);
            if (touch) yield return p.Tap("ui:Restart market"); else { yield return p.Press("<Keyboard>/rightArrow"); yield return p.Press("<Keyboard>/downArrow"); yield return p.Press("<Keyboard>/downArrow"); yield return p.Press("<Keyboard>/downArrow"); yield return p.Press("<Keyboard>/enter"); }
            yield return p.Wait(0.5f);
            yield return p.Capture("pause-restart-confirm-" + tag);
            if (touch) yield return p.Tap("ui:Keep playing"); else yield return p.Press("<Keyboard>/escape");
            yield return p.Wait(0.3f);
            if (touch) yield return p.Tap("ui:Controls"); else { yield return p.Press("<Keyboard>/leftArrow"); yield return p.Press("<Keyboard>/enter"); }
            yield return p.Wait(0.5f);
            yield return p.Capture("pause-controls-" + tag);
            D.CloseTop();
            yield return p.Wait(0.4f);

            // Dialogue skins.
            Place("npc-suzu");
            yield return p.Wait(0.6f);
            if (touch) yield return p.Tap("action"); else yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("suzu talks", s => s.dialogueOpen);
            if (touch) { yield return p.Tap("center"); yield return p.Tap("ui:Start"); } else yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.3f);
            yield return p.Capture("dialogue-person-" + tag);
            yield return CloseDialogue(p, touch);
            Place("ad-3");
            yield return p.Wait(0.6f);
            if (touch) yield return p.Tap("action"); else yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("holo talks", s => s.dialogueOpen);
            if (touch) { yield return p.Tap("center"); yield return p.Tap("ui:Start"); } else yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.3f);
            yield return p.Capture("dialogue-holo-" + tag);
            yield return CloseDialogue(p, touch);
            Place("cat-2");
            yield return p.Wait(0.6f);
            if (touch) yield return p.Tap("action"); else yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("cat", s => s.dialogueOpen);
            if (touch) { yield return p.Tap("center"); yield return p.Tap("ui:Start"); } else yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.3f);
            yield return p.Capture("dialogue-cat-" + tag);
            yield return CloseDialogue(p, touch);
            yield return p.Wait(0.1f);
            yield return p.Capture("find-toast-" + tag);

            // Empty Tasting List, then the finale.
            foreach (var id in new System.Collections.Generic.List<string>(D.Progress.Tasting)) D.Progress.ToggleSaved(id);
            D.Open(OverlayId.Tasting);
            yield return p.Wait(0.5f);
            yield return p.Capture("tasting-empty-" + tag);
            D.CloseTop();
            yield return p.Wait(0.4f);
            D.Progress.AddStamp("r2-cafe");
            D.Progress.AddStamp("r3-thai");
            D.Progress.ToggleSaved("r1-2");
            Place("vending");
            yield return p.Wait(0.4f);
            if (touch) yield return p.Tap("action"); else yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.2f);
            D.Open(OverlayId.Passport);
            yield return p.Wait(0.3f);
            D.CloseTop();
            yield return p.WaitUntil("finale", s => s.overlay == "DistrictFinaleOverlay");
            yield return p.Wait(1.2f);
            yield return p.Capture("finale-" + tag);
        }
    }
}

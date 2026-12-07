using System.Collections;
using System.Collections.Generic;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>Checks the GDD's rules: finds, puddles, benches, vending, rejected input, finale, restart and pause.</summary>
    public sealed class MarketRulesPlaytests
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static MarketDirector D => Object.FindAnyObjectByType<MarketDirector>();

        static Interactable It(string id) => D.World.Interactables.Find(i => i.Id == id);

        static void Place(string id)
        {
            var it = It(id);
            D.World.Player.transform.position = new Vector3(it.Zone.center.x, it.Zone.center.y, 0);
        }

        static void PlaceTile(float tx, float ty) => D.World.Player.transform.position = D.Layout.TileToWorld(tx, ty);

        static PlaytestSession<MarketReadout> Session() =>
            new PlaytestSession<MarketReadout>(TestContext.CurrentContext.Test.Name, new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 20f });

        static IEnumerator Enter(PlaytestSession<MarketReadout> p)
        {
            yield return p.Start(Scene);
            yield return p.WaitUntil("title", s => s.state == "Title");
            yield return p.Press("<Keyboard>/space"); yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
            yield return p.Wait(0.3f);
        }

        static IEnumerator CloseDialogue(PlaytestSession<MarketReadout> p)
        {
            for (var i = 0; i < 10 && D.Dialogue.IsOpen; i++)
            {
                yield return p.Press("<Keyboard>/e");
                yield return p.Wait(0.1f);
            }
            yield return p.WaitUntil("dialogue closed", s => !s.dialogueOpen && s.state == "Explore");
            yield return p.Wait(0.25f);
        }

        static string FindLabel(Interactable it) => Game.Market.Logic.MarketFinds.Label(it.Id);

        static readonly string[] FindIds = Game.Market.Logic.MarketProgress.FindOrder;

        /// <summary>Moves the session to a district the way travel does (scenario shortcut; travel itself is played in FullGamePlaytests).</summary>
        static void GoTo(string district)
        {
            if (D.DistrictId == district) return;
            var i = Game.Market.Logic.MarketDistricts.IndexOf(district);
            var layout = D.LayoutOf(district);
            typeof(MarketDirector).GetMethod("SwitchDistrict", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(D, new object[] { i, layout.Spawn, Vector2.down, false });
        }

        [UnityTest]
        public IEnumerator AllFindsReachableAndCountedOnce()
        {
            using var p = Session();
            yield return Enter(p);
            foreach (var id in FindIds)
            {
                GoTo(Game.Market.Logic.MarketDistricts.OfFind(id));
                yield return null;
                var it = It(id);
                p.Check(id + " exists", _ => it != null);
                var path = D.World.Paths.Find(D.Layout.EntryWalkTo, it.Zone.center, true);
                p.Check(id + " is reachable from the district's arrival point", _ => path != null);
            }
            GoTo(Game.Market.Logic.MarketDistricts.RainAlley);
            yield return null;
            var n = 0;
            foreach (var id in FindIds)
            {
                GoTo(Game.Market.Logic.MarketDistricts.OfFind(id));
                yield return null;
                var it = It(id);
                Place(id);
                yield return p.Wait(0.5f);
                yield return p.WaitUntil(id + " in focus", s => s.focus == id);
                yield return p.Press("<Keyboard>/e");
                if (it.Kind != Game.Market.Logic.InteractKind.Puddle)
                {
                    yield return p.WaitUntil(id + " dialogue", s => s.dialogueOpen);
                    yield return CloseDialogue(p);
                }
                else yield return p.Wait(0.3f);
                n++;
                var expected = "Find " + n + "/28: " + FindLabel(it);
                var count = n;
                p.Check(id + " counts once", s => s.finds == count);
                p.Check(id + " toast reads \"" + expected + "\"", s => s.visibleText.Contains(expected));
                // Repeat: content again, no new find.
                if (it.Kind != Game.Market.Logic.InteractKind.Puddle)
                {
                    yield return p.Press("<Keyboard>/e");
                    yield return p.WaitUntil(id + " repeats", s => s.dialogueOpen);
                    yield return CloseDialogue(p);
                }
                else
                {
                    yield return p.Wait(0.2f);
                    p.Check("found puddle no longer offers Look closer", s => s.focus != id);
                    yield return p.Press("<Keyboard>/e");
                    yield return p.Wait(0.2f);
                }
                p.Check(id + " repeat adds nothing", s => s.finds == count);
                yield return p.Wait(2.6f); // let toasts clear so the next copy is readable
            }
            p.Check("all 28 finds", s => s.finds == 28);
            yield return p.Capture("all-finds");
        }

        [UnityTest]
        public IEnumerator PuddleBenchVending()
        {
            using var p = Session();
            yield return Enter(p);

            // Walk across the moon puddle without looking.
            var puddle = (SecretPuddle)It("charm-moon").Data;
            D.World.Player.transform.position = new Vector3(puddle.Ellipse.xMin - 1.2f, puddle.Ellipse.center.y, 0);
            yield return p.Wait(0.3f);
            yield return p.Set("<Keyboard>/d", 1f);
            yield return p.WaitUntil("across the puddle", s => s.playerX > 15.5f, 10f);
            yield return p.Set("<Keyboard>/d", 0f);
            yield return p.Wait(0.4f);
            p.Check("walking past records nothing", s => s.finds == 0);
            Place("charm-moon");
            yield return p.Wait(0.5f);
            yield return p.WaitUntil("puddle in focus", s => s.focus == "charm-moon");
            p.Check("prompt says Look closer", s => s.visibleText.Contains("Look closer"));
            yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.3f);
            p.Check("stepping back in and looking records it", s => s.finds == 1 && s.visibleText.Contains("Find 1/28: Crescent moon charm"));

            // Bench.
            Place("bench-1");
            yield return p.Wait(0.4f);
            yield return p.WaitUntil("bench in focus", s => s.focus == "bench-1");
            yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("sitting", s => s.state == "Sitting");
            yield return p.Wait(0.4f);
            p.Check("the bench line shows", s => s.visibleText.Contains("Listening to the rain…"));
            yield return p.Press("<Keyboard>/s", 0.2f);
            yield return p.WaitUntil("stood up", s => s.state == "Explore");
            p.Check("bench-3 is not sittable", _ => It("bench-3") == null);
            var b3 = D.Layout.Find("bench-3").Pivot;
            D.World.Player.transform.position = new Vector3(b3.x, b3.y - 0.4f, 0);
            yield return p.Wait(0.4f);
            p.Check("in front of bench-3 the focus is not a bench", s => !s.focus.StartsWith("bench"));

            // Vending.
            yield return p.Wait(2.6f);
            Place("vending");
            yield return p.Wait(0.4f);
            yield return p.WaitUntil("vending in focus", s => s.focus == "vending");
            yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.2f);
            p.Check("cooldown hides the prompt", s => s.focus != "vending");
            yield return p.Press("<Keyboard>/e");
            yield return p.Wait(1.0f);
            p.Check("soda toast shows once", s => s.visibleText.FindAll(t => t == "A fizzy yuzu soda. Refreshing!").Count == 1);
        }

        [UnityTest]
        public IEnumerator RejectedInput()
        {
            using var p = Session();
            yield return Enter(p);
            PlaceTile(34f, 26.5f);
            yield return p.Wait(0.6f);
            p.Check("nothing in reach", s => s.focus == "");
            yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.3f);
            p.Check("E with nothing in reach does nothing", s => s.overlay == "" && !s.dialogueOpen && s.state == "Explore");
            yield return p.Tap("world:34,29.5");
            yield return p.Wait(0.3f);
            p.Check("a roof tap gives no destination", s => !s.hasDestination && !s.moving);
        }

        static IEnumerator StampAll(PlaytestSession<MarketReadout> p)
        {
            foreach (var r in D.Catalog.Restaurants)
            {
                D.OpenRestaurant(r);
                yield return p.WaitUntil("menu open", s => s.overlay == "MenuOverlay");
                yield return p.Wait(0.35f);
                yield return p.Press("<Keyboard>/escape");
                yield return p.Wait(0.35f);
            }
        }

        [UnityTest]
        public IEnumerator FinaleOnceAndRestart()
        {
            using var p = Session();
            yield return Enter(p);
            D.SetOutfit("teal", "buckethat");
            D.ToggleSave(D.Catalog.Restaurants[0].Dishes[0]);
            yield return StampAll(p);
            yield return p.WaitUntil("grand finale after the seventh menu closes", s => s.overlay == "FinaleOverlay");
            p.Check("finale flag set", s => s.finaleShown && s.stamps == 7);
            yield return p.Wait(0.4f);
            yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("keep wandering", s => s.overlay == "");
            yield return p.Wait(0.4f);
            D.OpenRestaurant(D.Catalog.Restaurants[0]);
            yield return p.Wait(0.4f);
            yield return p.Press("<Keyboard>/escape");
            yield return p.Wait(0.6f);
            p.Check("no second finale", s => s.overlay == "");

            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("pause", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.4f);
            yield return p.Tap("ui:Restart market");
            yield return p.Wait(0.4f);
            yield return p.Tap("ui:Restart");
            yield return p.WaitUntil("back to the title", s => s.state == "Title" && s.overlay == "");
            p.Check("everything reset", s => s.stamps == 0 && s.finds == 0 && s.tasting == 0 && s.outfit == "yellow-hood" && !s.finaleShown);
            yield return p.Press("<Keyboard>/space"); yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered again", s => s.state == "Explore");
            yield return p.Wait(0.3f);
            yield return StampAll(p);
            yield return p.WaitUntil("finale plays again after restart", s => s.overlay == "FinaleOverlay");
        }

        [UnityTest]
        public IEnumerator PauseFreezesTheMarket()
        {
            using var p = Session();
            yield return Enter(p);
            yield return p.Wait(1.5f);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("paused", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.3f);
            var before = new List<Vector3>();
            foreach (var w in D.World.Walkers) before.Add(w.transform.position);
            yield return p.Wait(1.0f);
            p.Check("walkers stand still while paused", _ =>
            {
                for (var i = 0; i < before.Count; i++) if (D.World.Walkers[i].transform.position != before[i]) return false;
                return true;
            });
            yield return p.Press("<Keyboard>/p");
            yield return p.WaitUntil("P resumes", s => s.overlay == "");
            yield return p.Wait(0.4f);
            Place("bench-1");
            yield return p.Wait(0.4f);
            yield return p.Press("<Keyboard>/e");
            yield return p.WaitUntil("sitting", s => s.state == "Sitting");
            yield return p.Wait(0.3f);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("paused from the bench", s => s.overlay == "PauseOverlay");
            yield return p.Wait(0.4f);
            yield return p.Press("<Keyboard>/p");
            yield return p.WaitUntil("resumed on the bench", s => s.overlay == "" && s.state == "Sitting");
        }
    }
}

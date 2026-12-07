using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Playtest
{
    /// <summary>Visits representative street spots for a side-by-side look review.</summary>
    public sealed class MarketWorldCaptures
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static MarketDirector D => Object.FindAnyObjectByType<MarketDirector>();

        static void At(float mapX, float mapY) => D.World.Player.transform.position = D.Layout.TileToWorld(mapX, mapY);

        [UnityTest]
        public IEnumerator MarketWorldCaptures_()
        {
            yield return Run();
        }

        static IEnumerator Run()
        {
            using var p = new PlaytestSession<MarketReadout>("MarketWorldCaptures", new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Mouse, Timeout = 25f });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title", s => s.state == "Title");
            yield return p.Press("<Keyboard>/space"); yield return p.Press("<Keyboard>/enter");
            yield return p.WaitUntil("entered", s => s.state == "Explore");
            (string name, float x, float y)[] spots =
            {
                ("ramen", 11.5f, 12.6f), ("cafe", 31f, 12.6f), ("thai", 31.5f, 25f), ("north-lane-charm", 20.5f, 7.0f),
                ("west-alley", 3.9f, 18f), ("kiosk-vending", 14f, 25.5f), ("gate", 22f, 27.6f), ("suzu", 35.5f, 13f),
                ("corner-top-left", 3.5f, 10.5f), ("corner-bottom-right", 40.5f, 27.5f),
            };
            foreach (var s in spots)
            {
                At(s.x, s.y);
                yield return p.Wait(1.2f);
                yield return p.Capture(s.name);
            }
            var bench = D.World.Interactables.Find(i => i.Id == "bench-1");
            D.World.Player.transform.position = bench.Zone.center;
            yield return p.Wait(0.8f);
            yield return p.Press("<Keyboard>/e");
            yield return p.Wait(0.8f);
            yield return p.Capture("bench-sit");
        }
    }
}

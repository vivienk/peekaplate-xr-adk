using System.Collections.Generic;
using Game.Market.Logic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Market.Tests
{
    public sealed class MarketLogicTests
    {
        const string Map = "{\"width_tiles\":6,\"height_tiles\":4,\"rows\":[\"######\",\"#....#\",\"#.##.#\",\"######\"]," +
                           "\"player_spawn\":[1.5,2.0],\"player_entry_walk_to\":[1.5,2.0],\"objects\":[],\"walker_paths\":{}}";

        [Test]
        public void StampsAndFindsCountOnce()
        {
            var p = new MarketProgress(3);
            Assert.AreEqual(1, p.AddStamp("r1"));
            Assert.AreEqual(0, p.AddStamp("r1"));
            Assert.AreEqual(2, p.AddStamp("r2"));
            Assert.AreEqual(1, p.AddFind("cat-1"));
            Assert.AreEqual(0, p.AddFind("cat-1"));
            Assert.IsFalse(p.FinaleDue);
            p.AddStamp("r3");
            Assert.IsTrue(p.FinaleDue);
            p.MarkFinaleShown();
            Assert.IsFalse(p.FinaleDue);
        }

        [Test]
        public void TastingListTogglesInSaveOrderAndResets()
        {
            var p = new MarketProgress(3);
            Assert.IsTrue(p.ToggleSaved("a"));
            Assert.IsTrue(p.ToggleSaved("b"));
            Assert.IsFalse(p.ToggleSaved("a"));
            Assert.IsTrue(p.ToggleSaved("a"));
            CollectionAssert.AreEqual(new[] { "b", "a" }, p.Tasting);
            p.SetOutfit("teal", "buckethat");
            p.Reset();
            Assert.AreEqual(0, p.Tasting.Count);
            Assert.AreEqual("yellow", p.Coat);
            Assert.AreEqual("hood", p.Hat);
        }

        [Test]
        public void LayoutConvertsToWorldUnits()
        {
            var layout = MarketLayout.Parse(Map);
            Assert.IsTrue(layout.IsSolidCell(0, 0));
            Assert.IsFalse(layout.IsSolidCell(1, 2)); // map row 1, col 1
            Assert.AreEqual(new Vector2(1.5f, 2f), layout.Spawn);
        }

        [Test]
        public void PathGoesAroundBlocksWithoutCuttingCorners()
        {
            var layout = MarketLayout.Parse(Map);
            var finder = new PathFinder(layout, new List<Rect>());
            var path = finder.Find(new Vector2(1.5f, 1.5f), new Vector2(4.5f, 1.5f));
            Assert.IsNotNull(path);
            Assert.IsNull(finder.Find(new Vector2(1.5f, 1.5f), new Vector2(2.5f, 1.5f)));
        }

        [Test]
        public void CollisionSlidesAlongWalls()
        {
            var layout = MarketLayout.Parse(Map);
            var world = new CollisionWorld(layout);
            var size = new Vector2(0.625f, 0.375f);
            var end = world.MoveAndSlide(new Vector2(2.5f, 2.2f), size, new Vector2(1f, 1f));
            Assert.Greater(end.x, 3.4f);
            Assert.LessOrEqual(end.y + size.y, 3.001f);
        }

        [Test]
        public void FocusPrefersNearestThenKindOrder()
        {
            var list = new List<FocusCandidate>
            {
                new FocusCandidate { Index = 0, Kind = InteractKind.Cat, Zone = new Rect(0, 0, 2, 2), Enabled = true },
                new FocusCandidate { Index = 1, Kind = InteractKind.Restaurant, Zone = new Rect(0, 0, 2, 2), Enabled = true },
                new FocusCandidate { Index = 2, Kind = InteractKind.Bench, Zone = new Rect(1f, 1f, 1, 1), Enabled = true },
            };
            Assert.AreEqual(2, FocusRules.Pick(new Vector2(1.4f, 1.4f), list));
            Assert.AreEqual(1, FocusRules.Pick(new Vector2(1f, 0.9f), list));
            Assert.AreEqual(1, FocusRules.Pick(new Vector2(0.1f, 0.1f), list));
            Assert.AreEqual(-1, FocusRules.Pick(new Vector2(5, 5), list));
        }

        [Test]
        public void CatalogParsesFixture()
        {
            var json = "[{\"id\":\"r1\",\"name\":\"A\",\"cuisine\":\"c\",\"palette\":[\"#fff\"],\"xr\":null,\"dishes\":[{\"id\":\"r1-1\",\"name\":\"D\",\"sample\":true,\"price\":\"Price TBA\",\"description\":\"x\",\"ingredients\":[\"a\"],\"allergens\":[\"egg\"],\"dietary\":{\"vegetarian\":true,\"vegan\":false,\"glutenFree\":true,\"spicy\":2},\"image\":\"i.png\",\"xr\":null}]}]";
            var c = MarketCatalog.Parse(json);
            var d = c.Dish("r1-1");
            Assert.AreEqual("D", d.Name);
            Assert.AreEqual(2, d.Spicy);
            Assert.IsTrue(d.GlutenFree);
            Assert.IsNull(d.Xr);
            Assert.AreSame(c.Restaurants[0], d.Restaurant);
        }
    }
}

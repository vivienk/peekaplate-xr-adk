using UnityEngine;

namespace Game.Market.Unity
{
    internal static partial class StorefrontModels
    {
        static StorefrontModel Ramen()
        {
            var mesh = new LowPoly();
            var ink = RainColor(0x211727);
            var timber = RainColor(0x70423b);
            var beam = RainColor(0x9e5a44);
            var lacquer = RainColor(0xa93338);
            var brass = RainColor(0xf9aa5d);
            var roof = RainColor(0x403b62);

            RainBox(mesh, -3.48f, 0.07f, 0, 6.96f, 3.87f, 0.17f, RainColor(0x63506c));
            RainBox(mesh, -3.38f, 3.62f, 0.17f, 6.76f, 0.34f, 3.94f, ink);
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side < 0 ? -3.34f : 2.92f;
                RainBox(mesh, x, 1.55f, 0.17f, 0.42f, 2.18f, 3.91f, timber);
                for (var bay = 0; bay < 3; bay++)
                {
                    var outer = side < 0 ? x - 0.03f : x + 0.40f;
                    RainBox(mesh, outer, 1.66f + bay * 0.67f, 0.18f, 0.05f, 0.55f, 3.78f, bay == 1 ? beam : timber);
                }
                RainBox(mesh, side * 2.92f - 0.14f, 1.06f, 0.17f, 0.28f, 0.53f, 3.83f, beam);
                RainBox(mesh, side * 2.92f - 0.21f, 1.01f, 0.17f, 0.42f, 0.62f, 0.23f, ink);
            }
            RainBox(mesh, -3.11f, 1.08f, 3.69f, 6.22f, 0.5f, 0.33f, beam);
            RainBox(mesh, -2.91f, 3.59f, 0.49f, 5.82f, 0.08f, 2.85f, RainColor(0x985446));

            // Amber paper panels, plate ledges and hanging menu tags frame the open cooking bay.
            for (var i = 0; i < 7; i++)
            {
                var x = -2.74f + i * 0.80f;
                RainBox(mesh, x, 3.53f, 1.46f, 0.72f, 0.07f, 1.91f, i % 2 == 0 ? brass : RainColor(0xef8d53));
                RainBox(mesh, x + 0.04f, 3.49f, 1.56f, 0.08f, 0.06f, 1.73f, beam);
            }
            RainBox(mesh, -2.77f, 3.13f, 2.28f, 2.39f, 0.43f, 0.12f, timber);
            RainBox(mesh, 0.79f, 3.24f, 2.89f, 1.97f, 0.32f, 0.13f, timber);
            for (var i = 0; i < 5; i++)
            {
                RainBowl(mesh, -2.48f + i * 0.43f, 3.33f, 2.40f, 0.17f, 0.14f, i % 2 == 0 ? lacquer : RainColor(0xe4cdb0), ink);
                RainBox(mesh, 2.80f, 1.05f, 2.25f + i * 0.25f, 0.16f, 0.08f, 0.17f, brass);
            }
            RainLantern(mesh, -2.71f, 0.90f, 3.72f, 0.43f, 1.14f, RainColor(0xff7141), RainColor(0xd23c32), brass);
            RainBoard(mesh, -2.66f, 0.50f, 0.17f, 0.49f, 0.78f, beam, brass);

            // A serving ledge and freestanding turned stools have room between them.
            RainBox(mesh, -2.32f, 1.18f, 0.17f, 5.10f, 0.70f, 1.18f, timber);
            for (var i = 0; i < 10; i++)
            {
                var x = -2.27f + 0.49f * i;
                RainBox(mesh, x, 1.14f, 0.24f, 0.43f, 0.06f, 0.99f, i % 3 == 0 ? beam : timber);
                RainBox(mesh, x + 0.06f, 1.125f, 0.36f, 0.035f, 0.025f, 0.76f, RainColor(0xa36a52));
            }
            RainBox(mesh, -2.46f, 1.02f, 1.31f, 5.40f, 1.00f, 0.18f, RainColor(0xc87a4b), brass);
            RainBox(mesh, -2.40f, 0.96f, 0.24f, 5.24f, 0.11f, 0.11f, ink);
            for (var i = 0; i < 4; i++)
                RainStool(mesh, -1.84f + i * 1.17f, 0.48f, 0.17f, 0.74f, RainColor(0xe7524a), ink);

            RainBowl(mesh, -0.78f, 1.31f, 1.49f, 0.29f, 0.24f, RainColor(0x565e96), RainColor(0xe6a45e));
            RainBar(mesh, -0.98f, 1.27f, 1.72f, -0.60f, 1.54f, 1.79f, 0.037f, brass);
            RainBar(mesh, -0.91f, 1.25f, 1.72f, -0.53f, 1.50f, 1.79f, 0.037f, brass);
            RainStockpot(mesh, 1.81f, 1.54f, 1.49f, 0.43f, 0.57f, RainColor(0x9aacc2));
            RainJar(mesh, -1.80f, 1.46f, 1.49f, RainColor(0xb4453e), brass);
            RainJar(mesh, -2.05f, 1.51f, 1.49f, RainColor(0x9c6a45), RainColor(0xe4cdb0));
            RainPot(mesh, -3.09f, 0.84f, 0.17f, 0.32f, lacquer, false);
            RainPot(mesh, 3.10f, 0.53f, 0.17f, 0.31f, timber, false);

            RainRoof(mesh, 3.47f, 0.88f, 2.49f, 3.94f, 4.12f, 5.18f, 4.15f, roof, RainColor(0x736182), false);
            // Canvas under the eave and three separate hemmed noren, with the original bowl and wave motifs.
            RainAwning(mesh, 3.42f, 0.60f, 1.51f, 3.73f, 4.40f, 22, lacquer, RainColor(0x8c2935), 0.20f);
            for (var i = 0; i < 3; i++)
            {
                var x = -2.24f + 1.42f * i;
                RainBox(mesh, x, 1.22f, 3.29f, 1.31f, 0.10f, 0.56f, lacquer, RainColor(0xb6383a));
                RainBox(mesh, x + 0.045f, 1.207f, 3.32f, 1.22f, 0.018f, 0.068f, RainColor(0xf28d54));
                for (var fold = 1; fold < 5; fold++)
                    RainBox(mesh, x + 0.25f * fold, 1.205f, 3.395f, 0.045f, 0.02f, 0.43f, RainColor(0x842834));
                if (i == 1)
                {
                    RainBox(mesh, x + 0.36f, 1.188f, 3.59f, 0.60f, 0.025f, 0.065f, brass);
                    RainBox(mesh, x + 0.42f, 1.188f, 3.52f, 0.48f, 0.025f, 0.065f, brass);
                    RainBox(mesh, x + 0.52f, 1.188f, 3.45f, 0.28f, 0.025f, 0.065f, brass);
                }
                else
                {
                    RainBar(mesh, x + 0.36f, 1.19f, 3.48f, x + 0.62f, 1.19f, 3.61f, 0.052f, brass);
                    RainBar(mesh, x + 0.62f, 1.19f, 3.61f, x + 0.89f, 1.19f, 3.48f, 0.052f, brass);
                }
            }
            var sign = RainSign(mesh, 0, 1.17f, 4.52f, 4.08f, RainColor(0x572837), RainColor(0xb94563));
            return new StorefrontModel(mesh, 4, RainPoint(0.35f, 1.68f, 1.34f), sign,
                RainPoint(1.81f, 1.53f, 2.17f), RainPoint(-0.78f, 1.31f, 1.78f))
            {
                Lamps = new[] { RainPoint(-2.71f, 0.82f, 3.13f), RainPoint(0.20f, 1.63f, 2.75f) },
            };
        }

        static StorefrontModel Cafe()
        {
            var mesh = new LowPoly();
            var slate = RainColor(0x766090);
            var stone = RainColor(0x8f6591);
            var mortar = RainColor(0x513853);
            var trim = RainColor(0xc38ba3);
            var cream = RainColor(0xffc6b0);
            var plum = RainColor(0x55314d);
            var pink = RainColor(0xff75b1);
            var creamPink = RainColor(0xffaac5);

            RainBox(mesh, -3.98f, 0.06f, 0f, 7.96f, 3.86f, 0.16f, slate);
            for (var i = 0; i < 14; i++)
            {
                var x = -3.86f + 0.55f * i;
                RainBox(mesh, x, 0.20f, 0.16f, 0.50f, 0.65f, 0.028f, i % 3 == 0 ? trim : stone);
                RainBox(mesh, x + 0.12f, 0.90f, 0.16f, 0.50f, 0.53f, 0.03f, i % 3 == 1 ? trim : slate);
            }
            RainBox(mesh, -3.88f, 3.69f, 0.16f, 7.76f, 0.27f, 4.17f, plum);
            RainBox(mesh, -3.87f, 1.56f, 0.16f, 0.32f, 2.23f, 4.17f, stone);
            RainBox(mesh, 3.55f, 1.56f, 0.16f, 0.32f, 2.23f, 4.17f, stone);
            RainBox(mesh, -3.84f, 1.56f, 0.16f, 3.05f, 0.36f, 4.16f, mortar);
            RainBox(mesh, -0.90f, 1.56f, 0.16f, 0.45f, 0.52f, 4.17f, mortar);
            RainBox(mesh, 3.10f, 1.56f, 0.16f, 0.73f, 0.49f, 4.17f, mortar);
            RainBox(mesh, -0.53f, 1.56f, 0.16f, 3.79f, 0.90f, 1.45f, stone);
            RainBox(mesh, -0.57f, 1.53f, 3.75f, 3.75f, 0.66f, 0.59f, stone);
            RainBox(mesh, -3.90f, 1.49f, 0.16f, 7.80f, 0.17f, 0.18f, trim);
            RainBox(mesh, -3.93f, 1.40f, 4.17f, 7.86f, 0.37f, 0.25f, trim, cream);
            // Uneven ashlar breaks up the pier and is also visible from the side.
            for (var row = 0; row < 9; row++)
            {
                var h = 0.37f + row * 0.41f;
                RainBox(mesh, -3.78f + (row % 2) * 0.09f, 1.51f, h, 0.47f, 0.08f, 0.33f, row % 3 == 0 ? trim : stone);
                RainBox(mesh, -1.22f + (row % 2) * 0.07f, 1.51f, h, 0.56f, 0.08f, 0.33f, stone);
                RainBox(mesh, 3.33f - (row % 2) * 0.08f, 1.51f, h, 0.45f, 0.08f, 0.33f, row % 3 == 1 ? trim : stone);
            }
            RainCafeDoor(mesh, -2.47f, 1.50f, plum, stone, trim, creamPink);
            RainBox(mesh, -3.19f, 1.27f, 0.18f, 1.44f, 0.28f, 0.13f, slate);

            // Open service window with a deep mullioned surround and a rose-lit counter inside.
            RainBox(mesh, -0.43f, 1.46f, 1.50f, 3.59f, 0.19f, 0.18f, trim);
            RainBox(mesh, -0.44f, 1.51f, 1.62f, 0.13f, 0.15f, 2.20f, cream);
            RainBox(mesh, 3.00f, 1.51f, 1.62f, 0.13f, 0.15f, 2.20f, cream);
            RainBox(mesh, -0.43f, 1.50f, 3.66f, 3.56f, 0.17f, 0.13f, trim, cream);
            RainBox(mesh, -0.66f, 1.32f, 1.63f, 4.00f, 0.97f, 0.16f, cream);
            RainBox(mesh, -0.30f, 3.60f, 1.70f, 3.39f, 0.10f, 1.90f, RainColor(0xde5b93));
            for (var panel = 0; panel < 4; panel++)
                RainBox(mesh, -0.21f + panel * 0.84f, 3.54f, 2.00f, 0.77f, 0.09f, 1.48f, panel % 2 == 0 ? pink : creamPink);
            RainBox(mesh, -0.13f, 3.10f, 2.48f, 3.09f, 0.43f, 0.13f, plum);
            for (var i = 0; i < 6; i++)
                RainCup(mesh, 0.12f + i * 0.45f, 3.29f, 2.61f, 0.12f, i % 2 == 0 ? cream : pink, plum);
            RainLantern(mesh, 1.15f, 2.38f, 3.78f, 0.25f, 0.55f, cream, trim, pink);
            RainLantern(mesh, -3.47f, 1.40f, 2.86f, 0.14f, 0.43f, cream, trim, pink);
            RainLantern(mesh, 3.37f, 1.39f, 2.91f, 0.15f, 0.45f, cream, trim, pink);
            RainEspresso(mesh, 2.45f, 1.79f, 1.79f, RainColor(0xc5adc8), plum, cream);
            RainCup(mesh, 0.23f, 1.53f, 1.80f, 0.16f, cream, plum);
            RainBox(mesh, -0.53f, 1.25f, 1.42f, 3.66f, 0.18f, 0.21f, plum);
            for (var i = 0; i < 10; i++)
                RainBlossom(mesh, -0.39f + 0.36f * i, 1.22f, 1.67f + i % 3 * 0.034f, 0.10f, i % 2 == 0 ? pink : creamPink, cream);

            RainCafeTable(mesh, -2.29f, 0.53f, slate, trim, cream);
            RainCafeTable(mesh, 1.82f, 0.69f, slate, trim, cream);
            RainBoard(mesh, -0.91f, 0.43f, 0.18f, 0.49f, 0.77f, slate, pink);
            RainPot(mesh, -3.57f, 0.91f, 0.18f, 0.34f, slate, true);
            RainPot(mesh, 3.53f, 0.78f, 0.18f, 0.33f, slate, true);
            RainRoof(mesh, 3.98f, 1.29f, 2.63f, 3.96f, 4.42f, 5.38f, 4.55f, slate, RainColor(0x9775a8), true);
            RainCafeVines(mesh, cream);
            var bulbColors = new[] { cream, pink, RainColor(0xffd05a), RainColor(0x7ceadf), RainColor(0xff4b99) };
            for (var swag = 0; swag < 3; swag++)
            {
                const int segments = 8;
                var start = -3.73f + swag * 2.49f;
                var prevX = start;
                var prevH = 4.20f;
                for (var i = 1; i <= segments; i++)
                {
                    var t = i / (float)segments;
                    var x = start + t * 2.49f;
                    var h = 4.20f - 1.0f * t * (1f - t);
                    RainBar(mesh, prevX, 1.35f, prevH, x, 1.35f, h, 0.04f, plum);
                    mesh.Prism(new Vector2(x, 1.34f), 0.075f, h - 0.115f, h - 0.02f, 4, bulbColors[(i + 2 * swag) % bulbColors.Length]);
                    prevX = x;
                    prevH = h;
                }
            }
            var sign = RainSign(mesh, 0.06f, 1.64f, 4.76f, 4.46f, RainColor(0x58264f), RainColor(0xa85291));
            return new StorefrontModel(mesh, 4, RainPoint(1.20f, 1.95f, 1.64f), sign,
                RainPoint(2.48f, 1.75f, 2.28f), RainPoint(0.23f, 1.53f, 2.06f))
            {
                Lamps = new[] { RainPoint(1.42f, 1.53f, 2.75f), RainPoint(-2.47f, 1.43f, 2.22f) },
            };
        }

        static StorefrontModel Thai()
        {
            var mesh = new LowPoly();
            var charcoal = RainColor(0x252031);
            var teal = RainColor(0x238691);
            var china = RainColor(0xb9c0ba);
            var cream = RainColor(0xf6d8a4);
            var gold = RainColor(0xffa04b);
            var straw = RainColor(0xb37c51);
            var wood = RainColor(0x775548);

            RainBox(mesh, -3.44f, 0.07f, 0, 6.88f, 2.75f, 0.12f, RainColor(0x54445f));
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * 3.03f;
                RainBox(mesh, x - 0.16f, 0.75f, 0.12f, 0.32f, 0.29f, 0.14f, charcoal);
                RainBox(mesh, x - 0.075f, 0.83f, 0.12f, 0.15f, 0.15f, 3.64f, china, teal);
                RainBox(mesh, x - 0.08f, 2.66f, 0.12f, 0.16f, 0.15f, 4.30f, china, teal);
                RainBar(mesh, x, 0.94f, 3.38f, x, 1.61f, 3.89f, 0.095f, china);
                RainBar(mesh, x, 0.87f, 3.69f, x, 2.75f, 4.39f, 0.11f, teal);
            }
            RainBox(mesh, -3.07f, 2.69f, 0.12f, 6.14f, 0.14f, 4.17f, wood);
            RainWeave(mesh, -2.92f, 2.61f, 0.30f, 5.84f, 3.75f, straw, RainColor(0xd49b62));
            RainBox(mesh, -2.88f, 2.23f, 2.27f, 5.74f, 0.43f, 0.14f, wood, straw);
            var jarColors = new[] { cream, teal, RainColor(0xbf4c40), RainColor(0x55864d), gold, china };
            for (var i = 0; i < 10; i++)
                RainJar(mesh, -2.54f + i * 0.55f, 2.45f, 2.41f, jarColors[i % jarColors.Length], cream);
            RainAwning(mesh, 3.44f, 0.83f, 2.83f, 3.74f, 4.48f, 12, teal, cream, 0.24f);
            RainBox(mesh, -3.45f, 0.89f, 3.69f, 6.90f, 0.13f, 0.10f, RainColor(0x426b86));

            RainLantern(mesh, -2.53f, 1.03f, 3.70f, 0.22f, 0.69f, RainColor(0xff7354), RainColor(0xb93b42), cream);
            RainLantern(mesh, -1.79f, 1.08f, 3.71f, 0.21f, 0.71f, gold, RainColor(0xc98144), cream);
            RainLantern(mesh, -0.25f, 1.12f, 3.68f, 0.15f, 0.55f, gold, charcoal, cream);
            RainLantern(mesh, 1.49f, 1.06f, 3.69f, 0.22f, 0.69f, RainColor(0x58d4e0), teal, china);
            RainLantern(mesh, 2.25f, 1.06f, 3.72f, 0.22f, 0.69f, RainColor(0xff89bd), RainColor(0xb64d85), cream);
            var flag = new[] { RainColor(0xd1474e), RainColor(0xf6dfc7), RainColor(0x464e86), RainColor(0xf6dfc7), RainColor(0xd1474e) };
            for (var i = 0; i < flag.Length; i++)
                RainBox(mesh, 2.48f, 0.74f - (i % 2) * 0.045f, 2.67f + i * 0.17f, 0.66f, 0.09f, 0.17f, flag[i], flag[i]);

            RainBox(mesh, -2.36f, 0.61f, 0.35f, 4.71f, 0.89f, 0.95f, wood);
            RainBox(mesh, -2.42f, 0.59f, 0.30f, 4.82f, 0.91f, 0.20f, teal);
            RainWeave(mesh, -1.82f, 0.58f, 0.53f, 3.66f, 0.68f, straw, RainColor(0xeabe78));
            RainBox(mesh, -2.48f, 0.37f, 1.27f, 4.96f, 1.20f, 0.16f, china, RainColor(0xe0b69d));
            RainBox(mesh, -2.39f, 0.39f, 1.43f, 4.79f, 1.09f, 0.045f, RainColor(0xbb8b66));
            RainWheel(mesh, -1.75f, 0.30f, 0.51f, 0.40f, china, charcoal);
            RainWheel(mesh, 1.74f, 0.38f, 0.48f, 0.35f, china, charcoal);
            RainStool(mesh, -0.55f, 0.32f, 0.12f, 0.54f, RainColor(0xf5554c), charcoal);
            RainStool(mesh, 0.57f, 0.32f, 0.12f, 0.54f, RainColor(0x597fe4), charcoal);
            RainBananaPot(mesh, -3.02f, 0.43f, wood);
            RainGasTank(mesh, 2.92f, 0.44f, 0.12f, teal, charcoal, china);
            RainBar(mesh, 2.93f, 0.53f, 1.08f, 2.46f, 0.53f, 0.83f, 0.047f, charcoal);

            var burner = new Vector2(-1.10f, 0.76f);
            mesh.Prism(burner, 0.48f, 1.47f, 1.60f, 8, charcoal);
            mesh.Prism(burner, 0.34f, 1.60f, 1.66f, 8, RainColor(0xdc4d38));
            for (var side = -1; side <= 1; side += 2)
                RainBox(mesh, burner.x + 0.29f * side - 0.04f, 0.67f, 1.62f, 0.09f, 0.19f, 0.19f, charcoal);
            RainBowl(mesh, burner.x, burner.y, 1.77f, 0.57f, 0.29f, RainColor(0x56516d), RainColor(0xf39843));
            RainBar(mesh, -0.64f, 0.94f, 1.96f, -0.16f, 1.24f, 2.14f, 0.10f, charcoal);
            RainBar(mesh, -0.31f, 1.13f, 2.09f, -0.11f, 1.27f, 2.16f, 0.11f, wood);
            RainBowl(mesh, 1.05f, 0.82f, 1.48f, 0.31f, 0.13f, cream, wood);
            RainBowl(mesh, 1.05f, 0.82f, 1.59f, 0.29f, 0.13f, cream, wood);
            RainBowl(mesh, 1.05f, 0.82f, 1.70f, 0.27f, 0.14f, cream, gold);
            RainJar(mesh, 1.70f, 0.66f, 1.48f, RainColor(0xb64046), china);
            RainJar(mesh, 2.04f, 0.77f, 1.48f, RainColor(0x5a944f), cream);
            RainCup(mesh, -1.98f, 1.04f, 1.48f, 0.16f, cream, wood);
            var sign = RainSign(mesh, 1.28f, 1.16f, 3.95f, 3.69f, RainColor(0x23405c), RainColor(0x398e9c));
            return new StorefrontModel(mesh, 3, RainPoint(0.37f, 1.43f, 1.28f), sign,
                RainPoint(burner.x, burner.y, 2.08f), RainPoint(1.05f, 0.82f, 1.94f))
            {
                Flame = RainPoint(burner.x, 0.59f, 1.64f),
                Lamps = new[] { RainPoint(-0.25f, 1.03f, 3.28f), RainPoint(burner.x, 0.57f, 1.64f) },
            };
        }

        static Color RainColor(int hex) => Palette.Hex(hex);

        // The layout is ground XY. The helpers take positive heights to keep all prop placements readable.
        static Vector3 RainPoint(float x, float y, float height) => new Vector3(x, y, -height);

        static void RainBox(LowPoly mesh, float x, float y, float z, float w, float d, float h, Color color, Color? front = null)
        {
            mesh.Box(new Vector3(x, y, z), new Vector3(w, d, h), color, front);
        }

        static void RainBar(LowPoly mesh, float x0, float y0, float h0, float x1, float y1, float h1, float width, Color color)
        {
            mesh.Bar(RainPoint(x0, y0, h0), RainPoint(x1, y1, h1), width, color);
        }

        static Vector3 RainSign(LowPoly mesh, float x, float y, float h, float baseH, Color body, Color edge)
        {
            RainBox(mesh, x - 1.29f, y + 0.11f, baseH, 0.17f, 0.40f, h - baseH + 0.25f, body);
            RainBox(mesh, x + 1.12f, y + 0.11f, baseH, 0.17f, 0.40f, h - baseH + 0.25f, body);
            RainBox(mesh, x - 1.53f, y, h - 0.032f, 3.06f, 0.22f, 2.08f, body, body);
            RainBox(mesh, x - 1.57f, y + 0.012f, h + 2.02f, 3.14f, 0.25f, 0.10f, edge);
            RainBox(mesh, x - 1.57f, y + 0.012f, h - 0.08f, 3.14f, 0.25f, 0.10f, edge);
            return RainPoint(x, y - 0.021f, h);
        }

        static void RainRoof(LowPoly mesh, float halfWidth, float frontY, float ridgeY, float backY,
            float frontH, float ridgeH, float backH, Color tile, Color edge, bool slate)
        {
            RainSlope(mesh, halfWidth, frontY, ridgeY, frontH, ridgeH, tile);
            RainSlope(mesh, halfWidth, ridgeY, backY, ridgeH, backH, tile);
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * (halfWidth - 0.11f);
                mesh.Tri(RainPoint(x, frontY, frontH - 0.02f), RainPoint(x, ridgeY, ridgeH), RainPoint(x, backY, backH - 0.03f), tile);
                RainBar(mesh, x, frontY, frontH + 0.04f, x, ridgeY, ridgeH + 0.04f, 0.19f, edge);
                RainBar(mesh, x, ridgeY, ridgeH + 0.04f, x, backY, backH + 0.04f, 0.19f, edge);
            }
            int columns = slate ? 21 : 18;
            for (var pitch = 0; pitch < 2; pitch++)
            {
                var startY = pitch == 0 ? frontY : backY;
                var startH = pitch == 0 ? frontH : backH;
                var tileWidth = 2 * (halfWidth - 0.12f) / columns;
                for (var row = 0; row < 4; row++)
                {
                    var t = row / 4f;
                    var y0 = Mathf.Lerp(startY, ridgeY, t);
                    var y1 = Mathf.Lerp(startY, ridgeY, t + 0.24f);
                    var y = Mathf.Min(y0, y1) + 0.01f;
                    var h = Mathf.Lerp(startH, ridgeH, t + 0.034f);
                    for (var col = 0; col < columns; col++)
                    {
                        var x = -halfWidth + 0.12f + (col + (row % 2) * 0.35f) * tileWidth;
                        var width = Mathf.Min(tileWidth - 0.036f, halfWidth - 0.13f - x);
                        var face = Color.Lerp(tile, edge, 0.13f + ((row * 19 + col * 7) % 9) * 0.049f);
                        RainSlopeStrip(mesh, x, width, y0, y1, h + 0.07f, Mathf.Lerp(startH, ridgeH, t + 0.24f) + 0.025f, face);
                        var l = slate ? width * 0.63f : width * 0.33f;
                        RainBox(mesh, x + (width - l) * 0.5f, y, h - 0.03f, l, 0.085f, 0.10f, face);
                    }
                }
            }
            RainBox(mesh, -halfWidth + 0.045f, ridgeY - 0.13f, ridgeH - 0.01f, halfWidth * 2 - 0.09f, 0.26f, 0.17f, edge);
            RainBox(mesh, -halfWidth + 0.07f, frontY + 0.02f, frontH - 0.14f, halfWidth * 2 - 0.14f, 0.16f, 0.16f, tile);
        }

        static void RainSlope(LowPoly mesh, float halfWidth, float y0, float y1, float h0, float h1, Color color)
        {
            RainSlopeStrip(mesh, -halfWidth, 2f * halfWidth, y0, y1, h0, h1, color);
        }

        static void RainSlopeStrip(LowPoly mesh, float x, float width, float y0, float y1, float h0, float h1, Color color)
        {
            if (y1 < y0)
            {
                (y0, y1) = (y1, y0);
                (h0, h1) = (h1, h0);
            }
            mesh.Quad(RainPoint(x, y0, h0), RainPoint(x + width, y0, h0), RainPoint(x + width, y1, h1), RainPoint(x, y1, h1), color);
        }

        static void RainAwning(LowPoly mesh, float halfWidth, float front, float back, float frontH, float backH,
            int stripes, Color first, Color second, float valance)
        {
            var width = halfWidth * 2f / stripes;
            for (var i = 0; i < stripes; i++)
            {
                var x = -halfWidth + i * width;
                var color = i % 2 == 0 ? first : second;
                RainSlopeStrip(mesh, x, width, front, back, frontH, backH, color);
                RainBar(mesh, x + 0.015f, front + 0.032f, frontH + 0.028f, x + 0.015f, back, backH + 0.028f, 0.034f, Color.Lerp(color, second, 0.2f));
                RainBox(mesh, x, front, frontH - valance * 0.70f, width, 0.10f, valance * 0.75f, color, color);
                RainBox(mesh, x + width * 0.16f, front, frontH - valance, width * 0.68f, 0.11f, valance * 0.32f, color, color);
            }
        }

        static void RainLantern(LowPoly mesh, float x, float y, float top, float radius, float height, Color paper, Color shade, Color flame)
        {
            var c = new Vector2(x, y);
            var h = top - height;
            RainBar(mesh, x, y, top, x, y, top - height * 0.19f, 0.06f, shade);
            mesh.Prism(c, radius * 0.55f, h + height * 0.81f, h + height * 0.89f, 8, shade);
            for (var row = 0; row < 7; row++)
            {
                var topFrac = (row + 1f) / 7f;
                var bottomFrac = row / 7f;
                var r0 = radius * Mathf.Lerp(0.53f, 1, Mathf.Sin(Mathf.PI * bottomFrac));
                var r1 = radius * Mathf.Lerp(0.53f, 1, Mathf.Sin(Mathf.PI * topFrac));
                var rowH = h + height * (0.10f + bottomFrac * 0.70f);
                var nextH = h + height * (0.10f + topFrac * 0.70f);
                RainBand(mesh, c, r0, r1, rowH, nextH, 8, row % 2 == 0 ? paper : Color.Lerp(paper, flame, 0.43f));
                mesh.Prism(c, r0 + 0.008f, rowH, rowH + height * 0.020f, 8, Color.Lerp(paper, shade, 0.43f), false);
            }
            mesh.Prism(c, radius * 0.52f, h + height * 0.07f, h + height * 0.13f, 8, shade);
            mesh.Prism(c, radius * 0.15f, h - height * 0.06f, h + height * 0.07f, 4, flame);
        }

        static void RainBand(LowPoly mesh, Vector2 center, float r0, float r1, float h0, float h1, int sides, Color color)
        {
            for (var side = 0; side < sides; side++)
            {
                var a = (side + 0.5f) * (2 * Mathf.PI / sides);
                var b = (side + 1.5f) * (2 * Mathf.PI / sides);
                var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var v = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                var c = Color.Lerp(color, color * 0.68f, 0.5f + 0.5f * Mathf.Sin((a + b) * 0.5f));
                c.a = 1;
                var bottomA = center + u * r0;
                var bottomB = center + v * r0;
                var topA = center + u * r1;
                var topB = center + v * r1;
                mesh.Quad(RainPoint(bottomA.x, bottomA.y, h0), RainPoint(bottomB.x, bottomB.y, h0),
                    RainPoint(topB.x, topB.y, h1), RainPoint(topA.x, topA.y, h1), c);
            }
        }

        static void RainBowl(LowPoly mesh, float x, float y, float h, float r, float deep, Color glaze, Color contents)
        {
            var center = new Vector2(x, y);
            mesh.Prism(center, r * 0.47f, h, h + deep * 0.20f, 8, glaze);
            RainBand(mesh, center, r * 0.48f, r, h + deep * 0.17f, h + deep * 0.90f, 8, glaze);
            mesh.Prism(center, r, h + deep * 0.91f, h + deep, 8, glaze, false);
            mesh.Prism(center, r * 0.90f, h + deep * 0.82f, h + deep * 0.87f, 8, contents);
            RainBand(mesh, center, r * 0.9f, r, h + deep * 0.86f, h + deep, 8, Color.Lerp(glaze, contents, 0.31f));
        }

        static void RainStockpot(LowPoly mesh, float x, float y, float h, float r, float size, Color steel)
        {
            var center = new Vector2(x, y);
            var dark = RainColor(0x473b59);
            mesh.Prism(center, r * 0.88f, h, h + 0.06f, 10, dark);
            mesh.Prism(center, r * 0.96f, h + 0.06f, h + size, 10, steel);
            mesh.Prism(center, r * 1.02f, h + size - 0.05f, h + size + 0.035f, 10, RainColor(0xd7c9c5));
            mesh.Prism(center, r * 0.84f, h + size + 0.02f, h + size + 0.045f, 10, RainColor(0xb36a48));
            for (var side = -1; side <= 1; side += 2)
            {
                var sx = x + r * side;
                RainBar(mesh, sx, y - 0.16f, h + size * 0.75f, sx + 0.20f * side, y - 0.15f, h + size * 0.76f, 0.055f, dark);
                RainBar(mesh, sx, y + 0.16f, h + size * 0.75f, sx + 0.20f * side, y + 0.15f, h + size * 0.76f, 0.055f, dark);
                RainBar(mesh, sx + 0.20f * side, y - 0.15f, h + size * 0.76f, sx + 0.20f * side, y + 0.15f, h + size * 0.76f, 0.07f, dark);
            }
        }

        static void RainCup(LowPoly mesh, float x, float y, float h, float r, Color china, Color drink)
        {
            var center = new Vector2(x, y);
            mesh.Prism(center, r * 1.44f, h, h + 0.035f, 8, china);
            RainBand(mesh, center, r * 0.70f, r, h + 0.035f, h + r * 1.42f, 8, china);
            mesh.Prism(center, r * 0.90f, h + r * 1.37f, h + r * 1.40f, 8, drink);
            mesh.Prism(center, r, h + r * 1.41f, h + r * 1.50f, 8, china, false);
            RainBar(mesh, x + r * 0.79f, y, h + r * 0.70f, x + r * 1.40f, y, h + r * 0.78f, r * 0.29f, china);
            RainBar(mesh, x + r * 0.89f, y, h + r * 1.25f, x + r * 1.40f, y, h + r * 1.18f, r * 0.29f, china);
            RainBar(mesh, x + r * 1.40f, y, h + r * 0.78f, x + r * 1.40f, y, h + r * 1.18f, r * 0.28f, china);
        }

        static void RainJar(LowPoly mesh, float x, float y, float h, Color glass, Color cap)
        {
            var c = new Vector2(x, y);
            mesh.Prism(c, 0.13f, h, h + 0.24f, 6, glass);
            RainBand(mesh, c, 0.13f, 0.085f, h + 0.24f, h + 0.29f, 6, glass);
            mesh.Prism(c, 0.09f, h + 0.29f, h + 0.34f, 6, cap);
        }

        static void RainStool(LowPoly mesh, float x, float y, float h, float size, Color seat, Color leg)
        {
            var c = new Vector2(x, y);
            for (var i = 0; i < 4; i++)
            {
                var dx = i % 2 == 0 ? -0.14f : 0.14f;
                var dy = i < 2 ? -0.13f : 0.13f;
                RainBar(mesh, x + dx * 1.32f, y + dy * 1.32f, h, x + dx, y + dy, h + size - 0.12f, 0.074f, leg);
            }
            RainBar(mesh, x - 0.16f, y - 0.13f, h + size * 0.31f, x + 0.16f, y - 0.13f, h + size * 0.31f, 0.055f, leg);
            mesh.Prism(c, 0.26f, h + size - 0.145f, h + size - 0.065f, 6, leg);
            mesh.Prism(c, 0.27f, h + size - 0.080f, h + size, 6, seat);
        }

        static void RainBoard(LowPoly mesh, float x, float y, float h, float width, float height, Color frame, Color chalk)
        {
            var deck = RainColor(0x37283f);
            var b = y - 0.18f;
            var t = y + 0.13f;
            for (var side = -1; side <= 1; side += 2)
            {
                var u = x + side * width * 0.5f;
                RainBar(mesh, u, b, h, u, t, h + height, 0.071f, frame);
                RainBar(mesh, u, y + 0.34f, h, u, t, h + height, 0.071f, frame);
            }
            mesh.Quad(RainPoint(x - width * 0.43f, b + 0.04f, h + 0.08f), RainPoint(x + width * 0.43f, b + 0.04f, h + 0.08f),
                RainPoint(x + width * 0.43f, t - 0.02f, h + height - 0.05f), RainPoint(x - width * 0.43f, t - 0.02f, h + height - 0.05f), deck);
            for (var i = 0; i < 3; i++)
            {
                var f = 0.72f - i * 0.18f;
                var d = Mathf.Lerp(b, t, f) - 0.015f;
                RainBar(mesh, x - width * 0.27f, d, h + height * f, x + width * (i == 1 ? 0.05f : 0.22f), d, h + height * f, 0.04f, chalk);
            }
        }

        static void RainPot(LowPoly mesh, float x, float y, float h, float r, Color glaze, bool flowers)
        {
            var center = new Vector2(x, y);
            var leaf = RainColor(flowers ? 0x638d6a : 0x578052);
            var wetLeaf = RainColor(flowers ? 0x477358 : 0x345f4c);
            RainBand(mesh, center, r * 0.70f, r, h, h + r * 1.12f, 6, glaze);
            mesh.Prism(center, r * 1.10f, h + r * 1.10f, h + r * 1.33f, 6, glaze);
            for (var stem = 0; stem < 7; stem++)
            {
                var a = stem * 2.39996f;
                var s = 0.20f + (stem % 4) * 0.08f;
                var dx = r * Mathf.Cos(a) * (0.53f + stem % 3 * 0.22f);
                var dy = r * Mathf.Sin(a) * 0.81f;
                var flowerH = h + 1.28f * r + s;
                RainBar(mesh, x, y, h + 1.27f * r, x + dx, y + dy, flowerH, 0.046f, wetLeaf);
                RainBox(mesh, x + dx - 0.12f, y + dy - 0.07f, flowerH - 0.13f, 0.24f, 0.16f, 0.10f, stem % 2 == 0 ? wetLeaf : leaf);
                RainBox(mesh, x + dx * 0.51f - 0.065f, y + dy * 0.51f - 0.10f, flowerH + 0.018f, 0.13f, 0.21f, 0.078f, stem % 2 == 0 ? leaf : wetLeaf);
                if (flowers && stem % 3 != 1)
                    RainBlossom(mesh, x + dx, y + dy - 0.02f, flowerH + 0.10f, 0.10f, RainColor(stem % 2 == 0 ? 0xf283b7 : 0xe7a1d3), RainColor(0xffca8f));
            }
        }

        static void RainBlossom(LowPoly mesh, float x, float y, float h, float r, Color petal, Color center)
        {
            RainBox(mesh, x - r * 0.52f, y - r * 0.44f, h - r, r * 1.04f, r * 1.07f, r * 2.0f, petal, petal);
            RainBox(mesh, x - r, y - r * 0.48f, h - r * 0.48f, r * 2f, r * 1.12f, r * 0.96f, petal, petal);
            RainBox(mesh, x - r * 0.34f, y - r * 0.62f, h - r * 0.34f, r * 0.68f, r * 0.48f, r * 0.68f, center, center);
        }

        static void RainCafeDoor(LowPoly mesh, float x, float y, Color plum, Color stone, Color trim, Color glass)
        {
            const float spring = 2.58f;
            const float inner = 0.65f;
            const float outer = 0.86f;
            RainBox(mesh, x - outer, y - 0.04f, 0.31f, 0.21f, 0.24f, spring - 0.31f, stone, trim);
            RainBox(mesh, x + inner, y - 0.04f, 0.31f, 0.21f, 0.24f, spring - 0.31f, stone, trim);
            RainBox(mesh, x - inner, y - 0.01f, 0.32f, 2 * inner, 0.10f, 0.79f, plum);
            RainBox(mesh, x - inner, y - 0.01f, 1.10f, 2 * inner, 0.10f, spring - 1.10f, glass, glass);
            for (var i = 0; i < 8; i++)
            {
                var a = Mathf.PI * i / 8f;
                var b = Mathf.PI * (i + 1f) / 8f;
                var o0 = RainPoint(x + outer * Mathf.Cos(a), y - 0.047f, spring + outer * Mathf.Sin(a));
                var o1 = RainPoint(x + outer * Mathf.Cos(b), y - 0.047f, spring + outer * Mathf.Sin(b));
                var i0 = RainPoint(x + inner * Mathf.Cos(a), y - 0.047f, spring + inner * Mathf.Sin(a));
                var i1 = RainPoint(x + inner * Mathf.Cos(b), y - 0.047f, spring + inner * Mathf.Sin(b));
                var front = i % 2 == 0 ? trim : stone;
                mesh.Quad(o0, o1, i1, i0, front);
                mesh.Quad(i0, i1, i1 + Vector3.up * 0.18f, i0 + Vector3.up * 0.18f, plum);
                mesh.Tri(RainPoint(x, y - 0.012f, spring), i0 + Vector3.up * 0.035f, i1 + Vector3.up * 0.035f, glass);
            }
            RainBox(mesh, x - inner, y - 0.07f, 1.13f, 2 * inner, 0.12f, 0.075f, plum);
            RainBox(mesh, x - inner, y - 0.07f, 2.18f, 2 * inner, 0.12f, 0.075f, plum);
            RainBox(mesh, x - 0.045f, y - 0.07f, 0.31f, 0.09f, 0.13f, 2.92f, plum);
            RainBox(mesh, x - 0.17f, y - 0.095f, 1.23f, 0.046f, 0.16f, 0.19f, RainColor(0xffc282));
            RainBox(mesh, x + 0.12f, y - 0.095f, 1.23f, 0.046f, 0.16f, 0.19f, RainColor(0xffc282));
        }

        static void RainCafeVines(LowPoly mesh, Color pollen)
        {
            var twig = RainColor(0x576749);
            var leaf = RainColor(0x64865b);
            for (var trellis = 0; trellis < 4; trellis++)
            {
                var x = trellis == 0 ? -3.65f : trellis == 1 ? -1.39f : trellis == 2 ? -0.48f : 3.57f;
                var previous = RainPoint(x, 1.40f, 0.37f);
                for (var i = 0; i < 14; i++)
                {
                    var h = 0.61f + i * 0.247f;
                    var x1 = x + Mathf.Sin(i * 1.36f + trellis * 2.4f) * 0.18f;
                    var y = 1.38f - (i % 3) * 0.028f;
                    var point = RainPoint(x1, y, h);
                    mesh.Bar(previous, point, 0.078f, twig);
                    var leafX = x1 + ((i % 2) * 2 - 1) * 0.13f;
                    RainBox(mesh, leafX - 0.094f, y - 0.08f, h - 0.04f, 0.19f, 0.13f, 0.12f, i % 3 == 0 ? leaf : twig);
                    RainBox(mesh, x1 - 0.09f, y - 0.05f, h + 0.06f, 0.18f, 0.15f, 0.10f, i % 3 == 0 ? twig : leaf);
                    if (i % 3 != 1)
                        RainBlossom(mesh, x1, y - 0.08f, h + 0.04f, 0.12f + i % 3 * 0.025f, RainColor(i % 2 == 0 ? 0xda5b9c : 0xf485b4), pollen);
                    previous = point;
                }
            }
            for (var i = 0; i < 23; i++)
            {
                var x = -3.62f + i * 0.325f;
                var h = 4.30f + 0.13f * Mathf.Sin(i * 0.84f);
                RainBox(mesh, x - 0.12f, 1.44f - i % 3 * 0.045f, h, 0.32f, 0.22f, 0.17f, i % 2 == 0 ? leaf : twig);
                RainBox(mesh, x, 1.50f, h + 0.07f, 0.24f, 0.32f, 0.18f, i % 2 == 0 ? twig : leaf);
                if (i % 3 != 2)
                    RainBlossom(mesh, x, 1.39f, h + 0.09f, 0.12f + i % 3 * 0.034f, RainColor(i % 2 == 0 ? 0xef7eb6 : 0xb55589), pollen);
            }
        }

        static void RainCafeTable(LowPoly mesh, float x, float y, Color frame, Color lacquer, Color china)
        {
            var c = new Vector2(x, y + 0.05f);
            mesh.Prism(c, 0.29f, 0.18f, 0.25f, 6, frame);
            mesh.Prism(c, 0.10f, 0.24f, 0.88f, 6, frame);
            mesh.Prism(c, 0.42f, 0.86f, 0.99f, 8, lacquer);
            RainCup(mesh, x + 0.05f, y + 0.03f, 0.99f, 0.11f, china, frame);
            for (var side = -1; side <= 1; side += 2)
            {
                var seat = x + side * 0.66f;
                RainStool(mesh, seat, y, 0.18f, 0.53f, lacquer, frame);
                for (var end = -1; end <= 1; end += 2)
                    RainBar(mesh, seat + side * 0.15f, y + end * 0.13f, 0.49f, seat + side * 0.21f, y + end * 0.13f, 1.15f, 0.073f, frame);
                RainBar(mesh, seat + side * 0.21f, y - 0.17f, 1.14f, seat + side * 0.21f, y + 0.17f, 1.14f, 0.098f, lacquer);
                RainBar(mesh, seat + side * 0.18f, y - 0.15f, 0.96f, seat + side * 0.18f, y + 0.15f, 0.96f, 0.07f, lacquer);
            }
        }

        static void RainEspresso(LowPoly mesh, float x, float y, float h, Color steel, Color dark, Color lamp)
        {
            RainBox(mesh, x - 0.45f, y - 0.16f, h, 0.90f, 0.50f, 0.075f, dark);
            RainBox(mesh, x - 0.39f, y + 0.11f, h + 0.065f, 0.78f, 0.22f, 0.48f, steel);
            RainBox(mesh, x - 0.45f, y - 0.11f, h + 0.41f, 0.90f, 0.50f, 0.16f, steel);
            RainBox(mesh, x - 0.43f, y - 0.125f, h + 0.46f, 0.86f, 0.035f, 0.073f, dark);
            for (var i = 0; i < 4; i++)
                RainBox(mesh, x - 0.34f + i * 0.18f, y - 0.151f, h + 0.475f, 0.09f, 0.04f, 0.048f, lamp);
            mesh.Prism(new Vector2(x + 0.14f, y - 0.02f), 0.14f, h + 0.31f, h + 0.41f, 6, dark);
            RainBar(mesh, x + 0.14f, y - 0.05f, h + 0.34f, x + 0.14f, y - 0.31f, h + 0.34f, 0.055f, dark);
            RainCup(mesh, x + 0.14f, y - 0.05f, h + 0.075f, 0.11f, lamp, dark);
        }

        static void RainWeave(LowPoly mesh, float x, float y, float h, float width, float height, Color straw, Color fiber)
        {
            var columns = Mathf.Max(1, Mathf.RoundToInt(width / 0.34f));
            var rows = Mathf.Max(1, Mathf.RoundToInt(height / 0.21f));
            var cellW = width / columns;
            var cellH = height / rows;
            RainBox(mesh, x - 0.025f, y + 0.012f, h - 0.027f, width + 0.05f, 0.09f, height + 0.055f, straw);
            for (var row = 0; row < rows; row++)
                for (var col = 0; col < columns; col++)
                {
                    var strand = Color.Lerp(straw, fiber, (row + col) % 2 == 0 ? 0.55f : 0.09f);
                    RainBox(mesh, x + col * cellW, y, h + row * cellH, cellW - 0.018f, 0.047f, cellH - 0.021f, strand, strand);
                }
        }

        static void RainWheel(LowPoly mesh, float x, float y, float h, float radius, Color hub, Color rubber)
        {
            const int faces = 10;
            for (var i = 0; i < faces; i++)
            {
                var a = Mathf.PI * 2 * i / faces;
                var b = Mathf.PI * 2 * (i + 1) / faces;
                var ax = x + radius * Mathf.Cos(a);
                var bx = x + radius * Mathf.Cos(b);
                var az = h + radius * Mathf.Sin(a);
                var bz = h + radius * Mathf.Sin(b);
                var c = i % 2 == 0 ? rubber : RainColor(0x3e3950);
                mesh.Quad(RainPoint(ax, y, az), RainPoint(bx, y, bz), RainPoint(bx, y + 0.23f, bz), RainPoint(ax, y + 0.23f, az), c);
                mesh.Tri(RainPoint(x, y + 0.012f, h), RainPoint(bx, y, bz), RainPoint(ax, y, az), rubber);
                RainBar(mesh, x, y - 0.016f, h, Mathf.Lerp(x, ax, 0.7f), y - 0.016f, Mathf.Lerp(h, az, 0.7f), 0.043f, hub);
            }
            RainBox(mesh, x - 0.079f, y - 0.035f, h - 0.076f, 0.158f, 0.13f, 0.152f, hub);
        }

        static void RainGasTank(LowPoly mesh, float x, float y, float h, Color teal, Color hose, Color steel)
        {
            var c = new Vector2(x, y);
            mesh.Prism(c, 0.25f, h, h + 0.13f, 8, hose);
            RainBand(mesh, c, 0.22f, 0.28f, h + 0.10f, h + 0.24f, 8, teal);
            mesh.Prism(c, 0.28f, h + 0.24f, h + 0.69f, 8, teal, false);
            RainBand(mesh, c, 0.28f, 0.12f, h + 0.69f, h + 0.87f, 8, teal);
            mesh.Prism(c, 0.12f, h + 0.87f, h + 1.01f, 6, steel);
            RainBar(mesh, x - 0.16f, y, h + 1.00f, x + 0.16f, y, h + 1.00f, 0.067f, hose);
        }

        static void RainBananaPot(LowPoly mesh, float x, float y, Color glaze)
        {
            var c = new Vector2(x, y);
            RainBand(mesh, c, 0.28f, 0.37f, 0.13f, 0.58f, 6, glaze);
            mesh.Prism(c, 0.39f, 0.56f, 0.65f, 6, glaze);
            var leaf = RainColor(0x528965);
            var midrib = RainColor(0x8d9f63);
            for (var i = 0; i < 5; i++)
            {
                var dx = (i - 2) * 0.17f;
                var dy = i % 2 == 0 ? -0.20f : 0.32f;
                var h = 1.18f + (2 - Mathf.Abs(i - 2)) * 0.22f;
                var lower = RainPoint(x + dx * 0.53f, y + dy * 0.4f, h - 0.18f);
                var pivot = RainPoint(x + dx, y + dy, h + 0.12f);
                var tip = RainPoint(x + dx * 1.20f, y + dy * 1.22f, h + 0.45f);
                var wing = new Vector3(0.13f, 0.04f, 0.015f);
                mesh.Tri(lower, pivot - wing, tip, leaf);
                mesh.Tri(tip, pivot + wing, lower, RainColor(0x386f5b));
                mesh.Bar(RainPoint(x, y, 0.62f), lower, 0.045f, leaf);
                mesh.Bar(lower, tip, 0.026f, midrib);
            }
        }
    }
}

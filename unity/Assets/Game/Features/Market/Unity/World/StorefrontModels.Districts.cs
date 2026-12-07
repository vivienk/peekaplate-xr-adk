using UnityEngine;

namespace Game.Market.Unity
{
    internal static partial class StorefrontModels
    {
        static StorefrontModel Pearl()
        {
            var mesh = new LowPoly();
            var lacquer = Palette.Hex(0x9e293d);
            var gold = Palette.Hex(0xf6be68);
            var wood = Palette.Hex(0x6e3a32);
            DistrictBox(mesh, -3.32f, 0.06f, 0f, 6.64f, 3.82f, 0.14f, 0x665061);
            DistrictBox(mesh, -2.96f, 1.08f, 0.14f, 5.92f, 2.71f, 0.06f, 0xaa7452);
            DistrictBox(mesh, -3.13f, 3.49f, 0.14f, 6.26f, 0.40f, 4.65f, 0xaf734e);
            var brickTones = new[] { 0x72505e, 0x81545b, 0x93625e, 0x654954 };
            for (var row = 0; row < 11; row++)
            {
                var h = 0.19f + row * 0.40f;
                DistrictBox(mesh, -2.95f, 3.48f, h, 5.90f, 0.07f, 0.045f, 0x76504b);
                for (var side = -1; side <= 1; side += 2)
                {
                    var postX = side < 0 ? -3.37f : 2.85f;
                    var y0 = 0.85f + (row % 2) * 0.13f;
                    for (var meter = 0; meter < 5; meter++)
                    {
                        var y = y0 + meter * 0.57f;
                        var brick = (row + meter * 3) % 4;
                        DistrictBox(mesh, postX, y, h, 0.52f, 0.54f, 0.37f, brickTones[brick]);
                    }
                }
            }

            DistrictBox(mesh, -3.43f, 0.81f, 4.53f, 6.86f, 0.30f, 0.22f, 0x8c293a);
            DistrictBox(mesh, -3.47f, 0.77f, 4.73f, 6.94f, 0.18f, 0.08f, 0xbc5554);
            PearlClayRoof(mesh);
            DistrictSignHousing(mesh, 0f, 1.43f, 5.49f, 0x492337, 0xb05a52);

            // Folded shutters and their hinges sit outside the lit serving opening.
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side < 0 ? -2.89f : 2.52f;
                mesh.Box(new Vector3(x, 0.83f, 2.19f), new Vector3(0.37f, 0.41f, 2.32f), wood);
                for (var slat = 0; slat < 10; slat++)
                    mesh.Box(new Vector3(x + 0.025f, 0.80f, 2.21f + slat * 0.23f), new Vector3(0.32f, 0.13f, 0.18f), lacquer);
                DistrictBox(mesh, x + 0.11f, 0.77f, 2.23f, 0.055f, 0.11f, 2.20f, 0xe9a46a);
                DistrictLantern(mesh, side * 2.14f, 1.08f, 3.60f, 4.53f, 0.29f, gold, 0xb06740);
            }

            DistrictBox(mesh, -2.41f, 3.02f, 2.80f, 4.82f, 0.56f, 0.12f, 0x704237);
            var jars = new[] { 0xc07b43, 0x69a075, 0xbb6656, 0xd6ac66, 0x7d9180, 0xae7454, 0x799f9b };
            for (var i = 0; i < jars.Length; i++)
                DistrictJar(mesh, -1.99f + 0.66f * i, 3.23f, 2.92f, 0.19f, 0.40f + 0.055f * (i % 3), jars[i]);
            for (var i = 0; i < 5; i++)
            {
                var x = -1.54f + i * 0.63f;
                DistrictBox(mesh, x, 2.39f, 3.75f, 0.48f, 0.055f, 0.44f, 0xe7bd87);
                DistrictBox(mesh, x + 0.06f, 2.37f, 4.08f, 0.36f, 0.028f, 0.068f, 0xb76f50);
                mesh.Bar(DistrictPoint(x + 0.24f, 2.42f, 4.16f), DistrictPoint(x + 0.24f, 2.42f, 4.61f), 0.024f, wood);
            }

            DistrictBox(mesh, -2.18f, 0.68f, 0.15f, 4.68f, 0.90f, 1.57f, 0x802734);
            DistrictBox(mesh, -2.28f, 0.59f, 1.70f, 4.88f, 1.02f, 0.19f, 0xc47a52);
            DistrictBox(mesh, -2.24f, 0.57f, 1.63f, 4.80f, 0.14f, 0.08f, 0x9e433e);
            for (var i = 0; i < 5; i++)
            {
                var x = -2.04f + i * 0.91f;
                DistrictBox(mesh, x, 0.635f, 0.34f, 0.79f, 0.11f, 1.15f, i % 2 == 0 ? 0xb14746 : 0x9a3e45);
                DistrictBox(mesh, x + 0.063f, 0.617f, 1.38f, 0.66f, 0.05f, 0.054f, 0xdc7954);
            }
            DistrictWheel(mesh, 0.16f, 0.59f, 0.98f, 0.23f, 0.04f, gold);
            DistrictWheel(mesh, 0.16f, 0.56f, 0.98f, 0.14f, 0.035f, Palette.Hex(0xd58c4d));

            PearlOven(mesh, -2.68f, 1.43f);
            var bamboo = Palette.Hex(0xc89359);
            var steamer = new Vector2(-1.34f, 1.10f);
            for (var i = 0; i < 3; i++)
            {
                var height = 1.89f + 0.16f * i;
                mesh.Prism(steamer, 0.345f, height, height + 0.138f, 10, bamboo);
                mesh.Prism(steamer, 0.352f, height + 0.137f, height + 0.165f, 10, Palette.Hex(0xe4b978));
            }
            DistrictFrustum(mesh, steamer, 0.345f, 0.24f, 2.37f, 2.49f, 10, bamboo);
            mesh.Bar(DistrictPoint(-1.47f, 1.10f, 2.49f), DistrictPoint(-1.21f, 1.10f, 2.49f), 0.065f, gold);
            PearlMilkTea(mesh, 0.85f, 1.05f);
            PearlMilkTea(mesh, 1.23f, 1.20f);
            DistrictBox(mesh, 1.69f, 0.77f, 1.89f, 0.76f, 0.52f, 0.08f, 0xa64646);
            for (var i = 0; i < 3; i++)
                DistrictBun(mesh, 1.85f + 0.20f * i, 1.03f, 1.97f, 0.12f, 0xf0cd91);
            DistrictStool(mesh, -1.02f, 0.31f, lacquer);
            DistrictStool(mesh, 1.40f, 0.31f, lacquer);
            DistrictPlant(mesh, 2.92f, 0.51f);

            return new StorefrontModel(mesh, 4, DistrictPoint(0.07f, 1.72f, 1.58f), DistrictPoint(0f, 1.41f, 5.50f),
                DistrictPoint(-2.68f, 1.46f, 2.75f), DistrictPoint(steamer.x, steamer.y, 2.54f))
            {
                Lamps = new[]
                {
                    DistrictPoint(-2.14f, 0.73f, 3.90f), DistrictPoint(2.14f, 0.73f, 3.90f),
                    DistrictPoint(0f, 1.54f, 3.13f), DistrictPoint(-2.68f, 0.79f, 1.00f)
                }
            };
        }

        static void PearlClayRoof(LowPoly mesh)
        {
            var heights = new[] { 4.84f, 4.92f, 5.12f, 5.39f, 5.63f, 5.34f, 4.98f, 4.87f };
            var tiles = new[] { 0x4c485c, 0x5c5264, 0x514b61, 0x6b5b69, 0x46465a };
            for (var row = 0; row < heights.Length - 1; row++)
            {
                var y = 0.83f + row * 0.44f;
                for (var col = 0; col < 16; col++)
                {
                    var x = -3.46f + col * 0.4325f;
                    var edge = col == 0 || col == 15 ? 0.16f : col == 1 || col == 14 ? 0.065f : 0f;
                    var peak = heights[row] + edge;
                    var nextPeak = heights[row + 1] + edge;
                    DistrictSlope(mesh, x, x + 0.4325f, y, y + 0.44f, peak, nextPeak, Palette.Hex(tiles[(col * 3 + row * 2) % tiles.Length]));
                    mesh.Bar(DistrictPoint(x + 0.044f, y, peak + 0.04f), DistrictPoint(x + 0.044f, y + 0.44f, nextPeak + 0.04f), 0.085f,
                        Palette.Hex(tiles[(col + row) % tiles.Length]));
                }
            }
            mesh.Bar(DistrictPoint(-3.48f, 2.59f, 5.66f), DistrictPoint(3.48f, 2.59f, 5.66f), 0.16f, Palette.Hex(0x766176));
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * 3.24f;
                for (var row = 0; row < heights.Length - 1; row++)
                {
                    var y = 0.83f + row * 0.44f;
                    var southLow = DistrictPoint(x, y, 4.54f);
                    var northLow = DistrictPoint(x, y + 0.44f, 4.54f);
                    var northTop = DistrictPoint(x, y + 0.44f, heights[row + 1] + 0.065f);
                    var southTop = DistrictPoint(x, y, heights[row] + 0.065f);
                    if (side > 0) mesh.Quad(southLow, northLow, northTop, southTop, Palette.Hex(0x58414f));
                    else mesh.Quad(northLow, southLow, southTop, northTop, Palette.Hex(0x58414f));
                }
                mesh.Bar(DistrictPoint(side * 2.96f, 0.78f, 4.82f), DistrictPoint(side * 3.38f, 0.79f, 4.93f), 0.12f, Palette.Hex(0xa56667));
                mesh.Bar(DistrictPoint(side * 3.38f, 0.79f, 4.93f), DistrictPoint(side * 3.53f, 0.85f, 5.12f), 0.13f, Palette.Hex(0xae6b6d));
            }
        }

        static void PearlOven(LowPoly mesh, float x, float y)
        {
            var p = new Vector2(x, y);
            var pottery = Palette.Hex(0xbd7350);
            DistrictBox(mesh, x - 0.40f, y - 0.40f, 0.15f, 0.80f, 0.8f, 0.25f, 0x624449);
            mesh.Prism(p, 0.44f, 0.40f, 1.12f, 10, pottery);
            DistrictFrustum(mesh, p, 0.44f, 0.53f, 1.12f, 1.52f, 10, pottery);
            DistrictFrustum(mesh, p, 0.53f, 0.24f, 1.52f, 2.29f, 10, pottery);
            mesh.Prism(p, 0.19f, 2.25f, 2.68f, 8, Palette.Hex(0x63464c));
            mesh.Prism(p, 0.245f, 2.61f, 2.72f, 8, Palette.Hex(0x8b5960), false);
            var mouth = new[]
            {
                new Vector2(x - 0.27f, 0.70f), new Vector2(x + 0.27f, 0.70f),
                new Vector2(x + 0.27f, 1.03f), new Vector2(x + 0.16f, 1.18f),
                new Vector2(x - 0.16f, 1.18f), new Vector2(x - 0.27f, 1.03f)
            };
            DistrictProfile(mesh, mouth, y - 0.485f, y - 0.44f, Palette.Hex(0x59323f), Palette.Hex(0x53303b));
            DistrictBox(mesh, x - 0.21f, y - 0.51f, 0.73f, 0.42f, 0.09f, 0.11f, 0xf4753d);
            for (var i = 0; i < 3; i++)
                mesh.Cone(new Vector2(x - 0.137f + i * 0.13f, y - 0.54f), 0.095f, 0.80f, i == 1 ? 1.10f : 0.98f, 5,
                    Palette.Hex(i == 1 ? 0xffc56a : 0xed7a39));
        }

        static void PearlMilkTea(LowPoly mesh, float x, float y)
        {
            var p = new Vector2(x, y);
            DistrictFrustum(mesh, p, 0.113f, 0.147f, 1.88f, 2.38f, 8, Palette.Hex(0xdcaf7e));
            mesh.Prism(p, 0.139f, 2.04f, 2.19f, 8, Palette.Hex(0x9f4b51));
            mesh.Prism(p, 0.153f, 2.35f, 2.42f, 8, Palette.Hex(0xf3cb9c));
            DistrictFrustum(mesh, p, 0.145f, 0.069f, 2.41f, 2.47f, 8, Palette.Hex(0xe9c5a4));
            mesh.Bar(DistrictPoint(x + 0.018f, y, 2.46f), DistrictPoint(x + 0.069f, y, 2.62f), 0.038f, Palette.Hex(0xe97773));
            for (var i = 0; i < 3; i++)
                DistrictBox(mesh, x - 0.086f + i * 0.06f, y - 0.116f, 1.95f + i % 2 * 0.035f, 0.034f, 0.024f, 0.041f, 0x5a413f);
        }

        static StorefrontModel Ember()
        {
            var mesh = new LowPoly();
            var steel = Palette.Hex(0x59627c);
            var soot = Palette.Hex(0x40394c);
            DistrictBox(mesh, -3.30f, 0.09f, 0f, 6.60f, 2.87f, 0.12f, 0x545063);
            DistrictBox(mesh, -3.13f, 2.69f, 0.12f, 6.26f, 0.27f, 4.38f, 0x544e64);
            for (var slat = 0; slat < 24; slat++)
            {
                var x = -3.08f + slat * 0.26f;
                DistrictBox(mesh, x, 2.64f, 0.20f, 0.090f, 0.12f, 4.24f, slat % 4 == 0 ? 0x817889 : 0x686780);
            }
            DistrictBox(mesh, -2.89f, 2.555f, 1.56f, 5.78f, 0.12f, 2.04f, 0xa96f52);
            DistrictBox(mesh, -2.92f, 2.49f, 3.64f, 5.84f, 0.17f, 0.13f, 0xf0b572);
            foreach (var x in new[] { -3.07f, 3.07f })
            {
                mesh.Prism(new Vector2(x, 0.76f), 0.094f, 0.12f, 4.13f, 6, steel);
                mesh.Prism(new Vector2(x, 2.66f), 0.116f, 0.12f, 4.54f, 6, steel);
                mesh.Bar(DistrictPoint(x, 0.76f, 4.09f), DistrictPoint(x, 2.80f, 4.57f), 0.12f, steel);
                mesh.Bar(DistrictPoint(x, 0.77f, 3.62f), DistrictPoint(x, 1.44f, 4.23f), 0.082f, steel);
            }
            DistrictAwning(mesh, -3.27f, 3.27f, 0.66f, 2.92f, 4.18f, 4.68f, 12, 0xc76c41, 0xdbb385, 0xa74d39);
            DistrictSignHousing(mesh, 0.07f, 1.70f, 4.45f, 0x493345, 0xbd6f47);
            DistrictLantern(mesh, -2.55f, 1.02f, 3.38f, 4.16f, 0.25f, Palette.Hex(0xeb6657), 0x97444d);

            DistrictBox(mesh, -2.11f, 2.36f, 2.29f, 4.88f, 0.27f, 0.12f, 0x805241);
            var sauces = new[] { 0xc1554e, 0x9bac64, 0xe3aa64, 0xc97f47, 0x9f484b };
            for (var i = 0; i < sauces.Length; i++)
            {
                var p = new Vector2(1.13f + i * 0.28f, 2.47f);
                mesh.Prism(p, 0.094f, 2.40f, 2.76f + i % 2 * 0.09f, 6, Palette.Hex(sauces[i]));
                mesh.Prism(p, 0.046f, 2.76f + i % 2 * 0.09f, 2.85f + i % 2 * 0.09f, 6, Palette.Hex(0x583a44));
            }
            for (var i = 0; i < 5; i++)
            {
                var x = -1.82f + i * 0.73f;
                DistrictBox(mesh, x, 1.88f, 3.61f, 0.47f, 0.045f, 0.33f, 0x433643);
                DistrictBox(mesh, x + 0.085f, 1.86f, 3.70f, 0.27f, 0.03f, 0.045f, 0xcda682);
                DistrictBox(mesh, x + 0.14f, 1.86f, 3.81f, 0.17f, 0.03f, 0.033f, 0xa48072);
                mesh.Bar(DistrictPoint(x + 0.235f, 1.90f, 3.91f), DistrictPoint(x + 0.235f, 1.90f, 4.38f), 0.023f, soot);
            }

            DistrictBox(mesh, -2.33f, 0.69f, 0.56f, 4.77f, 0.91f, 1.00f, 0x87513d);
            DistrictBox(mesh, -2.44f, 0.60f, 1.52f, 4.97f, 1.16f, 0.14f, 0xa599a1);
            DistrictBox(mesh, -2.42f, 0.57f, 1.47f, 4.93f, 0.10f, 0.09f, 0x5e5e73);
            for (var i = 0; i < 8; i++)
                DistrictBox(mesh, -2.25f + i * 0.57f, 0.668f, 0.62f, 0.54f, 0.09f, 0.81f, i % 3 == 0 ? 0x9c5d46 : 0xad6c4a);
            DistrictBox(mesh, -0.75f, 0.62f, 0.75f, 1.77f, 0.09f, 0.54f, 0xa34942);
            DistrictBox(mesh, -0.55f, 0.592f, 0.83f, 1.37f, 0.045f, 0.065f, 0xe6a075);
            mesh.Bar(DistrictPoint(2.15f, 0.92f, 0.18f), DistrictPoint(2.15f, 0.92f, 0.77f), 0.16f, steel);
            foreach (var y in new[] { 0.44f, 1.54f })
            {
                DistrictWheel(mesh, -1.73f, y, 0.58f, 0.45f, 0.16f, soot, 0.77f);
                DistrictWheel(mesh, -1.73f, y - 0.01f, 0.58f, 0.36f, 0.14f, Palette.Hex(0x9b6b56), 0.80f, true);
                DistrictWheel(mesh, -1.73f, y - 0.025f, 0.58f, 0.14f, 0.17f, steel);
            }

            EmberGrill(mesh);
            DistrictBox(mesh, 1.33f, 0.79f, 1.66f, 0.81f, 0.66f, 0.085f, 0xb9a391);
            for (var i = 0; i < 3; i++)
            {
                DistrictBox(mesh, 1.43f + i * 0.22f, 0.88f, 1.75f, 0.16f, 0.20f, 0.12f, 0xe8c88a);
                DistrictBox(mesh, 1.43f + i * 0.22f, 1.15f, 1.75f, 0.16f, 0.20f, 0.10f, 0xa6a069);
            }
            DistrictBox(mesh, 2.52f, 0.25f, 0.13f, 0.76f, 0.68f, 0.65f, 0x40858d);
            DistrictBox(mesh, 2.49f, 0.22f, 0.76f, 0.82f, 0.74f, 0.13f, 0xa4c5c6);
            DistrictBox(mesh, 2.79f, 0.187f, 0.59f, 0.17f, 0.08f, 0.14f, 0x52536e);
            DistrictStool(mesh, 1.54f, 0.31f, Palette.Hex(0xba544d));

            return new StorefrontModel(mesh, 3, DistrictPoint(0.50f, 1.74f, 1.42f), DistrictPoint(0.07f, 1.68f, 4.46f),
                DistrictPoint(-1.50f, 1.00f, 2.11f), DistrictPoint(-0.49f, 1.14f, 2.12f))
            {
                Lamps = new[]
                {
                    DistrictPoint(-1.22f, 0.97f, 2.15f), DistrictPoint(0.37f, 1.63f, 3.20f),
                    DistrictPoint(-2.55f, 0.70f, 3.68f)
                }
            };
        }

        static void EmberGrill(LowPoly mesh)
        {
            DistrictBox(mesh, -2.15f, 0.78f, 1.66f, 2.21f, 0.73f, 0.19f, 0x4b444d);
            DistrictBox(mesh, -2.16f, 0.77f, 1.83f, 2.24f, 0.07f, 0.115f, 0x79717d);
            DistrictBox(mesh, -2.16f, 1.46f, 1.83f, 2.24f, 0.075f, 0.115f, 0x79717d);
            var coal = new[] { 0xe68b48, 0x9f4c3f, 0xf99e43, 0x69414a, 0xcf5743 };
            for (var row = 0; row < 3; row++)
                for (var col = 0; col < 12; col++)
                {
                    var p = new Vector2(-2.02f + col * 0.177f + (row % 2) * 0.05f, 0.90f + row * 0.17f);
                    mesh.Prism(p, 0.074f + col % 3 * 0.011f, 1.84f, 1.925f + col % 2 * 0.025f, 5, Palette.Hex(coal[(row + col * 3) % coal.Length]));
                }
            var grate = Palette.Hex(0x5d5866);
            for (var i = 0; i < 11; i++)
                mesh.Bar(DistrictPoint(-2.10f + i * 0.20f, 0.8f, 1.97f), DistrictPoint(-2.10f + i * 0.20f, 1.47f, 1.97f), 0.035f, grate);
            for (var i = 0; i < 3; i++)
                mesh.Bar(DistrictPoint(-2.11f, 0.86f + i * 0.25f, 1.96f), DistrictPoint(0.03f, 0.86f + i * 0.25f, 1.96f), 0.033f, grate);
            var meat = new[] { 0xc06c48, 0xe09b59, 0x8d995d, 0xe9ae6a };
            for (var i = 0; i < 6; i++)
            {
                var x = -1.93f + i * 0.338f;
                mesh.Bar(DistrictPoint(x - 0.075f, 0.66f, 2.01f), DistrictPoint(x + 0.085f, 1.48f, 2.04f), 0.032f, Palette.Hex(0xdab480));
                for (var piece = 0; piece < 3; piece++)
                    mesh.Prism(new Vector2(x - 0.043f + piece * 0.04f, 0.92f + piece * 0.165f), 0.10f,
                        1.986f, 2.10f + 0.023f * (piece % 2), 5, Palette.Hex(meat[(i + piece) % meat.Length]));
            }
        }

        static StorefrontModel Tide()
        {
            var mesh = new LowPoly();
            var teal = Palette.Hex(0x327478);
            var blueGlass = Palette.Hex(0x345472);
            var rubber = Palette.Hex(0x3e3549);
            DistrictWarehouse(mesh, 3.96f, 2.69f, 5.27f, 0x3c535e, 0x586371);
            DistrictBox(mesh, -3.80f, 2.58f, 0.12f, 1.58f, 0.20f, 3.72f, 0x45495b);
            for (var i = 0; i < 12; i++)
                DistrictBox(mesh, -3.75f, 2.535f, 0.25f + i * 0.288f, 1.48f, 0.07f, 0.076f, 0x66687c);
            DistrictBox(mesh, -3.75f, 0.075f, 0f, 7.65f, 2.63f, 0.08f, 0x514352);

            DistrictBox(mesh, -3.60f, 0.43f, 0.61f, 6.87f, 1.80f, 0.36f, 0x41404e);
            DistrictBox(mesh, -3.59f, 0.28f, 0.87f, 5.13f, 2.15f, 0.84f, 0x317376);
            DistrictBox(mesh, -3.60f, 0.268f, 0.96f, 5.15f, 2.18f, 0.15f, 0xe3bd8e);
            DistrictBox(mesh, -3.57f, 0.273f, 1.57f, 5.12f, 2.17f, 0.16f, 0xcc996f);
            DistrictBox(mesh, -3.57f, 2.22f, 1.72f, 5.10f, 0.22f, 1.99f, 0x886553);
            DistrictBox(mesh, -3.58f, 0.27f, 1.71f, 0.56f, 2.12f, 2.10f, 0x3e8884);
            DistrictBox(mesh, 1.15f, 0.27f, 1.71f, 0.40f, 2.14f, 2.10f, 0x498b86);
            DistrictBox(mesh, -3.60f, 0.265f, 3.45f, 5.18f, 2.19f, 0.29f, 0x4f9892);
            DistrictBox(mesh, -3.52f, 0.31f, 3.70f, 5.02f, 2.09f, 0.115f, 0xb8a789);
            DistrictBox(mesh, -3.40f, 0.41f, 3.81f, 4.77f, 1.89f, 0.09f, 0xcdb498);
            DistrictBox(mesh, -3.60f, 0.13f, 0.68f, 0.71f, 0.33f, 0.17f, 0xa7969a);
            DistrictBox(mesh, -3.60f, 0.237f, 1.15f, 0.105f, 0.07f, 0.29f, 0xd46563);

            // The cab has a sloped windscreen and a dropped hood above its fender.
            var cab = new[]
            {
                new Vector2(1.49f, 0.73f), new Vector2(3.72f, 0.73f), new Vector2(3.82f, 0.96f),
                new Vector2(3.69f, 1.59f), new Vector2(3.35f, 1.81f),
                new Vector2(2.73f, 2.93f), new Vector2(2.48f, 3.13f), new Vector2(1.49f, 3.13f)
            };
            DistrictProfile(mesh, cab, 0.34f, 2.36f, teal, Palette.Hex(0x417e82));
            var sideWindow = new[]
            {
                new Vector2(1.72f, 1.91f), new Vector2(3.19f, 1.91f),
                new Vector2(2.66f, 2.85f), new Vector2(1.72f, 2.85f)
            };
            DistrictProfile(mesh, sideWindow, 0.296f, 0.348f, blueGlass, Palette.Hex(0x2d3e60));
            mesh.Bar(DistrictPoint(1.83f, 0.272f, 2.73f), DistrictPoint(2.59f, 0.272f, 2.73f), 0.058f, Palette.Hex(0x69899d));
            mesh.Quad(DistrictPoint(3.338f, 2.16f, 1.89f), DistrictPoint(3.338f, 0.55f, 1.89f),
                DistrictPoint(2.817f, 0.55f, 2.87f), DistrictPoint(2.817f, 2.16f, 2.87f), blueGlass);
            mesh.Bar(DistrictPoint(3.340f, 1.36f, 1.89f), DistrictPoint(2.82f, 1.36f, 2.87f), 0.060f, Palette.Hex(0x527483));
            DistrictBox(mesh, 1.69f, 0.302f, 1.29f, 0.12f, 0.065f, 0.56f, 0x4b8587);
            DistrictBox(mesh, 1.88f, 0.267f, 1.59f, 0.30f, 0.09f, 0.075f, 0xaab3b0);
            DistrictBox(mesh, 1.53f, 0.289f, 0.93f, 2.20f, 0.06f, 0.13f, 0xe0b68a);
            DistrictBox(mesh, 3.49f, 0.29f, 0.72f, 0.38f, 2.12f, 0.16f, 0xa6979e);
            DistrictBox(mesh, 3.719f, 0.75f, 1.03f, 0.087f, 1.26f, 0.40f, 0x404853);
            for (var i = 0; i < 3; i++)
                DistrictBox(mesh, 3.802f, 0.79f, 1.07f + i * 0.11f, 0.035f, 1.18f, 0.04f, 0x898794);
            foreach (var y in new[] { 0.48f, 2.00f })
                DistrictBox(mesh, 3.751f, y, 1.15f, 0.11f, 0.28f, 0.25f, 0xf6cb8b);
            DistrictBox(mesh, 3.37f, 0.254f, 1.3f, 0.30f, 0.07f, 0.15f, 0xf1ad69);
            mesh.Bar(DistrictPoint(2.74f, 0.31f, 2.12f), DistrictPoint(2.74f, 0.09f, 2.24f), 0.055f, blueGlass);
            DistrictBox(mesh, 2.59f, 0.06f, 2.21f, 0.26f, 0.13f, 0.25f, 0x76a1a1);

            foreach (var x in new[] { -2.67f, 2.69f })
            {
                foreach (var y in new[] { 0.20f, 2.27f })
                {
                    DistrictWheel(mesh, x, y, 0.56f, 0.53f, 0.26f, rubber);
                    DistrictWheel(mesh, x, y - 0.035f, 0.56f, 0.33f, 0.09f, Palette.Hex(0x7f7486));
                    DistrictWheel(mesh, x, y - 0.058f, 0.56f, 0.18f, 0.055f, Palette.Hex(0xb7a4aa));
                }
                DistrictTireFender(mesh, x, 0.175f, 0.56f, teal);
            }

            DistrictBox(mesh, -1.90f, 1.49f, 3.87f, 0.85f, 0.54f, 0.11f, 0x726976);
            for (var rib = 0; rib < 5; rib++)
                DistrictBox(mesh, -1.85f + rib * 0.154f, 1.51f, 3.98f, 0.07f, 0.49f, 0.09f, 0xa19396);
            DistrictSignHousing(mesh, -0.18f, 1.41f, 3.99f, 0x253f54, 0x5c9e9c);
            DistrictAwning(mesh, -3.05f, 1.50f, 0.13f, 0.76f, 3.63f, 3.82f, 10, 0xba634e, 0xe2bb92, 0xb14e44, 0.13f);
            DistrictBox(mesh, -2.86f, 2.02f, 2.54f, 3.86f, 0.25f, 0.095f, 0xa68168);
            DistrictBox(mesh, -2.98f, 2.12f, 3.19f, 4.14f, 0.10f, 0.12f, 0xf9cd89);
            for (var i = 0; i < 7; i++)
                DistrictJar(mesh, -2.56f + i * 0.49f, 2.12f, 2.64f, 0.12f, 0.26f + 0.06f * (i % 3), i % 2 == 0 ? 0xbd9166 : 0xe2b986);
            DistrictBox(mesh, 1.20f, 0.22f, 2.13f, 0.32f, 0.09f, 0.67f, 0xe4c49c);
            for (var i = 0; i < 4; i++)
                DistrictBox(mesh, 1.25f, 0.199f, 2.27f + 0.12f * i, 0.20f - i % 2 * 0.045f, 0.034f, 0.04f, 0x826164);

            DistrictBox(mesh, -3.08f, 0.22f, 1.66f, 4.27f, 0.94f, 0.11f, 0xbba5a0);
            DistrictBox(mesh, -3.12f, 0.18f, 1.72f, 4.35f, 0.13f, 0.10f, 0x85848f);
            DistrictPot(mesh, -2.05f, 0.63f, 1.82f, 0.37f, 0.51f, 0x938791, 0xe4bb7d);
            var breadBowl = new Vector2(-0.96f, 0.64f);
            DistrictFrustum(mesh, breadBowl, 0.20f, 0.255f, 1.82f, 2.05f, 8, Palette.Hex(0xc48654));
            mesh.Prism(breadBowl, 0.259f, 2.02f, 2.09f, 8, Palette.Hex(0xe2ab6b));
            mesh.Prism(breadBowl, 0.201f, 2.083f, 2.105f, 8, Palette.Hex(0xeecf8f));
            DistrictBox(mesh, 0.35f, 0.41f, 1.82f, 0.68f, 0.46f, 0.16f, 0xb9895b);
            for (var i = 0; i < 3; i++)
                DistrictBun(mesh, 0.48f + i * 0.20f, 0.65f + i % 2 * 0.06f, 1.98f, 0.14f, 0xe0ad71);

            return new StorefrontModel(mesh, 5, DistrictPoint(-0.15f, 0.99f, 1.53f), DistrictPoint(-0.18f, 1.39f, 4.00f),
                DistrictPoint(-2.05f, 0.63f, 2.38f), DistrictPoint(breadBowl.x, breadBowl.y, 2.16f))
            {
                Lamps = new[] { DistrictPoint(-0.70f, 0.77f, 2.86f), DistrictPoint(3.55f, 0.19f, 1.37f) }
            };
        }

        static StorefrontModel Kaigan()
        {
            var mesh = new LowPoly();
            var frame = Palette.Hex(0x463341);
            var indigo = Palette.Hex(0x4b5182);
            DistrictWarehouse(mesh, 3.47f, 3.19f, 5.38f, 0x795059, 0x574e64);
            DistrictBox(mesh, -3.39f, 0.08f, 0f, 6.78f, 3.31f, 0.14f, 0x605467);
            DistrictBox(mesh, -2.96f, 1.00f, 0.14f, 5.92f, 2.33f, 0.06f, 0xa7765b);
            DistrictBox(mesh, -2.89f, 3.07f, 0.16f, 5.78f, 0.19f, 3.70f, 0xb9815e);
            foreach (var x in new[] { -3.07f, 2.81f })
            {
                mesh.Box(new Vector3(x, 0.97f, 0.14f), new Vector3(0.26f, 0.31f, 3.96f), frame);
                mesh.Box(new Vector3(x, 1.62f, 0.15f), new Vector3(0.22f, 1.61f, 3.74f), Palette.Hex(0x795363));
                mesh.Bar(DistrictPoint(x + 0.13f, 1.10f, 3.31f), DistrictPoint(x + 0.13f, 1.69f, 4.04f), 0.19f, frame);
            }
            mesh.Box(new Vector3(-3.21f, 1.01f, 3.79f), new Vector3(6.42f, 0.26f, 0.24f), frame);
            KaiganGable(mesh);
            DistrictSignHousing(mesh, 0f, 1.37f, 5.14f, 0x3c304d, 0x83627e);
            DistrictLantern(mesh, -2.81f, 0.82f, 2.79f, 3.89f, 0.31f, Palette.Hex(0xf6d0ac), 0xc45e59);

            // Noren curtains hang in separate folds, each with a little cream wave.
            DistrictBox(mesh, -2.55f, 2.07f, 3.75f, 5.10f, 0.19f, 0.21f, 0x694653);
            for (var i = 0; i < 4; i++)
            {
                var x = -2.49f + 1.26f * i;
                var hem = 3.09f + 0.045f * (i % 2);
                var fabric = new[]
                {
                    new Vector2(x + 0.04f, hem + 0.075f), new Vector2(x + 0.49f, hem),
                    new Vector2(x + 1.18f, hem + 0.029f), new Vector2(x + 1.20f, 3.79f), new Vector2(x, 3.79f)
                };
                DistrictProfile(mesh, fabric, 2.12f, 2.21f, indigo, Palette.Hex(i % 2 == 0 ? 0x4b4d7d : 0x515687));
                DistrictBox(mesh, x + 0.17f, 2.095f, hem + 0.09f, 0.082f, 0.055f, 0.52f, 0x626793);
                DistrictBox(mesh, x + 0.96f, 2.088f, hem + 0.10f, 0.082f, 0.06f, 0.51f, 0x393e68);
                for (var dot = 0; dot < 5; dot++)
                {
                    var h = hem + 0.20f + (dot == 2 ? 0.13f : dot % 2 * 0.073f);
                    DistrictBox(mesh, x + 0.31f + 0.13f * dot, 2.076f, h, 0.080f, 0.046f, 0.071f, 0xe4c6a2);
                }
            }
            DistrictBox(mesh, -2.50f, 2.82f, 2.49f, 5.0f, 0.34f, 0.10f, 0x805649);
            for (var i = 0; i < 7; i++)
            {
                var x = -2.21f + i * 0.69f;
                if (i % 3 == 0) DistrictJar(mesh, x, 2.96f, 2.59f, 0.12f, 0.36f, 0x71928b);
                else DistrictFrustum(mesh, new Vector2(x, 2.95f), 0.08f, 0.13f, 2.59f, 2.77f, 7, Palette.Hex(0xe0b38b));
            }
            DistrictBox(mesh, -2.52f, 0.56f, 0.14f, 5.26f, 1.02f, 1.45f, 0x9e6248);
            DistrictBox(mesh, -2.66f, 0.48f, 1.57f, 5.50f, 1.21f, 0.16f, 0xe4b784);
            DistrictBox(mesh, -2.63f, 0.45f, 1.51f, 5.45f, 0.13f, 0.09f, 0xb9835d);
            for (var i = 0; i < 16; i++)
                DistrictBox(mesh, -2.44f + i * 0.322f, 0.51f, 0.30f, 0.29f, 0.09f, 1.03f, i % 3 == 0 ? 0xaf795c : 0xc28b60);
            DistrictBox(mesh, -2.50f, 0.479f, 0.31f, 5.04f, 0.13f, 0.083f, 0x89594e);
            DistrictStool(mesh, -1.68f, 0.28f, indigo);
            DistrictStool(mesh, 1.52f, 0.28f, indigo);
            KaiganFishCase(mesh);
            DistrictPot(mesh, 2.26f, 1.11f, 1.73f, 0.215f, 0.24f, 0x594450, 0xba8871);
            mesh.Prism(new Vector2(2.26f, 1.11f), 0.225f, 1.93f, 1.98f, 10, Palette.Hex(0xb06054), false);
            mesh.Prism(new Vector2(-1.92f, 0.91f), 0.14f, 1.73f, 1.81f, 8, Palette.Hex(0x664854));
            mesh.Prism(new Vector2(-1.92f, 0.91f), 0.099f, 1.806f, 1.819f, 8, Palette.Hex(0x634047));
            foreach (var x in new[] { -1.52f, -1.45f })
                mesh.Bar(DistrictPoint(x, 0.73f, 1.76f), DistrictPoint(x + 0.16f, 1.28f, 1.76f), 0.032f, Palette.Hex(0xb96956));

            return new StorefrontModel(mesh, 5, DistrictPoint(-0.88f, 1.84f, 1.57f), DistrictPoint(0f, 1.35f, 5.14f),
                DistrictPoint(2.26f, 1.11f, 2.02f))
            {
                Lamps = new[]
                {
                    DistrictPoint(-0.54f, 1.48f, 2.81f), DistrictPoint(-2.81f, 0.46f, 3.10f),
                    DistrictPoint(0.68f, 0.50f, 2.29f)
                }
            };
        }

        static void KaiganGable(LowPoly mesh)
        {
            var shades = new[] { 0x514658, 0x625060, 0x564f62, 0x63576a, 0x4f475b };
            var gable = new[] { new Vector2(-3.22f, 3.89f), new Vector2(3.22f, 3.89f), new Vector2(0f, 5.14f) };
            DistrictProfile(mesh, gable, 0.99f, 1.20f, Palette.Hex(0x78505b), Palette.Hex(0x83606b));
            for (var row = 0; row < 9; row++)
            {
                var y = 0.92f + row * 0.26f;
                for (var col = 0; col < 12; col++)
                {
                    var x0 = -3.42f + col * 0.57f;
                    var x1 = x0 + 0.57f;
                    var z0 = 5.23f - Mathf.Abs(x0) * 0.395f;
                    var z1 = 5.23f - Mathf.Abs(x1) * 0.395f;
                    var tone = Palette.Hex(shades[(col * 3 + row * 2) % shades.Length]);
                    mesh.Quad(DistrictPoint(x0, y, z0), DistrictPoint(x1, y, z1), DistrictPoint(x1, y + 0.266f, z1), DistrictPoint(x0, y + 0.266f, z0), tone);
                    mesh.Bar(DistrictPoint(x0, y, z0 + 0.042f), DistrictPoint(x1, y, z1 + 0.042f), 0.058f, tone);
                }
            }
            var edge = Palette.Hex(0x665367);
            mesh.Bar(DistrictPoint(-3.43f, 0.87f, 3.90f), DistrictPoint(0f, 0.87f, 5.24f), 0.16f, edge);
            mesh.Bar(DistrictPoint(0f, 0.87f, 5.24f), DistrictPoint(3.43f, 0.87f, 3.90f), 0.16f, edge);
            mesh.Bar(DistrictPoint(0f, 0.89f, 5.26f), DistrictPoint(0f, 3.25f, 5.26f), 0.17f, edge);
        }

        static void KaiganFishCase(LowPoly mesh)
        {
            var cyan = Palette.Hex(0x7dbbc6);
            var dark = Palette.Hex(0x53818e);
            var glass = new Color(cyan.r, cyan.g, cyan.b, 0.10f);
            const float left = -0.44f, right = 1.65f;
            DistrictBox(mesh, left, 0.64f, 1.73f, right - left, 0.89f, 0.12f, 0x6299a1);
            DistrictBox(mesh, left + 0.06f, 0.72f, 1.85f, 1.97f, 0.77f, 0.07f, 0xabc8c0);
            for (var i = 0; i < 17; i++)
            {
                var x = left + 0.12f + i * 0.115f;
                var y = i % 3 == 0 ? 0.81f : 1.36f;
                mesh.Prism(new Vector2(x, y), 0.055f, 1.92f, 1.96f + 0.014f * (i % 2), 5, Palette.Hex(i % 3 == 0 ? 0xafd6cf : 0xcde6d7));
            }
            var fishes = new[] { 0xe39071, 0xba5668, 0xe7c9a8 };
            for (var fish = 0; fish < 3; fish++)
                for (var slice = 0; slice < 3; slice++)
                {
                    var x = -0.26f + fish * 0.64f + slice * 0.15f;
                    var y = 0.95f + slice * 0.057f;
                    DistrictBun(mesh, x + 0.13f, y + 0.105f, 1.92f, 0.158f, fishes[fish]);
                    mesh.Bar(DistrictPoint(x + 0.07f, y, 1.993f), DistrictPoint(x + 0.165f, y + 0.19f, 2.012f), 0.025f, Palette.Hex(0xf2bc9f));
                }
            mesh.Bar(DistrictPoint(left, 1.50f, 2.52f), DistrictPoint(right, 1.50f, 2.52f), 0.065f, cyan);
            mesh.Bar(DistrictPoint(left, 0.64f, 2.27f), DistrictPoint(right, 0.64f, 2.27f), 0.046f, cyan);
            foreach (var x in new[] { left, right })
            {
                mesh.Bar(DistrictPoint(x, 0.64f, 1.84f), DistrictPoint(x, 0.64f, 2.27f), 0.057f, dark);
                mesh.Bar(DistrictPoint(x, 1.50f, 1.84f), DistrictPoint(x, 1.50f, 2.52f), 0.052f, dark);
                mesh.Bar(DistrictPoint(x, 0.64f, 2.27f), DistrictPoint(x, 1.50f, 2.52f), 0.060f, cyan);
            }
            mesh.Quad(DistrictPoint(left, 0.649f, 1.845f), DistrictPoint(right, 0.649f, 1.845f),
                DistrictPoint(right, 0.649f, 2.265f), DistrictPoint(left, 0.649f, 2.265f), glass);
            DistrictSlope(mesh, left, right, 0.65f, 1.50f, 2.27f, 2.52f, glass);
            mesh.Bar(DistrictPoint(left + 0.14f, 1.43f, 2.475f), DistrictPoint(right - 0.13f, 1.43f, 2.475f), 0.068f, Palette.Hex(0xb9e8dc));
            mesh.Bar(DistrictPoint(0.13f, 0.92f, 2.352f), DistrictPoint(0.42f, 1.13f, 2.412f), 0.032f, Palette.Hex(0xb5dbd2));
        }

        static void DistrictWarehouse(LowPoly mesh, float halfWidth, float front, float height, int wall, int roof)
        {
            DistrictBox(mesh, -halfWidth, front, 0.08f, 2f * halfWidth, 4.95f - front, height - 0.12f, wall);
            var paint = Palette.Hex(wall);
            for (var slat = 0; slat < 18; slat++)
            {
                var h = 0.16f + slat * 0.262f;
                var shade = Color.Lerp(paint, Palette.Hex(0xa38d98), slat % 3 == 0 ? 0.16f : 0.08f);
                mesh.Box(new Vector3(-halfWidth + 0.012f, front - 0.036f, h), new Vector3(2f * halfWidth - 0.024f, 0.075f, 0.19f), shade);
            }
            DistrictBox(mesh, -halfWidth, front - 0.11f, height - 0.39f, 2f * halfWidth, 0.20f, 0.18f, roof);
            DistrictBox(mesh, -halfWidth, front - 0.08f, height - 0.19f, 2f * halfWidth, 5.02f - front, 0.22f, roof);
            var steel = Palette.Hex(roof);
            var strips = Mathf.FloorToInt(2f * halfWidth / 0.25f);
            for (var i = 0; i < strips; i++)
            {
                var x = -halfWidth + 0.12f + i * 0.25f;
                mesh.Bar(DistrictPoint(x, front - 0.08f, height + 0.04f), DistrictPoint(x, 4.94f, height + 0.04f), 0.071f,
                    Color.Lerp(steel, Palette.Hex(0x9d8d9f), i % 4 == 0 ? 0.27f : 0.12f));
            }
        }

        static void DistrictAwning(LowPoly mesh, float left, float right, float front, float back, float lip, float high, int stripes,
            int bright, int pale, int hem, float drop = 0.25f)
        {
            var panelWidth = (right - left) / stripes;
            for (var i = 0; i < stripes; i++)
            {
                var x = left + panelWidth * i;
                var cloth = Palette.Hex(i % 2 == 0 ? bright : pale);
                DistrictSlope(mesh, x, x + panelWidth, front, back, lip, high, cloth);
                var scallop = new[]
                {
                    new Vector2(x, lip - drop * 0.56f), new Vector2(x + panelWidth * 0.19f, lip - drop),
                    new Vector2(x + panelWidth * 0.81f, lip - drop), new Vector2(x + panelWidth, lip - drop * 0.56f),
                    new Vector2(x + panelWidth, lip + 0.007f), new Vector2(x, lip + 0.007f)
                };
                DistrictProfile(mesh, scallop, front - 0.017f, front + 0.043f, Palette.Hex(hem), cloth);
                mesh.Bar(DistrictPoint(x + 0.025f, front, lip + 0.017f), DistrictPoint(x + 0.025f, back, high + 0.017f), 0.045f,
                    Color.Lerp(cloth, Palette.Hex(hem), 0.42f));
            }
        }

        static void DistrictSignHousing(LowPoly mesh, float x, float y, float bottom, int body, int border)
        {
            DistrictBox(mesh, x - 1.58f, y, bottom - 0.075f, 3.16f, 0.28f, 2.15f, body);
            DistrictBox(mesh, x - 1.60f, y - 0.008f, bottom - 0.087f, 3.20f, 0.33f, 0.077f, border);
            DistrictBox(mesh, x - 1.60f, y - 0.008f, bottom + 2.035f, 3.20f, 0.33f, 0.078f, border);
            foreach (var offset in new[] { -1.18f, 1.18f })
            {
                DistrictBox(mesh, x + offset - 0.075f, y + 0.18f, bottom - 0.38f, 0.15f, 0.16f, 0.52f, border);
                mesh.Bar(DistrictPoint(x + offset, y + 0.24f, bottom + 0.58f),
                    DistrictPoint(x + offset, y + 0.70f, bottom - 0.30f), 0.09f, Palette.Hex(body));
            }
        }

        static void DistrictLantern(LowPoly mesh, float x, float y, float bottom, float hanger, float radius, Color paper, int trim)
        {
            var center = new Vector2(x, y);
            var edging = Palette.Hex(trim);
            const float height = 0.60f;
            mesh.Bar(DistrictPoint(x, y, bottom + height), DistrictPoint(x, y, hanger), 0.042f, edging);
            DistrictFrustum(mesh, center, radius * 0.63f, radius, bottom, bottom + 0.14f, 10, paper);
            mesh.Prism(center, radius, bottom + 0.14f, bottom + height - 0.14f, 10, paper, false);
            DistrictFrustum(mesh, center, radius, radius * 0.63f, bottom + height - 0.14f, bottom + height, 10, paper);
            var paperRib = Color.Lerp(paper, edging, 0.37f);
            for (var i = 0; i < 4; i++)
                mesh.Prism(center, radius * 1.017f, bottom + 0.16f + i * 0.092f, bottom + 0.19f + i * 0.092f, 10, paperRib, false);
            mesh.Prism(center, radius * 0.69f, bottom - 0.032f, bottom + 0.033f, 10, edging, false);
            mesh.Prism(center, radius * 0.72f, bottom + height - 0.02f, bottom + height + 0.052f, 10, edging);
            mesh.Bar(DistrictPoint(x, y, bottom - 0.02f), DistrictPoint(x + 0.02f, y, bottom - 0.16f), 0.038f, edging);
        }

        static void DistrictJar(LowPoly mesh, float x, float y, float bottom, float radius, float height, int body)
        {
            var p = new Vector2(x, y);
            var paint = Palette.Hex(body);
            mesh.Prism(p, radius, bottom, bottom + height - 0.09f, 8, paint);
            DistrictFrustum(mesh, p, radius, radius * 0.76f, bottom + height - 0.09f, bottom + height,
                8, paint);
            mesh.Prism(p, radius * 0.86f, bottom + height - 0.025f, bottom + height + 0.045f, 8, Palette.Hex(0xd2a171));
            DistrictBox(mesh, x - radius * 0.42f, y - radius, bottom + height * 0.26f, radius * 0.84f, 0.045f, height * 0.36f, 0xe3bc8d);
        }

        static void DistrictBun(LowPoly mesh, float x, float y, float h, float radius, int tone)
        {
            var p = new Vector2(x, y);
            var color = Palette.Hex(tone);
            DistrictFrustum(mesh, p, radius * 0.83f, radius, h, h + radius * 0.30f, 8, color);
            DistrictFrustum(mesh, p, radius, radius * 0.58f, h + radius * 0.30f, h + radius * 0.72f, 8, color);
        }

        static void DistrictStool(LowPoly mesh, float x, float y, Color seat)
        {
            var leg = Palette.Hex(0x6d4c50);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 2f * Mathf.PI / 3f;
                var dx = Mathf.Cos(a);
                var dy = Mathf.Sin(a);
                mesh.Bar(DistrictPoint(x + dx * 0.22f, y + dy * 0.20f, 0.13f),
                    DistrictPoint(x + dx * 0.12f, y + dy * 0.11f, 0.73f), 0.087f, leg);
            }
            mesh.Prism(new Vector2(x, y), 0.25f, 0.68f, 0.80f, 8, seat);
        }

        static void DistrictPlant(LowPoly mesh, float x, float y)
        {
            var p = new Vector2(x, y);
            DistrictFrustum(mesh, p, 0.22f, 0.31f, 0.14f, 0.58f, 8, Palette.Hex(0xa66c57));
            mesh.Prism(p, 0.324f, 0.55f, 0.64f, 8, Palette.Hex(0xc08b66));
            var leaves = new[] { 0x688368, 0x89995e, 0xa2a76e, 0x587966 };
            for (var i = 0; i < leaves.Length; i++)
            {
                var angle = i * Mathf.PI * 0.5f + 0.6f;
                var tip = p + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 0.235f;
                mesh.Bar(DistrictPoint(p.x, p.y, 0.61f), DistrictPoint(tip.x, tip.y, 0.96f + i % 2 * 0.13f), 0.06f, Palette.Hex(0x597362));
                DistrictFrustum(mesh, tip, 0.08f, 0.15f, 0.77f, 0.91f, 5, Palette.Hex(leaves[i]));
                mesh.Cone(tip, 0.15f, 0.91f, 1.13f + i % 2 * 0.13f, 5, Palette.Hex(leaves[i]));
            }
        }

        static void DistrictPot(LowPoly mesh, float x, float y, float h, float radius, float depth, int body, int soup)
        {
            var p = new Vector2(x, y);
            var color = Palette.Hex(body);
            DistrictFrustum(mesh, p, radius * 0.78f, radius, h, h + 0.11f, 10, color);
            mesh.Prism(p, radius, h + 0.11f, h + depth, 10, color, false);
            mesh.Prism(p, radius * 0.85f, h + depth - 0.045f, h + depth - 0.022f, 10, Palette.Hex(soup));
            mesh.Prism(p, radius * 1.04f, h + depth - 0.025f, h + depth + 0.025f, 10, Color.Lerp(color, Palette.Hex(0xffd0ac), 0.24f), false);
            foreach (var side in new[] { -1f, 1f })
            {
                var from = x + side * radius * 0.9f;
                var reach = x + side * (radius + 0.13f);
                mesh.Bar(DistrictPoint(from, y - 0.10f, h + depth * 0.68f), DistrictPoint(reach, y - 0.10f, h + depth * 0.68f), 0.053f, color);
                mesh.Bar(DistrictPoint(from, y + 0.10f, h + depth * 0.68f), DistrictPoint(reach, y + 0.10f, h + depth * 0.68f), 0.053f, color);
                mesh.Bar(DistrictPoint(reach, y - 0.12f, h + depth * 0.68f), DistrictPoint(reach, y + 0.12f, h + depth * 0.68f), 0.062f, color);
            }
        }

        static void DistrictTireFender(LowPoly mesh, float x, float y, float h, Color paint)
        {
            var last = DistrictPoint(x + 0.60f, y, h);
            for (var i = 1; i <= 8; i++)
            {
                var a = Mathf.PI * i / 8f;
                var next = DistrictPoint(x + 0.60f * Mathf.Cos(a), y, h + 0.60f * Mathf.Sin(a));
                mesh.Bar(last, next, 0.118f, paint);
                last = next;
            }
        }

        static void DistrictWheel(LowPoly mesh, float x, float y, float h, float radius, float width, Color color,
            float innerRadius = 0f, bool spokes = false)
        {
            const int segments = 12;
            var center = DistrictPoint(x, y, h);
            var back = new Vector3(0f, width, 0f);
            for (var i = 0; i < segments; i++)
            {
                var a0 = 2f * Mathf.PI * i / segments;
                var a1 = 2f * Mathf.PI * (i + 1) / segments;
                var a = DistrictPoint(x + radius * Mathf.Cos(a0), y, h + radius * Mathf.Sin(a0));
                var b = DistrictPoint(x + radius * Mathf.Cos(a1), y, h + radius * Mathf.Sin(a1));
                mesh.Quad(a, a + back, b + back, b, color);
                if (innerRadius > 0f)
                {
                    var innerA = Vector3.Lerp(center, a, innerRadius);
                    var innerB = Vector3.Lerp(center, b, innerRadius);
                    mesh.Quad(innerA, a, b, innerB, color);
                    mesh.Quad(innerA + back, innerB + back, b + back, a + back, color);
                    mesh.Quad(innerB, innerB + back, innerA + back, innerA, color);
                    if (spokes && i % 2 == 0) mesh.Bar(center, a, 0.041f, color);
                }
                else
                {
                    mesh.Tri(center, a, b, color);
                    mesh.Tri(center + back, b + back, a + back, color);
                }
            }
        }

        static void DistrictFrustum(LowPoly mesh, Vector2 center, float lower, float upper, float h0, float h1, int sides, Color color)
        {
            for (var i = 0; i < sides; i++)
            {
                var a0 = (i + 0.5f) * 2f * Mathf.PI / sides;
                var a1 = (i + 1.5f) * 2f * Mathf.PI / sides;
                var p = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                var q = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                var a = center + p * lower;
                var b = center + q * lower;
                var c = center + q * upper;
                var d = center + p * upper;
                var topC = DistrictPoint(c.x, c.y, h1);
                var topD = DistrictPoint(d.x, d.y, h1);
                mesh.Quad(DistrictPoint(a.x, a.y, h0), DistrictPoint(b.x, b.y, h0), topC, topD, color);
                mesh.Tri(DistrictPoint(center.x, center.y, h1), topD, topC, color);
            }
        }

        // A convex front outline extruded north, with a different color for the street side.
        static void DistrictProfile(LowPoly mesh, Vector2[] outline, float y0, float y1, Color side, Color front)
        {
            var first = outline[0];
            var south = DistrictPoint(first.x, y0, first.y);
            var north = DistrictPoint(first.x, y1, first.y);
            for (var i = 1; i < outline.Length - 1; i++)
            {
                var a = outline[i];
                var b = outline[i + 1];
                mesh.Tri(south, DistrictPoint(a.x, y0, a.y), DistrictPoint(b.x, y0, b.y), front);
                mesh.Tri(north, DistrictPoint(b.x, y1, b.y), DistrictPoint(a.x, y1, a.y), side);
            }
            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                mesh.Quad(DistrictPoint(a.x, y0, a.y), DistrictPoint(a.x, y1, a.y),
                    DistrictPoint(b.x, y1, b.y), DistrictPoint(b.x, y0, b.y), side);
            }
        }

        static void DistrictSlope(LowPoly mesh, float x0, float x1, float y0, float y1, float h0, float h1, Color color) =>
            mesh.Quad(DistrictPoint(x0, y0, h0), DistrictPoint(x1, y0, h0), DistrictPoint(x1, y1, h1), DistrictPoint(x0, y1, h1), color);

        static void DistrictBox(LowPoly mesh, float x, float y, float h, float w, float d, float height, int color) =>
            mesh.Box(new Vector3(x, y, h), new Vector3(w, d, height), Palette.Hex(color));

        static Vector3 DistrictPoint(float x, float y, float height) => new Vector3(x, y, -height);
    }
}

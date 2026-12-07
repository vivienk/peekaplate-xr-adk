using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The 3D pixel-art world's conventions. The street is the XY plane (x east, y north) and up is −z, so the
    /// market's 2D logic keeps its coordinates. Upright sprite art uses <see cref="Stand"/>. A sprite point (x, y)
    /// whose feet are at row <c>baseY</c> stands at <see cref="Lift"/>(x, y), with height y − baseY above the street.
    /// </summary>
    public static class WorldLook
    {
        public static readonly Quaternion Stand = Quaternion.Euler(-90f, 0f, 0f);
        /// <summary>People and small effects lean back a little toward the camera so their pixels read at full size.</summary>
        public static readonly Quaternion Billboard = Quaternion.Euler(-66f, 0f, 0f);

        /// <summary>The layer of everything lying flat on the street; the wet-street mirror leaves it out.</summary>
        public const int FlatLayer = 29;

        public static Material Lit, Ground, Blocks, Props, Bodies, Storefront, RoofCards, People, Player, Puddle, Glow, GlowCut, Soft, Rain, Present;
        public static Sprite LampHalo { get; private set; }

        public static void Load()
        {
            if (Lit != null) return;
            Lit = Resources.Load<Material>("Market/Materials/PixelLit");
            Glow = Resources.Load<Material>("Market/Materials/PixelGlow");
            GlowCut = new Material(Glow) { name = "PixelGlowCut" };
            GlowCut.SetFloat("_Cut", 2f);
            Soft = Resources.Load<Material>("Market/Materials/PixelAlpha");
            Rain = new Material(Soft) { name = "PixelRain" };
            Rain.SetFloat("_NearFade", 2.8f);
            LampHalo = MakeLampHalo();
            Present = new Material(Resources.Load<Material>("Market/Materials/PixelPresent"));
            // A limited palette: a few levels per channel, ordered-dithered between them.
            Present.SetFloat("_Levels", 14f);
            Present.SetFloat("_Dither", 0.15f);
            Present.SetFloat("_Saturation", 1.1f);
            Ground = new Material(Resources.Load<Material>("Market/Materials/PixelGround")) { name = "PixelGround" };
            Ground.SetFloat("_Emissive", 0.15f);
            Ground.SetFloat("_Wrap", 0.1f);
            // Puddles are standing water: a near-perfect mirror of what is above them.
            Puddle = new Material(Ground) { name = "PixelPuddle" };
            Puddle.SetFloat("_WetBoost", 1.55f);
            Blocks = new Material(Lit) { name = "PixelBlocks" };
            Blocks.SetFloat("_Emissive", 0.9f);
            Blocks.SetFloat("_Wrap", 0.25f);
            Blocks.SetFloat("_Cut", 1f);
            Blocks.SetFloat("_MeshNormals", 1f);
            // Rooftop pieces drop out of the cutaway; prop bodies on the street never do.
            Props = new Material(Blocks) { name = "PixelRoofProps", mainTexture = Texture2D.whiteTexture };
            Props.SetFloat("_Cut", 2f);
            Bodies = new Material(Blocks) { name = "PixelBodies", mainTexture = Texture2D.whiteTexture };
            Bodies.SetFloat("_Cut", 0f);
            Storefront = new Material(Bodies) { name = "PixelStorefront", mainTexture = StorefrontGrain() };
            Storefront.SetFloat("_SurfaceGrain", 1f);
            Storefront.SetFloat("_Wrap", 0.38f);
            RoofCards = new Material(Lit) { name = "PixelRoofCards" };
            RoofCards.SetFloat("_Cut", 2f);
            People = new Material(Lit) { name = "PixelPeople" };
            People.SetFloat("_ViewPush", 0.6f);
            // The player draws in front of walkers they brush past.
            Player = new Material(Lit) { name = "PixelPlayer" };
            Player.SetFloat("_ViewPush", 1.0f);
        }

        static Texture2D StorefrontGrain()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "Storefront pixel grain", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat
            };
            var random = new System.Random(35);
            var pix = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var streak = ((x * 53 + y / 3 * 37) & 15) == 0 ? 22 : 0;
                    var tone = (byte)(252 - random.Next(5) * 5 - streak);
                    pix[y * size + x] = new Color32(tone, tone, tone, 255);
                }
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return tex;
        }

        static Sprite MakeLampHalo()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Lamp falloff", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pix = new Color32[size * size];
            var middle = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(middle, new Vector2(x, y)) / (size * 0.49f);
                    var falloff = Mathf.Clamp01(1f - d);
                    var alpha = (byte)Mathf.RoundToInt(255f * falloff * falloff * falloff);
                    pix[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Sorting bands that stand up; the street's own layers (ground, decals, reflections, charms) lie flat.</summary>
        public static bool Standing(int order) => order >= Order.World - 100;

        public static Vector3 Lift(Vector2 p, float baseY) => new Vector3(p.x, baseY, -(p.y - baseY));

        /// <summary>Gives a world sprite the lit 3D material (or the 3D glow for additive ones) and stands it up when its band stands.</summary>
        public static void Dress(SpriteRenderer sr, bool stand)
        {
            if (sr == null) return;
            var m = sr.sharedMaterial;
            if (m != null && (m.name.Contains("Additive") || m == Glow)) sr.sharedMaterial = Glow;
            else if (m == null || m.shader.name == "Sprites/Default") sr.sharedMaterial = Lit;
            if (stand) sr.transform.rotation = Stand;
        }
    }
}

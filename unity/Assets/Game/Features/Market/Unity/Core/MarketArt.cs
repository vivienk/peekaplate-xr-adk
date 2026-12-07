using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>Loads the package's art, fonts and sounds from Resources and cuts sprite sheets into frames.</summary>
    public sealed class MarketArt
    {
        const string Root = "Market/";
        readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();
        readonly Dictionary<string, Sprite> ui = new Dictionary<string, Sprite>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public TMP_FontAsset Display { get; }
        public TMP_FontAsset Body { get; }
        public Material DisplayOutline { get; }
        public Material BodyOutline { get; }
        public Material Additive { get; }

        public MarketArt()
        {
            // The receipt look's faces, falling back to the package's Jersey faces.
            Display = Resources.Load<TMP_FontAsset>(Root + "Fonts/HandjetPrint-Bold SDF") ?? Resources.Load<TMP_FontAsset>(Root + "Fonts/Jersey10 SDF");
            Body = Resources.Load<TMP_FontAsset>(Root + "Fonts/VT323Receipt-Regular SDF") ?? Resources.Load<TMP_FontAsset>(Root + "Fonts/Jersey20 SDF");
            DisplayOutline = Resources.Load<Material>(Root + "Fonts/HandjetPrint-Bold SDF Outline") ?? Resources.Load<Material>(Root + "Fonts/Jersey10 SDF Outline");
            BodyOutline = Resources.Load<Material>(Root + "Fonts/VT323Receipt-Regular SDF Outline") ?? Resources.Load<Material>(Root + "Fonts/Jersey20 SDF Outline");
            Additive = Resources.Load<Material>(Root + "Materials/SpriteAdditive");
        }

        public Texture2D Texture(string path) => Resources.Load<Texture2D>(Root + path);

        /// <summary>A UI part or icon by its path under <c>ui/</c>, e.g. <c>panels/panel_cloth</c> or <c>icons/icon_heart</c>.</summary>
        public Sprite Ui(string path)
        {
            if (ui.TryGetValue(path, out var s)) return s;
            // The receipt look's parts first (Assets/UI/Resources/Art), then the package's.
            s = Resources.Load<Sprite>("Art/" + path) ?? Resources.Load<Sprite>(Root + "ui/" + path);
            if (s == null) Debug.LogWarning("Missing UI sprite " + path);
            ui[path] = s;
            return s;
        }

        public Sprite Icon(string name) => Ui("icons/icon_" + name);

        /// <summary>Loads a package-relative image path such as <c>assets/food/dish-r1-1.png</c> as a UI sprite.</summary>
        public Sprite PackageImage(string packagePath)
        {
            if (string.IsNullOrEmpty(packagePath)) return null;
            var p = packagePath.Replace("assets/", "").Replace(".png", "");
            if (p.StartsWith("ui/")) return Ui(p.Substring(3));
            return Frames(p, 0, 0, 0.5f, 0.5f)[0];
        }

        /// <summary>Cuts a sheet into frames of w×h (0 = whole texture), reading rows top to bottom. Pivot is normalised.</summary>
        public Sprite[] Frames(string path, int w, int h, float pivotX = 0.5f, float pivotY = 0f)
        {
            var key = path + "|" + w + "x" + h + "|" + pivotX + "," + pivotY;
            if (sheets.TryGetValue(key, out var cached)) return cached;
            var tex = Texture(path);
            if (tex == null)
            {
                Debug.LogWarning("Missing texture " + path);
                return sheets[key] = new Sprite[1];
            }
            if (w <= 0) w = tex.width;
            if (h <= 0) h = tex.height;
            var cols = tex.width / w;
            var rows = tex.height / h;
            var list = new Sprite[cols * rows];
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var rect = new Rect(c * w, tex.height - (r + 1) * h, w, h);
                    var sp = Sprite.Create(tex, rect, new Vector2(pivotX, pivotY), 16f, 0, SpriteMeshType.FullRect);
                    sp.name = path + "_" + (r * cols + c);
                    list[r * cols + c] = sp;
                }
            return sheets[key] = list;
        }

        public Sprite Single(string path, float pivotX = 0.5f, float pivotY = 0f) => Frames(path, 0, 0, pivotX, pivotY)[0];

        public AudioClip Clip(string id)
        {
            if (clips.TryGetValue(id, out var c)) return c;
            c = Resources.Load<AudioClip>(Root + "audio/" + id);
            clips[id] = c;
            return c;
        }

        public string Json(string name) => Resources.Load<TextAsset>(Root + "data/" + name).text;
    }

    /// <summary>The UI's named colours (GDD, Colours).</summary>
    public static class Palette
    {
        public static readonly Color Cream = Hex(0xe7e5f0);
        public static readonly Color CreamHi = Hex(0xfbfaff);
        public static readonly Color CreamShade = Hex(0xc8c6da);
        public static readonly Color Ink = Hex(0x1c1830);
        public static readonly Color InkSoft = Hex(0x4b4666);
        public static readonly Color Shadow = Hex(0x0b0918);
        public static readonly Color Wood = Hex(0x2c2842);
        /// <summary>The creator's orange (#F89537), in place of every red UI element: hearts, chili, primary buttons, the ramen dye.</summary>
        public static readonly Color Red = Hex(0xf89537);
        public static readonly Color Orange = Red;
        /// <summary>Orange-deep: text that was red on cream (SAMPLE tag, Restart market, the code error).</summary>
        public static readonly Color OrangeDeep = Hex(0x8a420c);
        public static readonly Color CardDim = Hex(0x8e8aa8);
        public static readonly Color Lacquer = Hex(0x8a3a1e);
        public static readonly Color EmberDye = Hex(0xa8460e);
        public static readonly Color Harbour = Hex(0x2a4a7a);
        public static readonly Color Indigo = Hex(0x1f2453);
        public static readonly Color Plum = Hex(0x8e3a6e);
        public static readonly Color Teal = Hex(0x1f6f7a);
        /// <summary>The highlighter pink of focus and choice (it took over the old gold's role).</summary>
        public static readonly Color Gold = Hex(0xff5fc4);
        /// <summary>Lamp gold of the street's lights and the walk ring (kept when the UI's accent changes).</summary>
        public static readonly Color Lamp = Hex(0xffd56b);
        public static readonly Color Night = Hex(0x070614);
        public static readonly Color Navy = Hex(0x13112e);
        public static readonly Color Cyan = Hex(0x2ee6ff);
        public static readonly Color Magenta = Hex(0xff3fb4);
        public static readonly Color Yellow = Hex(0xf5c518);
        public static readonly Color FoundGreen = Hex(0x1f6f3a);
        public static readonly Color Disabled = Hex(0x6b6886);
        public static readonly Color HoloText = Hex(0xe9fbff);
        public static readonly Color HoloFill = Hex(0x1b1842);
        public static readonly Color EmptyHeart = Hex(0xa6a3bf);

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Color Parse(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static readonly string[] Dyes = { "red", "plum", "teal", "lacquer", "ember", "harbour", "indigo" };

        /// <summary>The restaurant's dye flap by market order (r1 orange, file <c>flap_red</c>), cream for anything else.</summary>
        public static string DyeName(int restaurantIndex) => restaurantIndex >= 0 && restaurantIndex < Dyes.Length ? Dyes[restaurantIndex] : "cream";

        public static Color DyeColor(int restaurantIndex)
        {
            switch (restaurantIndex)
            {
                case 0: return Red;
                case 1: return Plum;
                case 2: return Teal;
                case 3: return Lacquer;
                case 4: return EmberDye;
                case 5: return Harbour;
                case 6: return Indigo;
                default: return Cream;
            }
        }

        /// <summary>Text and icons on a dye flap: ink on the orange and cream flaps, cream on the dark dyes.</summary>
        public static Color OnDye(string dye) => dye == "red" || dye == "cream" ? Ink : Cream;
    }
}

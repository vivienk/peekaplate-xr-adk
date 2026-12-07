using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Market.Unity
{
    /// <summary>Builds the market street from <c>market-map.json</c> and the package art, and owns its ambient life.</summary>
    public sealed partial class MarketWorld : MonoBehaviour
    {
        public readonly List<Interactable> Interactables = new List<Interactable>();
        public readonly List<CatNpc> Cats = new List<CatNpc>();
        public readonly List<Walker> Walkers = new List<Walker>();
        public readonly Dictionary<string, StreetPerson> People = new Dictionary<string, StreetPerson>();
        public readonly Dictionary<string, HoloAd> Ads = new Dictionary<string, HoloAd>();
        public readonly List<SecretPuddle> Puddles = new List<SecretPuddle>();
        public readonly Dictionary<string, Vector2> RestaurantSound = new Dictionary<string, Vector2>();
        public readonly List<Transform> FloatingLanterns = new List<Transform>();
        public CollisionWorld Collision { get; private set; }
        public PathFinder Paths { get; private set; }
        public PlayerView Player { get; private set; }
        public Texture2D MapTexture { get; private set; }
        public Transform FxRoot { get; private set; }
        public MarketLayout Layout => layout;
        public string District => layout.District;
        /// <summary>World point the served order holograms float above (the Order Portal's hologram anchor).</summary>
        public Vector3 HologramAnchor { get; private set; }
        /// <summary>The district's positional kitchen loops: clip, position, volume (dB).</summary>
        public readonly List<(string clip, Vector2 pos, float db)> Kitchens = new List<(string, Vector2, float)>();

        MarketArt art;
        MarketLayout layout;
        MarketCatalog catalog;
        MarketClock clock;
        MarketAudio sound;
        readonly List<Rect> propBoxes = new List<Rect>();
        readonly List<(Vector2 pos, int glint)> glintSources = new List<(Vector2, int)>();
        Transform root;
        bool phone;

        static readonly Color LanternRed = Palette.Hex(0xff4a3a);
        static readonly Color Amber = Palette.Hex(0xffb347);
        static readonly Color NeonMagenta = Palette.Hex(0xff3fb4);
        static readonly Color NeonCyan = Palette.Hex(0x2ee6ff);
        static readonly Color NeonViolet = Palette.Hex(0xa46bff);
        static readonly Color Pink = Palette.Hex(0xff6ad5);
        static readonly Color Ember = Palette.Hex(0xff7a2a);
        static readonly Color SteamCyan = Palette.Hex(0x9ff6ff);
        static readonly Color SteamMagenta = Palette.Hex(0xff9be0);
        static readonly Color LampGold = Palette.Hex(0xffd56b);

        public void Build(MarketArt a, MarketLayout l, MarketCatalog c, MarketClock clk, MarketAudio au, bool phone)
        {
            art = a;
            layout = l;
            catalog = c;
            clock = clk;
            sound = au;
            this.phone = phone;
            root = transform;
            Collision = new CollisionWorld(layout);
            FxRoot = new GameObject("Fx").transform;
            FxRoot.SetParent(root, false);

            Player = new GameObject("Player").AddComponent<PlayerView>();
            Player.transform.SetParent(root, false);
            Player.Init(art, sound, Collision);

            Lights = gameObject.AddComponent<WorldLights>();
            Lights.Init(clock, layout.District);
            foreach (var o in layout.Objects) Place(o);
            MirrorLightsInPuddles();
            foreach (var kv in layout.WalkerPaths) AddWalker(kv.Key, kv.Value);
            Paths = new PathFinder(layout, propBoxes);
            BuildGround(phone);
            BuildBlocks();
            BuildRoofs();
            BuildMapTexture();
            DressSprites();

            var rain = new GameObject("Rain").AddComponent<RainFx>();
            rain.transform.SetParent(root, false);
            rain.Init(art, FindAnyObjectByType<CameraRig>(), clock, IsStreet, phone);
        }

        public WorldLights Lights { get; private set; }

        /// <summary>The row the thing being placed stands on: its canvas points lift from here (see <see cref="WorldLook"/>).</summary>
        float standBase;

        /// <summary>Gives every world sprite the 3D look's material (standing ones were turned when made).</summary>
        void DressSprites()
        {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sharedMaterial == WorldLook.Ground || sr.sharedMaterial == WorldLook.Soft || sr.sharedMaterial == WorldLook.Glow) continue;
                WorldLook.Dress(sr, false);
            }
        }

        public bool IsStreet(Vector2 p) => !layout.IsSolidCell(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        public void PresentActors(CameraRig rig)
        {
            Player.Present(rig);
            foreach (var walker in Walkers) walker.Present(rig);
            foreach (var cat in Cats) cat.Sr.transform.rotation = rig.Billboard;
            foreach (var person in People.Values) person.Sr.transform.rotation = rig.Billboard;
            PresentGate(rig);
        }

        SpriteRenderer gateTop;
        Rect gateUnder;
        float gateAlpha = 1f;

        /// <summary>The gate's beams are see-through (the player is under or behind them): a click goes through to what is beyond.</summary>
        public bool GateFaded => gateTop != null && gateAlpha < 0.9f;

        void PresentGate(CameraRig rig)
        {
            if (gateTop == null) return;
            var under = gateUnder.Contains(Player.Feet + new Vector2(0, 0.5f));
            var eye = rig.Cam.transform.position;
            var chest = new Vector3(Player.Feet.x, Player.Feet.y, -0.85f);
            var gate = gateTop.transform.position;
            var ray = chest - eye;
            var through = Mathf.Abs(ray.y) > 0.001f ? (gate.y - eye.y) / ray.y : -1f;
            var crossing = eye + ray * through;
            var hidingPlayer = through > 0f && through < 1f && Mathf.Abs(crossing.x - gate.x) < 3f && crossing.z < -2.55f && crossing.z > -5.9f;
            var alpha = hidingPlayer ? 0.18f : under ? 0.60f : 1f;
            gateAlpha = Mathf.MoveTowards(gateAlpha, alpha, Time.unscaledDeltaTime * 6f);
            gateTop.color = new Color(1, 1, 1, gateAlpha);
        }

        public void ResetWorld()
        {
            foreach (var cat in Cats) cat.ResetState();
            foreach (var w in Walkers) w.ResetState();
            foreach (var p in Puddles) p.ResetState();
            foreach (var person in People.Values) person.Talking = false;
        }

        // ---------- helpers ----------

        SpriteRenderer Sprite(string name, Transform parent, Sprite s, Vector2 pos, int order = Order.World)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (WorldLook.Standing(order))
            {
                // Layers of one storefront (back, chef, front, sign) stand a hair apart, front-most nearest the camera.
                var nudge = order >= 0 && order < 10 ? 0.04f + order * 0.03f : 0.04f;
                go.transform.position = WorldLook.Lift(pos, standBase) + new Vector3(0, -nudge, 0);
                WorldLook.Dress(sr, true);
            }
            else
            {
                go.transform.position = new Vector3(pos.x, pos.y, order == Order.Ground ? 0f : -0.01f);
                go.layer = WorldLook.FlatLayer;
                sr.sharedMaterial = order == Order.Ground ? WorldLook.Ground : WorldLook.Lit;
            }
            return sr;
        }

        /// <summary>A canvas point of the thing being placed, lifted into 3D and just in front of its card.</summary>
        Vector3 Up(Vector2 p) => WorldLook.Lift(p, standBase) + new Vector3(0, -0.15f, 0);

        static Rect CanvasRect(Vector2 pivot, float pivotPx, float x, float y, float w, float h) =>
            new Rect(pivot.x + (x - pivotPx) / 16f, pivot.y + y / 16f, w / 16f, h / 16f);

        static Vector2 CanvasPoint(Vector2 pivot, float pivotPx, float x, float y) =>
            new Vector2(pivot.x + (x - pivotPx) / 16f, pivot.y + y / 16f);

        void Solid(Rect r)
        {
            Collision.AddStatic(r);
            propBoxes.Add(r);
        }

        /// <summary>A light: a halo card where the lamp hangs and a point light that pools its colour on the street and walls.</summary>
        Glow Light(Transform parent, Vector2 pos, Color c, float alpha, float scale, SpriteAnim link = null, int order = Order.Glow)
        {
            var at = WorldLook.Lift(pos, standBase) + new Vector3(0, -0.12f, 0);
            Lights.Add(at + new Vector3(0, -0.45f, 0), c, 2.6f + scale * 2.2f, 0.7f + alpha * 2.2f, link);
            return Glow.Create(parent, art, clock, at, c, alpha, scale, order, link);
        }

        readonly List<(Vector2 pos, Color color)> lightSpots = new List<(Vector2, Color)>();
        readonly List<(Vector2 centre, Vector2 size)> puddleSpots = new List<(Vector2, Vector2)>();

        /// <summary>Each puddle mirrors the nearest neon or lamp as a soft tinted glow inside its water.</summary>
        void MirrorLightsInPuddles()
        {
            foreach (var (centre, size) in puddleSpots)
            {
                var best = -1;
                var bestD = 7f * 7f;
                for (var i = 0; i < lightSpots.Count; i++)
                {
                    var d = (lightSpots[i].pos - centre).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (best < 0) continue;
                var g = Glow.Create(root, art, clock, centre, lightSpots[best].color, 0.32f, 1f, Order.Decal + 1);
                g.SetStretch(size.x * 16f / 64f * 0.8f, size.y * 16f / 64f * 0.7f);
            }
        }

        void Reflect(Transform parent, Vector2 top, Color c, float stretch = 1f, float alpha = 0.35f)
        {
            lightSpots.Add((top, c));
            var g = Glow.Create(parent, art, clock, new Vector2(Mathf.Round(top.x * 16) / 16, top.y), c, alpha, 1f, Order.Reflection, null,
                "world/fx/glow-reflection", 1f, true);
            g.SetStretch(1f, stretch);
            // A soft pool of the same light on the wet cobbles under the streak, for the look's coloured street.
            var pool = Glow.Create(parent, art, clock, top + new Vector2(0, -0.9f * stretch), c, alpha * 0.45f, 1f, Order.Reflection - 1);
            pool.SetStretch(1.5f, 0.75f * stretch);
        }

        // ---------- placement ----------

        void Place(LayoutObject o)
        {
            standBase = o.Pivot.y;
            var before = Interactables.Count;
            PlaceKind(o);
            for (var i = before; i < Interactables.Count; i++)
            {
                var it = Interactables[i];
                if (float.IsNaN(it.Base)) it.Base = o.Pivot.y;
                if (!it.Ellipse) it.Zone = Reach(it);
            }
        }

        /// <summary>
        /// In the 3D street a player stops beside or just past a thing as often as square in front of it, so its focus
        /// zone reaches around its sides (and, for things standing free, a little way behind them).
        /// </summary>
        static Rect Reach(Interactable it)
        {
            var z = it.Zone;
            var shop = it.Kind == InteractKind.Restaurant;
            var xMin = Mathf.Min(z.xMin, it.Hit.xMin) - 0.4f;
            var xMax = Mathf.Max(z.xMax, it.Hit.xMax) + 0.4f;
            var yMax = shop ? z.yMax : Mathf.Max(z.yMax, it.Base + 0.9f);
            return Rect.MinMaxRect(xMin, z.yMin - (shop ? 0.75f : 0.3f), xMax, yMax);
        }

        void PlaceKind(LayoutObject o)
        {
            switch (o.Kind)
            {
                case "restaurant": PlaceRestaurant(o); break;
                case "kiosk": PlaceKiosk(o); break;
                case "gate": PlaceGate(o); break;
                case "find-cat": PlaceCat(o); break;
                case "find-puddle": PlacePuddle(o, true); break;
                case "decor-puddle": PlacePuddle(o, false); break;
                case "find-person": PlacePerson(o); break;
                case "find-holo": PlaceHolo(o); break;
                case "bench": PlaceBench(o); break;
                case "vending": PlaceVending(o); break;
                case "decor": PlaceDecor(o); break;
                case "wall-sign": PlaceNeon(o); break;
                case "overhead": PlaceOverhead(o); break;
                case "order-portal": PlacePortal(o); break;
                case "signpost": PlaceSignpost(o); break;
                case "find-wish": PlaceWishBoard(o); break;
                case "find-bottle": PlaceBottle(o); break;
                case "fx-fog": PlaceFog(o); break;
            }
        }

        /// <summary>Interaction dimensions from the layout fixtures, in original tile pixels.</summary>
        sealed class Storefront
        {
            public float HalfW, ChefTime;
            public Rect Zone;
            public Rect? Collider;
        }

        static Storefront SpecFor(string kind)
        {
            switch (kind)
            {
                case "ramen": return new Storefront { HalfW = 56, ChefTime = 0.18f, Zone = new Rect(24, -20, 64, 20) };
                case "cafe": return new Storefront { HalfW = 64, ChefTime = 0.2f, Zone = new Rect(56, -20, 64, 20) };
                case "thai": return new Storefront { HalfW = 56, ChefTime = 0.12f, Zone = new Rect(28, -20, 56, 20) };
                case "pearl": return new Storefront { HalfW = 56, ChefTime = 0.18f, Zone = new Rect(24, -20, 64, 20), Collider = new Rect(0, 0, 112, 90) };
                case "ember": return new Storefront { HalfW = 56, ChefTime = 0.14f, Zone = new Rect(24, -20, 64, 20), Collider = new Rect(0, 0, 112, 76) };
                case "tide": return new Storefront { HalfW = 64, ChefTime = 0.2f, Zone = new Rect(24, -20, 72, 20), Collider = new Rect(0, 0, 128, 64) };
                default: return new Storefront { HalfW = 56, ChefTime = 0.16f, Zone = new Rect(24, -20, 64, 20), Collider = new Rect(2, 0, 108, 72) };
            }
        }

        readonly List<Rect> storefrontFootprints = new List<Rect>();
        readonly List<StorefrontView> storefrontViews = new List<StorefrontView>();
        readonly List<Mesh> storefrontMeshes = new List<Mesh>();
        internal IReadOnlyList<StorefrontView> StorefrontViews => storefrontViews;

        bool IsStorefrontCell(int x, int y)
        {
            var centre = new Vector2(x + 0.5f, y + 0.5f);
            foreach (var rect in storefrontFootprints)
                if (rect.Contains(centre)) return true;
            return false;
        }

        void OnDestroy()
        {
            foreach (var mesh in storefrontMeshes) Destroy(mesh);
        }

        void PlaceRestaurant(LayoutObject o)
        {
            var index = catalog.Restaurants.FindIndex(r => r.Id == o.Id);
            var record = index >= 0 ? catalog.Restaurants[index] : null;
            var kind = o.Asset.Replace("bld-", "");
            var model = StorefrontModels.For(kind);
            if (model == null) return;

            var spec = SpecFor(kind);
            var p = o.Pivot;
            var halfW = spec.HalfW;
            var group = new GameObject(o.Id);
            group.transform.SetParent(root, false);
            group.transform.position = p;

            var mesh = model.Geometry.Build(record?.Name ?? o.Id);
            storefrontMeshes.Add(mesh);
            group.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = group.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = WorldLook.Storefront;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var bounds = renderer.bounds;
            var cameraBounds = bounds;
            storefrontFootprints.Add(new Rect(p.x - halfW / 16f, p.y, halfW / 8f, model.Depth));

            var zone = CanvasRect(p, halfW, spec.Zone.x, spec.Zone.y, spec.Zone.width, spec.Zone.height);
            if (spec.Collider is Rect collider) Solid(CanvasRect(p, halfW, collider.x, collider.y, collider.width, collider.height));

            SpriteRenderer Attach(string name, Sprite firstFrame, Vector3 at, int order)
            {
                var sr = Sprite(name, group.transform, firstFrame, p, order);
                sr.transform.localPosition = at;
                return sr;
            }
            Vector3 AtModel(Vector3 local) => group.transform.TransformPoint(local);
            var signFrames = art.Frames("world/buildings/" + kind + "-sign", 48, 32, 0.5f, 0f);
            var sign = Attach("Sign", signFrames[0], model.Sign, 3);
            var signAnim = sign.gameObject.AddComponent<SpriteAnim>().Init(clock, sign, signFrames, 0.1f)
                .Flicker(new Vector2(2.5f, 4f), 0.08f, 0.06f, 0.10f);
            bounds.Encapsulate(sign.bounds);
            var chef = Attach("Chef", null, model.Chef, 1);
            chef.gameObject.AddComponent<SpriteAnim>().Init(clock, chef, art.Frames("characters/chef-" + kind, 24, 24), spec.ChefTime);

            var lights = new GameObject("Lights").transform;
            lights.SetParent(group.transform, false);
            void ShopLight(Vector3 anchor, Color color, float alpha, float scale, SpriteAnim link = null)
            {
                var at = AtModel(anchor);
                Lights.Add(at + new Vector3(0, -0.36f, 0), color, 2.6f + scale * 2.2f, 0.7f + alpha * 2.2f, link);
                Glow.Create(lights, art, clock, at + new Vector3(0, -0.09f, 0), color, alpha, scale, Order.Glow, link);
            }
            void Lamp(int i, Color color, float alpha, float scale) => ShopLight(model.Lamps[i], color, alpha, scale);
            void SignGlow(Color color) => ShopLight(model.Sign + new Vector3(0, 0, -1), color, 0.30f, 1.5f, signAnim);
            SteamEmitter Steam(int i, params Color[] colors) =>
                SteamEmitter.Create(group.transform, art, clock, AtModel(model.Steam[i]), colors);
            Vector2 At(float x, float y) => CanvasPoint(p, halfW, x, y);
            switch (kind)
            {
                case "ramen":
                    Lamp(0, LanternRed, 0.42f, 1f);
                    Lamp(1, Amber, 0.3f, 1.5f);
                    SignGlow(Palette.Hex(0xff3a6e));
                    Reflect(lights, At(17, -1), LanternRed, 1.5f);
                    Reflect(lights, At(40, -1), Amber, 1f, 0.3f);
                    Reflect(lights, At(72, -1), Amber, 1.2f, 0.3f);
                    Reflect(lights, At(56, -1), Palette.Hex(0xff3a6e), 2f);
                    Steam(0, SteamCyan);
                    Steam(1, SteamCyan);
                    glintSources.Add((At(56, -1), 4));
                    Kitchens.Add(("sfx-simmer-loop", zone.center, -12f));
                    break;
                case "cafe":
                {
                    Lamp(0, Pink, 0.35f, 1.75f);
                    Lamp(1, Pink, 0.35f, 1f);
                    SignGlow(NeonMagenta);
                    Reflect(lights, At(87, -1), Pink, 1.6f);
                    Reflect(lights, At(30, -1), Pink, 1.2f);
                    Reflect(lights, At(64, -1), NeonMagenta, 2f);
                    Steam(0, SteamMagenta);
                    Steam(1, SteamMagenta);
                    glintSources.Add((At(64, -1), 4));
                    break;
                }
                case "thai":
                {
                    Lamp(0, Amber, 0.42f, 1f);
                    Lamp(1, Ember, 0.5f, 1f);
                    SignGlow(NeonCyan);
                    Reflect(lights, At(35, -1), Ember, 1.2f);
                    Reflect(lights, At(82, -1), NeonCyan, 2f);
                    Reflect(lights, At(56, -1), Amber, 1f, 0.3f);
                    var flame = Attach("WokFlame", null, model.Flame, 3);
                    flame.gameObject.AddComponent<SpriteAnim>().Init(clock, flame, art.Frames("world/fx/wok-flame", 16, 16), 0.08f);
                    Steam(0, SteamCyan, SteamMagenta);
                    Steam(1, SteamMagenta, SteamCyan);
                    glintSources.Add((At(82, -1), 5));
                    Kitchens.Add(("sfx-sizzle-loop", zone.center, -14f));
                    break;
                }
                case "pearl":
                    Lamp(0, LampGold, 0.4f, 1f);
                    Lamp(1, LampGold, 0.4f, 1f);
                    Lamp(2, Amber, 0.3f, 1.5f);
                    Lamp(3, Ember, 0.4f, 0.5f);
                    SignGlow(Amber);
                    Reflect(lights, At(22, -1), LampGold, 1.4f);
                    Reflect(lights, At(90, -1), LampGold, 1.4f);
                    Reflect(lights, At(56, -1), Amber, 2f, 0.32f);
                    Steam(0, SteamCyan);
                    Steam(1, SteamCyan);
                    glintSources.Add((At(56, -1), 4));
                    Kitchens.Add(("sfx-teapot-loop", zone.center, -15f));
                    break;
                case "ember":
                {
                    Lamp(0, Ember, 0.45f, 0.75f);
                    Lamp(1, Amber, 0.3f, 1.25f);
                    Lamp(2, LanternRed, 0.4f, 1f);
                    SignGlow(Palette.Hex(0xff7a1a));
                    Reflect(lights, At(20, -1), LanternRed, 1.4f);
                    Reflect(lights, At(42, -1), Ember, 1.2f);
                    Reflect(lights, At(56, -1), Palette.Hex(0xff7a1a), 2f);
                    for (var i = 0; i < model.Steam.Length; i++)
                    {
                        var smoke = Steam(i, Palette.Hex(0xb9a7c9));
                        smoke.Rate = 2f;
                        smoke.Rise = 14f;
                        smoke.MaxAlpha = 0.8f;
                    }
                    glintSources.Add((At(56, -1), 4));
                    Kitchens.Add(("sfx-grill-loop", zone.center, -10f));
                    break;
                }
                case "tide":
                    Lamp(0, Amber, 0.32f, 1.5f);
                    Lamp(1, Amber, 0.4f, 0.4f);
                    SignGlow(NeonCyan);
                    Reflect(lights, At(55, -1), Amber, 1.4f, 0.32f);
                    Reflect(lights, At(64, -1), NeonCyan, 2f);
                    Steam(0, SteamMagenta);
                    Steam(1, SteamMagenta);
                    glintSources.Add((At(64, -1), 5));
                    Kitchens.Add(("sfx-fryer-loop", zone.center, -15f));
                    break;
                default:
                {
                    Lamp(0, Amber, 0.3f, 1.5f);
                    Lamp(1, LanternRed, 0.4f, 0.75f);
                    Lamp(2, NeonCyan, 0.35f, 0.5f);
                    SignGlow(NeonMagenta);
                    Reflect(lights, At(6, -1), LanternRed, 1.2f);
                    Reflect(lights, At(58, -1), NeonCyan, 1f, 0.3f);
                    Reflect(lights, At(56, -1), NeonMagenta, 2f);
                    var miso = Steam(0, SteamCyan);
                    miso.Rate = 1f / 0.6f;
                    glintSources.Add((At(56, -1), 4));
                    Kitchens.Add(("sfx-simmer-loop", zone.center, -16f));
                    break;
                }
            }
            RestaurantSound[kind] = zone.center;
            var view = new StorefrontView(group.transform, cameraBounds);
            storefrontViews.Add(view);

            if (record != null)
            {
                Interactables.Add(new Interactable
                {
                    Id = o.Id, Kind = InteractKind.Restaurant, Name = record.Name, Verb = "Open menu",
                    Dye = Palette.DyeName(index), Zone = zone, Data = record,
                    PromptAnchor = new Vector2(zone.center.x, p.y - model.Sign.z),
                    Hit = new Rect(p.x - halfW / 16f, p.y, halfW / 8f, bounds.size.z), ModelHit = bounds, Storefront = view,
                });
            }
        }

        void AddPlantAndBoard(Vector2 at, bool _)
        {
            var board = Sprite("AFrame", root, art.Single("world/props/prop-aframe"), at);
            Solid(CanvasRect(at, 8, 2, 1, 12, 4));
        }

        void PlaceKiosk(LayoutObject o)
        {
            var frames = art.Frames("world/buildings/kiosk", 32, 48);
            var sr = Sprite("Kiosk", root, frames[0], o.Pivot);
            var anim = sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.15f);
            anim.Flicker(new Vector2(1.2f, 1.2f), 0.15f);
            Solid(CanvasRect(o.Pivot, 16, 7, 0, 18, 6));
            Body(CanvasRect(o.Pivot, 16, 7, 0, 18, 6), 2.5f, new Color(0.1f, 0.14f, 0.22f));
            Light(root, CanvasPoint(o.Pivot, 16, 16, 26), NeonCyan, 0.35f, 0.75f);
            Reflect(root, o.Pivot + new Vector2(0, -0.05f), NeonCyan, 0.8f, 0.3f);
            var zone = CanvasRect(o.Pivot, 16, 4, -16, 24, 16);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Kiosk, Name = "Peekaplate Kiosk", Verb = "Use kiosk", Zone = zone,
                PromptAnchor = o.Pivot + new Vector2(0, 3.3f), Hit = new Rect(o.Pivot.x - 1, o.Pivot.y, 2, 3),
            });
        }

        void PlaceGate(LayoutObject o)
        {
            var p = o.Pivot;
            Sprite("GateBack", root, art.Single("world/buildings/gate-back"), p);
            var top = Sprite("GateTop", root, art.Single("world/buildings/gate-top"), p, Order.Overhead);
            gateTop = top;
            // The beams fade only once the player has passed under them (standing behind the gate card).
            gateUnder = new Rect(p.x - 3f, p.y + 1.1f, 6f, 5f);
            Solid(CanvasRect(p, 48, 2, 0, 14, 10));
            Body(CanvasRect(p, 48, 4, 1, 10, 8), 3.6f, new Color(0.42f, 0.07f, 0.09f), 8);
            Solid(CanvasRect(p, 48, 80, 0, 14, 10));
            Body(CanvasRect(p, 48, 82, 1, 10, 8), 3.6f, new Color(0.42f, 0.07f, 0.09f), 8);
            Light(root, CanvasPoint(p, 48, 9, 45), Amber, 0.45f, 1f, null, Order.OverheadGlow);
            Light(root, CanvasPoint(p, 48, 87, 45), Amber, 0.45f, 1f, null, Order.OverheadGlow);
            Light(root, CanvasPoint(p, 48, 21, 61), LanternRed, 0.4f, 0.75f, null, Order.OverheadGlow);
            Light(root, CanvasPoint(p, 48, 74, 61), LanternRed, 0.4f, 0.75f, null, Order.OverheadGlow);
            Light(root, CanvasPoint(p, 48, 47, 56), NeonMagenta, 0.35f, 1f, null, Order.OverheadGlow);
            var tl = layout.TileToWorld(20, 28);
            Interactables.Add(new Interactable
            {
                Id = "gate", Kind = InteractKind.Gate, Name = "Peekaplate Gate", Verb = "Look",
                Zone = new Rect(tl.x, tl.y, 4, 1), PromptAnchor = new Vector2(p.x, tl.y + 2.6f), Hit = new Rect(p.x - 3, p.y + 2.7f, 6, 3),
            });
        }

        void PlaceCat(LayoutObject o)
        {
            var sheet = o.Str("sprite") ?? o.Id;
            var frames = art.Frames("characters/" + sheet, 16, 16);
            var sr = Sprite(o.Id, root, frames[0], o.Pivot);
            Shadow(sr.transform, 0.6f);
            var cat = sr.gameObject.AddComponent<CatNpc>();
            cat.Id = o.Id;
            cat.Sheet = sheet;
            cat.Sr = sr;
            cat.Init(frames, clock, () => Player.Feet, sound);
            Cats.Add(cat);
            Solid(CollisionWorld.BoxAt(o.Pivot, new Vector2(12f / 16f, 6f / 16f)));
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Cat, Name = MarketFinds.CatName(o.Id), Verb = "Greet", Dye = "cream",
                Zone = new Rect(o.Pivot.x - 1f, o.Pivot.y - 0.5f - 0.75f, 2f, 1.5f), Data = cat,
                PromptAnchor = o.Pivot + new Vector2(0, 1.1f), Hit = new Rect(o.Pivot.x - 0.5f, o.Pivot.y, 1, 1), HitSprite = sr,
            });
        }

        void PlacePuddle(LayoutObject o, bool secret)
        {
            var hash = o.Asset.IndexOf('#');
            var n = int.Parse(o.Asset.Substring(hash + 1, 1));
            var sprite = art.Single("world/props/puddle-" + (n + 1), 0.5f, 0.5f);
            var sr = Sprite(o.Id, root, sprite, o.Pivot, Order.Decal);
            sr.sharedMaterial = WorldLook.Puddle;
            var size = sprite.rect.size / 16f;
            puddleSpots.Add((o.Pivot, size));
            if (!secret) return;
            // "prop-puddles#0 + find-charms-2#1": the puddle frame, then the charm sheet and row.
            var charmSheet = o.Asset.Contains("find-charms-2") ? "world/fx/puddle-charms-2" : "world/fx/puddle-charms";
            var charmRow = int.Parse(o.Asset.Substring(o.Asset.LastIndexOf('#') + 1, 1));
            var charmFrames = art.Frames(charmSheet, 16, 16, 0.5f, 0.5f);
            var row = new[] { charmFrames[charmRow * 2], charmFrames[charmRow * 2 + 1] };
            var charm = Sprite("Charm", sr.transform, row[0], o.Pivot, Order.Charm);
            var glow = Sprite("CharmGlow", sr.transform, row[0], o.Pivot, Order.Charm + 1);
            glow.sharedMaterial = art.Additive;
            var puddle = sr.gameObject.AddComponent<SecretPuddle>();
            puddle.Id = o.Id;
            puddle.CharmName = MarketFinds.Label(o.Id);
            // The whole puddle and a little round it: standing on its water counts.
            puddle.Ellipse = new Rect(o.Pivot - size * 0.5f - new Vector2(0.2f, 0.2f), size + new Vector2(0.4f, 0.4f));
            puddle.Charm = charm;
            puddle.CharmGlow = glow;
            var ripple = art.Frames("world/fx/puddle-ripple", 16, 8, 0.5f, 0.5f);
            puddle.Init(row, clock, sound, () => Player.Feet, c => OneShot.Play(FxRoot, clock, ripple, c, 0.12f, Order.Decal + 2));
            Puddles.Add(puddle);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Puddle, Name = "Puddle", Verb = "Look closer", Zone = puddle.Ellipse, Ellipse = true,
                Data = puddle, PromptAnchor = o.Pivot + new Vector2(0, 1.7f), Hit = new Rect(o.Pivot - size * 0.5f, size),
                Available = () => puddle.PlayerInside,
            });
        }

        void PlacePerson(LayoutObject o)
        {
            var file = MarketFinds.PersonSheet(o.Id);
            var frames = art.Frames("characters/" + file, 24, 32);
            var sr = Sprite(o.Id, root, frames[0], o.Pivot);
            Shadow(sr.transform, 0.75f);
            var person = sr.gameObject.AddComponent<StreetPerson>();
            person.Sr = sr;
            person.Init(frames, clock, o.Id == "npc-rin" ? 0.22f : 0.6f);
            People[o.Id] = person;
            // Seated people sit on their bench, whose collider already blocks the way.
            if (o.Id != "npc-suzu" && o.Id != "npc-mei") Solid(CollisionWorld.BoxAt(o.Pivot, new Vector2(12f / 16f, 6f / 16f)));
            var name = MarketFinds.PersonName(o.Id);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Person, Name = name, Verb = "Talk", Zone = new Rect(o.Pivot.x - 1, o.Pivot.y - 1.25f, 2, 1.25f),
                Data = person, PromptAnchor = o.Pivot + new Vector2(0, 2.2f), Hit = new Rect(o.Pivot.x - 0.75f, o.Pivot.y, 1.5f, 2), HitSprite = sr,
            });
            if (o.Id == "npc-kenta")
            {
                // Kenta's umbrella stand sits beside him (placed by its own record).
            }
        }

        void PlaceHolo(LayoutObject o)
        {
            var file = o.Id == "ad-1" ? "holo-ad-2" : o.Id == "ad-2" ? "holo-ad-1" : o.Id == "ad-3" ? "holo-ad-3" : o.Id == "ad-4" ? "holo-ad-4" : "holo-ad-5";
            var color = o.Id == "ad-1" ? NeonViolet : o.Id == "ad-2" ? NeonCyan : o.Id == "ad-3" ? NeonMagenta : o.Id == "ad-4" ? Palette.Hex(0x3ddc97) : Amber;
            var frames = art.Frames("world/props/" + file, 32, 48);
            var sr = Sprite(o.Id, root, frames[0], o.Pivot);
            var bloom = Sprite("Bloom", sr.transform, frames[0], o.Pivot, Order.Glow);
            bloom.sharedMaterial = art.Additive;
            bloom.color = new Color(1, 1, 1, 0.25f);
            var ad = sr.gameObject.AddComponent<HoloAd>();
            ad.Sr = sr;
            ad.Bloom = bloom;
            ad.Init(frames, clock);
            Ads[o.Id] = ad;
            Solid(CanvasRect(o.Pivot, 16, 10, 0, 12, 4));
            Body(CanvasRect(o.Pivot, 16, 9, 0, 14, 5), 0.35f, new Color(0.12f, 0.12f, 0.2f));
            // A cabinet behind the screen, so the ad stands as a street kiosk even where the cutaway lowers its wall.
            Body(CanvasRect(o.Pivot, 16, 4, 1, 24, 3), 2.55f, new Color(0.09f, 0.09f, 0.15f));
            Light(root, o.Pivot + new Vector2(0, 1.8f), color, 0.3f, 1f);
            Reflect(root, o.Pivot + new Vector2(0, -0.05f), color, 1f);
            glintSources.Add((o.Pivot, color == NeonCyan ? 5 : 4));
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Holo, Name = "Holo ad", Verb = "Scan", Zone = new Rect(o.Pivot.x - 1, o.Pivot.y - 1.25f, 2, 1.25f),
                Data = ad, PromptAnchor = o.Pivot + new Vector2(0, 3.3f), Hit = new Rect(o.Pivot.x - 1, o.Pivot.y, 2, 3),
            });
        }

        void PlaceBench(LayoutObject o)
        {
            Sprite(o.Id, root, art.Single("world/props/prop-bench"), o.Pivot + new Vector2(0, 0.001f));
            Solid(CanvasRect(o.Pivot, 16, 1, 2, 30, 5));
            Body(CanvasRect(o.Pivot, 16, 1, 2, 30, 5), 0.12f, new Color(0.3f, 0.17f, 0.12f), 0, 0.42f);
            if (o.Id == "bench-3" && layout.District == MarketDistricts.RainAlley) return;
            if (o.Extra.TryGetValue("sittable", out var sit) && sit is bool sb && !sb) return;
            var zone = new Rect(o.Pivot.x - 1, o.Pivot.y - 0.75f, 2, 0.75f);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Bench, Name = "Bench", Verb = "Sit", Zone = zone, Data = o.Pivot,
                PromptAnchor = o.Pivot + new Vector2(0, 2.0f), Hit = new Rect(o.Pivot.x - 1, o.Pivot.y, 2, 1),
            });
        }

        float vendingCooldownUntil;
        public Vector2 VendingPivot { get; private set; }

        void PlaceVending(LayoutObject o)
        {
            VendingPivot = o.Pivot;
            var frames = art.Frames("world/props/prop-vending", 16, 32);
            var sr = Sprite(o.Id, root, frames[0], o.Pivot);
            sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.9f);
            Solid(CanvasRect(o.Pivot, 8, 1, 1, 14, 8));
            Body(CanvasRect(o.Pivot, 8, 1, 1, 14, 8), 1.85f, new Color(0.13f, 0.15f, 0.3f));
            Light(root, CanvasPoint(o.Pivot, 8, 6, 19), NeonCyan, 0.3f, 0.75f);
            Reflect(root, o.Pivot + new Vector2(0, -0.05f), NeonCyan, 0.8f, 0.3f);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Vending, Name = "Vending machine", Verb = "Buy a soda",
                Zone = new Rect(o.Pivot.x - 0.75f, o.Pivot.y - 0.75f, 1.5f, 0.75f),
                PromptAnchor = o.Pivot + new Vector2(0, 2.4f), Hit = new Rect(o.Pivot.x - 0.5f, o.Pivot.y, 1, 2),
                Available = () => Time.unscaledTime >= vendingCooldownUntil,
            });
        }

        /// <summary>Drops a can from the slot; the machine rests 1.5 s.</summary>
        public void DropCan()
        {
            vendingCooldownUntil = Time.unscaledTime + 1.5f;
            standBase = VendingPivot.y;
            var can = Sprite("Can", FxRoot, art.Single("world/fx/soda-can"), VendingPivot + new Vector2(-1f / 16f, 6f / 16f + 2f / 16f), Order.World);
            can.transform.position += new Vector3(0, -0.1f, 0);
            var start = can.transform.position;
            Tween.Run(can, "drop", 0.3f, t => can.transform.position = start + new Vector3(0, 0, 2f / 16f * Tween.EaseOut(t)), () =>
                Tween.Run(can, "hold", 1.2f, _ => { }, () =>
                    Tween.Run(can, "fade", 0.3f, t => can.color = new Color(1, 1, 1, 1 - t), () => Destroy(can.gameObject))));
            can.sortingOrder = Order.Fx;
        }

        void PlaceDecor(LayoutObject o)
        {
            var a = o.Asset;
            var p = o.Pivot;
            if (a == "prop-lamp")
            {
                var frames = art.Frames("world/props/prop-lamp", 16, 48);
                var sr = Sprite(o.Id, root, frames[0], p);
                var anim = sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.08f).Flicker(new Vector2(2f, 4f), 0.08f, 0.08f, 0.08f);
                Solid(CanvasRect(p, 8, 5, 1, 6, 4));
                Light(root, CanvasPoint(p, 8, 8, 40), Amber, 0.45f, 1.25f, anim);
                Reflect(root, p + new Vector2(0, -0.1f), Amber, 1.4f);
            }
            else if (a.StartsWith("prop-plants"))
            {
                var n = int.Parse(a.Substring(a.IndexOf('#') + 1));
                Sprite(o.Id, root, art.Frames("world/props/prop-plants", 16, 24)[n], p);
                Solid(CanvasRect(p, 8, 3, 1, 10, 5));
                Body(CanvasRect(p, 8, 3, 1, 10, 5), 0.45f, new Color(0.36f, 0.15f, 0.12f), 8);
            }
            else if (a == "prop-crates")
            {
                var s = art.Single("world/props/prop-crates");
                Sprite(o.Id, root, s, p);
                var top = Sprite(o.Id + "b", root, s, p + new Vector2(0, 10f / 16f));
                top.transform.position = p;
                top.sprite = art.Frames("world/props/prop-crates", 0, 0, 0.5f, -10f / 16f)[0];
                Solid(CanvasRect(p, 8, 1, 1, 14, 7));
                Body(CanvasRect(p, 8, 1, 1, 14, 7), 1.15f, new Color(0.3f, 0.19f, 0.12f));
            }
            else if (a == "prop-barrel")
            {
                Sprite(o.Id, root, art.Single("world/props/prop-barrel"), p);
                Solid(CanvasRect(p, 8, 2, 1, 12, 7));
                Body(CanvasRect(p, 8, 2, 1, 12, 7), 0.95f, new Color(0.3f, 0.16f, 0.12f), 8);
            }
            else if (a == "prop-umbrella-stand")
            {
                Sprite(o.Id, root, art.Single("world/props/prop-umbrella-stand"), p);
                Solid(CanvasRect(p, 8, 3, 1, 10, 4));
                Body(CanvasRect(p, 8, 3, 1, 10, 4), 0.6f, new Color(0.18f, 0.18f, 0.28f), 8);
            }
            else if (a.StartsWith("prop-pier-props"))
            {
                var n = int.Parse(a.Substring(a.IndexOf('#') + 1, 1));
                Sprite(o.Id, root, art.Frames("world/props/prop-pier-props", 16, 32)[n], p);
                var c = n == 0 ? new Rect(4, 1, 8, 5) : n == 1 ? new Rect(6, 0, 4, 3) : n == 2 ? new Rect(1, 1, 14, 8) : new Rect(6, 0, 5, 3);
                Solid(CanvasRect(p, 8, c.x, c.y, c.width, c.height));
                Body(CanvasRect(p, 8, c.x, c.y, c.width, c.height), 0.55f, new Color(0.22f, 0.15f, 0.13f));
            }
        }

        void PlaceNeon(LayoutObject o)
        {
            var row = o.Asset.EndsWith("magenta") ? 0 : o.Asset.EndsWith("cyan") ? 1 : 2;
            var all = art.Frames("world/props/prop-neon-vertical", 16, 48);
            var frames = new[] { all[row * 2], all[row * 2 + 1] };
            // Mounted on the wall front, just proud of it.
            var sr = Sprite(o.Id, root, frames[0], o.Pivot + new Vector2(0, 0.3f));
            sr.transform.position += new Vector3(0, 0.02f, 0);
            // It goes with its wall when the cutaway lowers the buildings in front of the player.
            sr.sharedMaterial = WorldLook.RoofCards;
            var anim = sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.1f).Flicker(new Vector2(1.5f, 3f), 0.1f);
            var color = row == 0 ? NeonMagenta : row == 1 ? NeonCyan : NeonViolet;
            Light(root, o.Pivot + new Vector2(0, 1.8f), color, 0.35f, 1.25f, anim);
            Reflect(root, o.Pivot + new Vector2(0, -0.05f), color, 2f);
            glintSources.Add((o.Pivot, row == 1 ? 5 : 4));
        }

        void PlaceOverhead(LayoutObject o)
        {
            if (o.Asset == "prop-steps-lantern-arch")
            {
                // Pivot is the arch's top edge (top-centre); six lanterns, two glows per arch on phones.
                // The cord hangs across the lane with its top ArchHeight tiles up, over the tiles the flat map drew it on
                // (just south of its pivot); it drops out of the cutaway like rooftop pieces.
                const float ArchHeight = 3.9f;
                standBase = o.Pivot.y - 1.2f;
                var hang = new Vector2(o.Pivot.x, standBase + ArchHeight);
                var arch = Sprite(o.Id, root, art.Single("world/props/prop-steps-lantern-arch", 0.5f, 1f), hang, Order.Overhead);
                arch.sharedMaterial = WorldLook.RoofCards;
                arch.gameObject.AddComponent<Sway>().Clock = clock;
                float[,] pts = { { 11.5f, 15 }, { 25.5f, 11 }, { 40.5f, 9 }, { 55.5f, 9 }, { 70.5f, 11 }, { 84.5f, 15 } };
                for (var i = 0; i < 6; i++)
                {
                    if (phone && i != 1 && i != 4) continue;
                    var at = hang + new Vector2((pts[i, 0] - 48f) / 16f, (pts[i, 1] - 32f) / 16f);
                    Light(arch.transform, at, LanternRed, 0.18f, 0.4f, null, Order.OverheadGlow).GetComponent<SpriteRenderer>().sharedMaterial = WorldLook.GlowCut;
                }
                Reflect(root, new Vector2(o.Pivot.x - 1.2f, standBase - 0.3f), LanternRed, 0.8f, 0.25f);
                Reflect(root, new Vector2(o.Pivot.x + 1.2f, standBase - 0.3f), LanternRed, 0.8f, 0.25f);
                return;
            }
            if (o.Asset == "prop-lantern-string")
            {
                var s = art.Single("world/props/prop-lantern-string", 0.5f, 1f);
                var sr = Sprite(o.Id, root, s, o.Pivot + new Vector2(0, 3.6f), Order.Overhead);
                for (var i = -1; i <= 1; i++)
                    Light(root, o.Pivot + new Vector2(i * 1.25f, 3.0f), LanternRed, 0.3f, 0.5f, null, Order.OverheadGlow);
                Reflect(root, o.Pivot + new Vector2(0, -0.6f), LanternRed, 1f, 0.25f);
                return;
            }
            if (o.Asset == "prop-floating-lantern")
            {
                var frames = art.Frames("world/props/prop-floating-lantern", 8, 12, 0.5f, 0.5f);
                var spots = new[] { new Vector2(19.2f, 26.4f), new Vector2(24.6f, 26.0f), new Vector2(18.0f, 24.2f), new Vector2(25.8f, 24.6f) };
                for (var i = 0; i < spots.Length; i++)
                {
                    var foot = layout.TileToWorld(spots[i].x, spots[i].y);
                    standBase = foot.y;
                    var pos = foot + new Vector2(0, 1.5f);
                    var holder = new GameObject("FloatLantern" + i).transform;
                    holder.SetParent(root, false);
                    holder.position = WorldLook.Lift(pos, standBase);
                    var sr = Sprite("Lantern", holder, frames[0], pos, Order.Overhead);
                    sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.6f);
                    var bob = holder.gameObject.AddComponent<Bob>();
                    bob.Clock = clock;
                    bob.Phase = i * 0.27f;
                    Glow.Create(holder, art, clock, holder.position + new Vector3(0, -0.12f, 0), LampGold, 0.35f, 0.4f, Order.OverheadGlow);
                    Lights.Add(holder.position + new Vector3(0, -0.3f, 0), LampGold, 2.4f, 0.8f, null, holder);
                    FloatingLanterns.Add(holder);
                }
            }
        }

        void PlacePortal(LayoutObject o)
        {
            var p = o.Pivot;
            var frames = art.Frames("world/props/prop-order-portal", 48, 48);
            var sr = Sprite(o.Id, root, frames[0], p);
            sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.15f).Flicker(new Vector2(1.2f, 1.2f), 0.15f);
            Solid(CanvasRect(p, 24, 8, 0, 32, 10));
            Body(CanvasRect(p, 24, 8, 0, 32, 10), 0.45f, new Color(0.1f, 0.12f, 0.2f), 8);
            Light(root, CanvasPoint(p, 24, 24, 26), NeonCyan, 0.35f, 1.5f);
            Reflect(root, p + new Vector2(0, -0.05f), NeonCyan, 1.2f);
            glintSources.Add((p, 5));
            HologramAnchor = WorldLook.Lift(CanvasPoint(p, 24, 24, 30), p.y) + new Vector3(0, -0.2f, 0);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Portal, Name = "Order Portal", Verb = "Order", Zone = CanvasRect(p, 24, 4, -16, 40, 16),
                PromptAnchor = p + new Vector2(0, 3.3f), Hit = new Rect(p.x - 1.5f, p.y, 3, 3),
            });
        }

        void PlaceSignpost(LayoutObject o)
        {
            var p = o.Pivot;
            Sprite(o.Id, root, art.Single("world/props/prop-signpost"), p);
            Solid(CanvasRect(p, 8, 5, 0, 6, 4));
            Light(root, CanvasPoint(p, 8, 11, 23), LanternRed, 0.4f, 0.5f);
            var to = o.Str("leads_to") ?? (o.Id == "signpost-d2" ? MarketDistricts.LanternSteps : o.Id == "signpost-d3" ? MarketDistricts.FoglinePier : MarketDistricts.RainAlley);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Signpost, Name = "To " + MarketDistricts.NameOf(to), Verb = "Look", Data = to,
                Zone = new Rect(p.x - 0.75f, p.y - 1f, 1.5f, 1f), PromptAnchor = p + new Vector2(0, 2.4f), Hit = new Rect(p.x - 0.5f, p.y, 1, 2),
            });
        }

        public SpriteAnim WishBoardAnim { get; private set; }

        void PlaceWishBoard(LayoutObject o)
        {
            var p = o.Pivot;
            var frames = art.Frames("world/props/prop-wish-board", 32, 32);
            var sr = Sprite(o.Id, root, frames[0], p);
            WishBoardAnim = sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, new[] { frames[0], frames[1] }, 0.15f).Flicker(new Vector2(4f, 7f), 0.15f);
            Solid(CanvasRect(p, 16, 2, 0, 28, 4));
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.WishBoard, Name = "Wish board", Verb = "Hang a wish", Data = sr,
                Zone = CanvasRect(p, 16, 4, -16, 24, 16), PromptAnchor = p + new Vector2(0, 2.4f), Hit = new Rect(p.x - 1, p.y, 2, 2),
            });
        }

        void PlaceBottle(LayoutObject o)
        {
            var p = o.Pivot;
            var frames = art.Frames("world/props/prop-message-bottle", 16, 16);
            var sr = Sprite(o.Id, root, frames[0], p);
            sr.gameObject.AddComponent<SpriteAnim>().Init(clock, sr, frames, 0.2f).Flicker(new Vector2(1.6f, 2.4f), 0.2f);
            Light(root, CanvasPoint(p, 8, 8, 8), NeonCyan, 0.25f, 0.25f);
            Interactables.Add(new Interactable
            {
                Id = o.Id, Kind = InteractKind.Bottle, Name = "Message in a bottle", Verb = "Read the note", Data = sr,
                Zone = CanvasRect(p, 8, -8, 0, 32, 24), PromptAnchor = p + new Vector2(0, 1.6f), Hit = new Rect(p.x - 0.5f, p.y, 1, 1),
            });
        }

        void PlaceFog(LayoutObject o)
        {
            var go = new GameObject(o.Id);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0, o.Pivot.y, o.Pivot.y > layout.Height - 10 ? -2.2f : -0.9f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = WorldLook.Soft;
            var tex = art.Texture("world/fx/fog-band");
            tex.wrapMode = TextureWrapMode.Repeat;
            sr.sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(layout.Width + 8f, tex.height / 16f);
            sr.sortingOrder = o.Pivot.y > layout.Height - 10 ? Order.Overhead + 5 : Order.Overhead - 5;
            // Thin drifting mist: in the 3D street a full-strength band reads as a smear across the view.
            var alpha = o.Num("alpha", 1f) * (o.Str("layer") == "Overhead" ? 0.2f : 0.12f);
            sr.color = new Color(1, 1, 1, alpha);
            var drift = go.AddComponent<FogDrift>();
            drift.Clock = clock;
            drift.Speed = o.Num("drift_px_s", 6f) / 16f;
            drift.Wrap = tex.width / 16f;
        }

        void AddWalker(string id, List<Vector2> path)
        {
            var sheet = id == "walker-2" ? "npc-walker-2" : id == "walker-3" ? "npc-walker-3" : "npc-walker-1";
            var frames = art.Frames("characters/" + sheet, 24, 32);
            standBase = path[0].y;
            var sr = Sprite(id, root, frames[0], path[0]);
            Shadow(sr.transform, 0.75f);
            var w = sr.gameObject.AddComponent<Walker>();
            w.Sr = sr;
            w.Init(frames, clock, path, () => Player.FootBox);
            Walkers.Add(w);
            Collision.AddDynamic(() => w.FootBox);
        }

        // ---------- ground ----------

        void BuildGround(bool phoneBuild)
        {
            var ground = art.Texture("world/tiles/" + layout.GroundTiles);
            var facade = art.Texture((layout.FacadeTiles == "tiles-facade-pier" ? "world/tiles/" : "world/buildings/") + layout.FacadeTiles);
            var water = layout.District == MarketDistricts.FoglinePier ? art.Texture("world/tiles/tiles-water") : null;
            var w = layout.Width;
            var h = layout.Height;
            var rng = new System.Random(7);
            var gPix = ground.GetPixels32();
            var fPix = facade.GetPixels32();
            var wPix = water != null ? water.GetPixels32() : null;
            var a = new Color32[w * 16 * h * 16];
            var b = water != null ? new Color32[a.Length] : null;
            for (var cx = 0; cx < w; cx++)
                for (var cy = 0; cy < h; cy++)
                {
                    if (layout.IsWater(cx, cy))
                    {
                        var t = WaterTile(cx, cy, rng);
                        Blit(wPix, water.width, water.height, t, a, w * 16, cx, cy);
                        Blit(wPix, water.width, water.height, t + 16, b, w * 16, cx, cy);
                        continue;
                    }
                    int tile;
                    Color32[] src;
                    int sw, sh;
                    if (!Block(cx, cy) || IsStorefrontCell(cx, cy))
                    {
                        var painted = layout.GroundPaint != null ? layout.GroundPaint[cx, cy] : -1;
                        tile = painted >= 0 ? painted
                            : layout.District == MarketDistricts.RainAlley ? GroundTile(cx, cy, rng)
                            : layout.District == MarketDistricts.FoglinePier ? PierTile(cx, cy, rng) : StepsTile(cx, cy, rng);
                        src = gPix; sw = ground.width; sh = ground.height;
                    }
                    else
                    {
                        var painted = layout.FacadePaint != null ? layout.FacadePaint[cx, cy] : -1;
                        tile = painted >= 0 ? painted : FacadeTile(cx, cy, rng);
                        src = fPix; sw = facade.width; sh = facade.height;
                    }
                    Blit(src, sw, sh, tile, a, w * 16, cx, cy);
                    if (b != null) Blit(src, sw, sh, tile, b, w * 16, cx, cy);
                }
            var frameA = GroundSprite(a, w, h, "GroundA");
            var sr = Sprite("Ground", root, frameA, Vector2.zero, Order.Ground);
            if (b != null)
            {
                // The bay animates its two frames at 600 ms (frame A only with Reduced motion).
                var frameB = GroundSprite(b, w, h, "GroundB");
                sr.gameObject.AddComponent<WaterFrames>().Init(clock, sr, frameA, frameB);
            }
        }

        static UnityEngine.Sprite GroundSprite(Color32[] pix, int w, int h, string name)
        {
            var tex = new Texture2D(w * 16, h * 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A building block cell (water is solid but drawn as water).</summary>
        bool Block(int cx, int cy) => layout.IsSolidCell(cx, cy) && !layout.IsWater(cx, cy);

        bool Walk(int cx, int cy) => cx >= 0 && cy >= 0 && cx < layout.Width && cy < layout.Height && !layout.Solid[cx, cy];

        /// <summary>Fogline Pier boardwalk and quay (GDD tile placement rules; y up, so "water above" is cy + 1).</summary>
        int PierTile(int cx, int cy, System.Random rng)
        {
            var roll = rng.NextDouble();
            var baseTile = rng.Next(0, 4);
            if (!layout.Steps[cx, cy])
            {
                if (layout.IsWater(cx, cy - 1)) return 31;
                return roll < 0.5 ? 19 : 20;
            }
            bool n = layout.IsWater(cx, cy + 1), s = layout.IsWater(cx, cy - 1), wv = layout.IsWater(cx - 1, cy), e = layout.IsWater(cx + 1, cy);
            if (n && wv) return 12;
            if (n && e) return 13;
            if (s && wv) return 14;
            if (s && e) return 15;
            if (n) return 8;
            if (s) return 9;
            if (wv) return 10;
            if (e) return 11;
            if (Block(cx, cy + 1)) return roll < 0.5 ? 6 : 7;
            var g = Glint(cx, cy, roll);
            if (g >= 0) return g;
            return roll < 0.1 ? 30 : baseTile;
        }

        int WaterTile(int cx, int cy, System.Random rng)
        {
            bool n = Walk(cx, cy + 1), s = Walk(cx, cy - 1), wv = Walk(cx - 1, cy), e = Walk(cx + 1, cy);
            if (n && wv) return 12;
            if (n && e) return 13;
            if (s && wv) return 14;
            if (s && e) return 15;
            if (n) return 8;
            if (s) return 9;
            if (wv) return 10;
            if (e) return 11;
            var rows = 0;
            while (rows < 6 && !Walk(cx, cy + rows + 1)) rows++;
            if (rows < 4)
                foreach (var (pos, color) in lightSpots)
                    if (Mathf.Abs(pos.x - (cx + 0.5f)) < 0.75f && pos.y > cy && pos.y - cy < 6f)
                        return color == NeonMagenta ? 4 : color == NeonCyan ? 5 : 6;
            return rows >= 6 ? (rng.NextDouble() < 0.6 ? 7 : rng.Next(0, 4)) : rng.Next(0, 4);
        }

        /// <summary>Fallback slab painting when a district fixture carries no painted tiles.</summary>
        int StepsTile(int cx, int cy, System.Random rng)
        {
            if (layout.Steps[cx, cy]) return 18;
            var roll = rng.NextDouble();
            if (Block(cx, cy + 1)) return roll < 0.5 ? 6 : 7;
            var g = Glint(cx, cy, roll);
            return g >= 0 ? g : roll < 0.1 ? 30 : rng.Next(0, 4);
        }

        int Glint(int cx, int cy, double roll)
        {
            foreach (var (pos, glint) in glintSources)
            {
                var dx = cx + 0.5f - pos.x;
                var dy = pos.y - (cy + 0.5f);
                if (Mathf.Abs(dx) < 1.6f && dy > 0 && dy < 3.2f && roll < 0.45) return glint;
            }
            return -1;
        }

        static void Blit(Color32[] src, int srcW, int srcH, int tile, Color32[] dst, int dstW, int cx, int cy)
        {
            var cols = srcW / 16;
            var tx = tile % cols;
            var tyTop = tile / cols;
            var sy0 = srcH - (tyTop + 1) * 16;
            for (var y = 0; y < 16; y++)
                for (var x = 0; x < 16; x++)
                    dst[(cy * 16 + y) * dstW + cx * 16 + x] = src[(sy0 + y) * srcW + tx * 16 + x];
        }

        bool Solid(int cx, int cy) => layout.IsSolidCell(cx, cy) && !layout.IsWater(cx, cy);

        int GroundTile(int cx, int cy, System.Random rng)
        {
            var mapY = layout.Height - 1 - cy;
            var roll = rng.NextDouble();
            var baseTile = rng.Next(0, 4);
            if (Solid(cx, cy + 1)) return roll < 0.5 ? 6 : 7;
            if (Solid(cx, cy - 1) && !(cx >= 20 && cx <= 23 && mapY >= 27)) return 9;
            if (Solid(cx - 1, cy) && !Solid(cx + 1, cy)) return 10;
            if (Solid(cx + 1, cy) && !Solid(cx - 1, cy)) return 11;
            // Fixed drains and manholes.
            if ((cx == 12 && mapY == 14) || (cx == 30 && mapY == 27) || (cx == 4 && mapY == 18) || (cx == 37 && mapY == 14)) return 16;
            if ((cx == 17 && mapY == 12) || (cx == 22 && mapY == 18) || (cx == 33 && mapY == 25)) return 17;
            foreach (var (pos, glint) in glintSources)
            {
                var dx = cx + 0.5f - pos.x;
                var dy = pos.y - (cy + 0.5f);
                if (Mathf.Abs(dx) < 1.6f && dy > 0 && dy < 3.2f && roll < 0.45) return glint;
            }
            if ((cx <= 4 && mapY >= 15 && mapY <= 21) || (mapY <= 9 && cx >= 19 && cx <= 22)) return roll < 0.35 ? 30 : baseTile;
            if (mapY >= 10 && mapY <= 11 && cx >= 27 && cx <= 36 && roll < 0.4) return 31;
            if (roll < 0.03) return rng.Next(0, 2) == 0 ? 4 : 5;
            return baseTile;
        }

        int FacadeTile(int cx, int cy, System.Random rng)
        {
            var d = WallDepth(cx, cy);
            var roll = rng.NextDouble();
            if (d >= 1 && d <= 3)
            {
                var leftEnd = WallDepth(cx - 1, cy) != d;
                var rightEnd = WallDepth(cx + 1, cy) != d;
                if (d == 1)
                {
                    if (leftEnd) return 20;
                    if (rightEnd) return 21;
                    if (roll < 0.12) return 22;
                    if (roll < 0.3) return 16 + (cx % 3);
                    return 19;
                }
                if (leftEnd) return 23;
                if (rightEnd) return 24;
                if (d == 2)
                {
                    var mid = new[] { 12, 13, 14, 15, 25, 26, 27, 28, 29, 12, 14 };
                    if (roll < 0.1) return 7;
                    return mid[rng.Next(mid.Length)];
                }
                var top = new[] { 8, 9, 10, 11, 31, 8, 31 };
                if (roll < 0.08) return 7;
                return top[rng.Next(top.Length)];
            }
            if (d == 4)
            {
                var leftEnd = WallDepth(cx - 1, cy) != 4;
                var rightEnd = WallDepth(cx + 1, cy) != 4;
                if (leftEnd) return 0;
                if (rightEnd) return 2;
                return roll < 0.25 ? 30 : 1;
            }
            if (roll < 0.05) return 4;
            if (roll < 0.08) return 5;
            if (roll < 0.1) return 6;
            return 3;
        }

        /// <summary>How many tiles above the street below this solid cell sits (1–4), or 0 when it is roof fill.</summary>
        int WallDepth(int cx, int cy)
        {
            if (!Solid(cx, cy) || cx < 0 || cx >= layout.Width || cy < 0 || cy >= layout.Height) return -1;
            for (var d = 1; d <= 4; d++)
            {
                var y = cy - d;
                if (y < 0) return 0;
                if (!Solid(cx, y)) return d;
            }
            return 0;
        }

        void BuildMapTexture() => MapTexture = MakeMapTexture(layout);

        /// <summary>The map at 8 px per tile with a 1-px tile grid: street, blocks and bay water (point filtered).</summary>
        public static Texture2D MakeMapTexture(MarketLayout layout)
        {
            const int k = 8;
            var tex = new Texture2D(layout.Width * k, layout.Height * k, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "MarketMap" };
            Color32 street = Palette.Hex(0x4a4f8e), streetGrid = Palette.Hex(0x2c3170);
            Color32 block = Palette.Hex(0x28346a), blockGrid = Palette.Hex(0x071347);
            Color32 bay = Palette.Hex(0x1d2f66);
            var pix = new Color32[tex.width * tex.height];
            for (var x = 0; x < layout.Width; x++)
                for (var y = 0; y < layout.Height; y++)
                {
                    var water = layout.Water[x, y];
                    var solid = layout.Solid[x, y];
                    for (var px = 0; px < k; px++)
                        for (var py = 0; py < k; py++)
                        {
                            var edge = px == 0 || py == k - 1; // left and top edges of the tile
                            pix[(y * k + py) * tex.width + x * k + px] = water ? bay : solid ? (edge ? blockGrid : block) : (edge ? streetGrid : street);
                        }
                }
            tex.SetPixels32(pix);
            tex.Apply(false, true);
            return tex;
        }
    }
}

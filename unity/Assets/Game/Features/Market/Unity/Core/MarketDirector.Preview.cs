using System.Text;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The Editor's way in for captures and quick looks (never part of play): start anywhere, open any screen, hide the
    /// UI and read the state as text. Call it from the Editor in Play mode, e.g.
    /// <c>Game.Market.Unity.MarketPreview.Go(0, 22, 20)</c>, <c>MarketPreview.HideUi(true)</c>, <c>MarketPreview.State()</c>.
    /// </summary>
    public static class MarketPreview
    {
        static MarketDirector D => Object.FindAnyObjectByType<MarketDirector>();

        /// <summary>Skips the title and stands the player in a district (0 Rain Alley, 1 Lantern Steps, 2 Fogline Pier) at a map tile.</summary>
        public static string Go(int district, float tileX, float tileY, string facing = "up")
        {
            D.PreviewGo(district, tileX, tileY, facing);
            return State();
        }

        /// <summary>Opens a screen by its id (Menu, Tasting, Passport, Map, Kiosk, Pause, Finale, DistrictFinale, ArPortal, OrderTray, OrderPortal, MarketCode, CodeEntry) or a restaurant's menu by "menu:&lt;restaurant id&gt;".</summary>
        public static string Open(string screen)
        {
            D.PreviewOpen(screen);
            return State();
        }

        /// <summary>Walks the player for a while with a direction held (x, y in −1..1).</summary>
        public static void Walk(float x, float y, float seconds) => D.PreviewWalk(new Vector2(x, y), seconds);

        /// <summary>Frames a street view for captures. Angle zero faces north; lower tilt brings the view down to the stalls.</summary>
        public static string View(float yaw, float pitch, float distance)
        {
            D.Rig.SetView(yaw, pitch, distance);
            D.Rig.Snap(D.PlayerPosition);
            return State();
        }

        /// <summary>Hides (or shows) every piece of UI, leaving only the world's picture.</summary>
        public static void HideUi(bool hide)
        {
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                if (c.isRootCanvas && c.name != "WorldPicture") c.enabled = !hide;
        }

        public static string State() => D.PreviewState();

        /// <summary>Plays as in a VR headset's browser (PICO and the like): pointer-only teaching, lighter effects on the next market. Null follows the browser.</summary>
        public static string Headset(bool on)
        {
            BrowserDevice.Override = on;
            D.PreviewHeadset();
            return State();
        }

        /// <summary>
        /// Plays in immersive VR with a simulated headset (on) or goes back to the window (off). Pose it with
        /// <see cref="VrHead"/> and <see cref="VrHand"/>; the screen then shows the left eye.
        /// </summary>
        public static string Vr(bool on)
        {
            if (on) XrBridge.Simulate = true;
            if (on != D.InVr) D.ToggleVr();
            return State();
        }

        /// <summary>The simulated headset's head: height in metres and where it looks (yaw right of the space's forward, pitch up).</summary>
        public static void VrHead(float height, float yaw, float pitch)
        {
            XrBridge.Sim.Head = new Vector3(0, height, 0);
            XrBridge.Sim.HeadRotation = Quaternion.Euler(-pitch, yaw, 0);
        }

        /// <summary>Aims a simulated controller (0 left, 1 right) at a point in the tracking space (metres: x right, y up, z forward).</summary>
        public static void VrHand(int hand, float x, float y, float z, float trigger = 0f)
        {
            XrBridge.Sim.Aim(hand, new Vector3(x, y, z));
            XrBridge.Sim.Hands[hand].Trigger = trigger;
        }

        /// <summary>Aims a simulated controller at a pixel of the floating UI panel (1920 × 1080, origin bottom-left).</summary>
        public static string VrAimPanel(int hand, float x, float y, float trigger = 0f)
        {
            var xr = D.Xr;
            var local = xr.LocalPoint(xr.PanelPoint(new Vector2(x, y)));
            VrHand(hand, local.x, local.y, local.z, trigger);
            return local.ToString("0.00");
        }

        /// <summary>Aims a simulated controller at the visible button with this label on the floating UI panel.</summary>
        public static string VrAimButton(int hand, string label, float trigger = 0f)
        {
            foreach (var b in Object.FindObjectsByType<UiButton>(FindObjectsInactive.Exclude))
            {
                if (b.Label == null || b.Label.text != label) continue;
                var p = RectTransformUtility.WorldToScreenPoint(D.Xr.PanelCamera, b.Rect.TransformPoint(b.Rect.rect.center));
                VrAimPanel(hand, p.x, p.y, trigger);
                return p.ToString("0");
            }
            return "no button " + label;
        }

        /// <summary>Aims a simulated controller at a street point (tile x, y, height above the street).</summary>
        public static string VrAimStreet(int hand, float x, float y, float height = 0f, float trigger = 0f)
        {
            var xr = D.Xr;
            var local = xr.LocalPoint(new Vector3(x, y, -height));
            VrHand(hand, local.x, local.y, local.z, trigger);
            return local.ToString("0.00");
        }

        /// <summary>Holds a simulated controller's stick (x right, y forward) and buttons.</summary>
        public static void VrStick(int hand, float x, float y, bool a = false, bool b = false)
        {
            XrBridge.Sim.Hands[hand].Stick = new Vector2(x, y);
            XrBridge.Sim.Hands[hand].A = a;
            XrBridge.Sim.Hands[hand].B = b;
        }

        /// <summary>Saves the left eye's last picture as a PNG (outside Assets/).</summary>
        public static string VrShot(string path)
        {
            var eye = D.Xr != null ? D.Xr.EyePicture(0) : null;
            if (eye == null) return "no eye picture yet";
            var prev = RenderTexture.active;
            RenderTexture.active = eye;
            var tex = new Texture2D(eye.width, eye.height, TextureFormat.RGB24, false, true);
            tex.ReadPixels(new Rect(0, 0, eye.width, eye.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            return path;
        }

        /// <summary>Serves the order holograms over the district's portal table with its first dishes.</summary>
        public static void Holograms() => D.PreviewHolograms();
    }

    public sealed partial class MarketDirector
    {
        Vector2 previewWalk;
        float previewWalkFor;

        public void PreviewGo(int district, float tileX, float tileY, string facing)
        {
            if (Top != null) CloseTop();
            title.Hide();
            title.gameObject.SetActive(false);
            if (!audioMix.Started) audioMix.StartBeds();
            walkHintDone = interactHintDone = lookHintDone = true;
            hints.Show(HintPlate.Kind.None);
            var lay = LayoutOf(MarketDistricts.Ids[district]);
            var face = facing == "down" ? Vector2.down : facing == "left" ? Vector2.left : facing == "right" ? Vector2.right : Vector2.up;
            SwitchDistrict(district, lay.TileToWorld(tileX, tileY), face, false);
            Current = State.Explore;
            moveLocked = false;
        }

        public void PreviewOpen(string screen)
        {
            if (screen.StartsWith("menu:"))
            {
                var r = catalog.Restaurants.Find(x => x.Id == screen.Substring(5));
                if (r != null) OpenRestaurant(r);
                return;
            }
            if (System.Enum.TryParse<OverlayId>(screen, out var id)) Open(id);
        }

        public void PreviewHolograms()
        {
            ClearHolograms();
            var dishes = new System.Collections.Generic.List<DishRecord>();
            foreach (var r in catalog.Restaurants)
                foreach (var dish in r.Dishes)
                    if (dishes.Count < 3) dishes.Add(dish);
            holograms = OrderHolograms.Create(world.FxRoot, world.HologramAnchor, dishes, Models, clock, art);
        }

        public void PreviewHeadset() => keysSeen = false;

        public void PreviewWalk(Vector2 dir, float seconds)
        {
            previewWalk = dir;
            previewWalkFor = seconds;
        }

        /// <summary>The held preview direction, while it lasts.</summary>
        Vector2 PreviewInput(float dt)
        {
            if (previewWalkFor <= 0) return Vector2.zero;
            previewWalkFor -= dt;
            return previewWalk;
        }

        public string PreviewState()
        {
            var sb = new StringBuilder();
            sb.Append("state=").Append(Current);
            sb.Append(" district=").Append(districtId);
            if (world != null)
            {
                var p = world.Player.Feet;
                sb.Append(" player=(").Append(p.x.ToString("0.00")).Append(", ").Append(p.y.ToString("0.00")).Append(')');
            }
            sb.Append(" focus=").Append(focus != null ? focus.Id : "-");
            sb.Append(" top=").Append(Top != null ? Top.GetType().Name : "-");
            sb.Append(" stamps=").Append(progress.Stamps.Count).Append("/7");
            sb.Append(" finds=").Append(progress.Finds.Count).Append('/').Append(MarketProgress.FindTotal);
            sb.Append(" saved=").Append(progress.Tasting.Count);
            sb.Append(" input=").Append(inVr ? "vr" : touchMode ? "touch" : HeadsetPointer ? "headset" : "keys+mouse");
            sb.Append(" vr=").Append(inVr ? "on" : VrAvailable ? "available" : "off");
            if (inVr && xr != null)
                sb.Append(" vrYaw=").Append(xr.Yaw.ToString("0")).Append(" head=(").Append(xr.Head.x.ToString("0.00")).Append(", ")
                    .Append(xr.Head.y.ToString("0.00")).Append(", ").Append((-xr.Head.z).ToString("0.00")).Append(')')
                    .Append(" seated=").Append(options.Seated ? "on" : "off");
            sb.Append(" view=(").Append(rig.Yaw.ToString("0.0")).Append(", ")
                .Append(rig.Pitch.ToString("0.0")).Append(", ").Append(rig.Distance.ToString("0.0")).Append(')');
            return sb.ToString();
        }
    }
}

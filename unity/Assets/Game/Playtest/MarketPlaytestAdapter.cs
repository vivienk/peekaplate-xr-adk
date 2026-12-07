using System;
using System.Collections.Generic;
using Game.Market.Unity;
using Nimble.Playtest;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Playtest
{
    [Serializable]
    public sealed class MarketReadout
    {
        public string state;
        public string overlay;
        public int overlayCount;
        public bool dialogueOpen;
        public string focus;
        public int stamps;
        public int finds;
        public int tasting;
        public string outfit;
        public bool finaleShown;
        public float playerX, playerY;
        public bool touchMode;
        public bool hudVisible;
        public bool touchVisible;
        public bool paused;
        public bool moving;
        public bool hasDestination;
        public string district;
        public int trayLines;
        public int orders;
        public bool holograms;
        public string marketCode;
        public bool moveLocked;
        public float moveX;
        public List<string> visibleText = new List<string>();
    }

    /// <summary>Aims at market objects and HUD parts and reads the session for scenarios.</summary>
    public sealed class MarketPlaytestAdapter : IPlaytestAdapter<MarketReadout>
    {
        static MarketDirector Director => Object.FindAnyObjectByType<MarketDirector>();

        static bool Clear(Vector2 p, bool touch) =>
            p.x > Screen.width * (touch ? 0.45f : 0.06f) && p.x < Screen.width * 0.74f && p.y > Screen.height * 0.06f && p.y < Screen.height * 0.86f;

        static bool OnScreen(Vector2 p, out Vector2 screenPoint)
        {
            screenPoint = p;
            return p.x >= 0 && p.y >= 0 && p.x < Screen.width && p.y < Screen.height;
        }

        public bool TryAim(string target, out Vector2 screenPoint)
        {
            screenPoint = default;
            var d = Director;
            if (d == null || d.World == null) return false;
            if (target.StartsWith("it:"))
            {
                var id = target.Substring(3);
                var it = d.World.Interactables.Find(i => i.Id == id);
                if (it == null) return false;
                var c = float.IsNaN(it.Base) ? (Vector3)it.Hit.center : WorldLook.Lift(it.Hit.center, it.Base);
                var direct = d.Rig.WorldToScreen(c);
                // Clear of the HUD's corners (pause, minimap, counters), where a tap would press them instead.
                if (Clear(direct, d.TouchMode))
                {
                    screenPoint = direct;
                    return true;
                }
                // Out of the closer 3D view: aim at the farthest street point of the way there that is on screen,
                // so repeated taps walk the player toward it as a player would.
                var found = d.World.Paths.Find(d.World.Player.Feet, it.Zone.center, true);
                if (found == null) return false;
                var path = new List<Vector2> { d.World.Player.Feet };
                path.AddRange(found);
                for (var i = path.Count - 1; i >= 1; i--)
                {
                    var a = path[i - 1];
                    var b = path[i];
                    for (var k = 10; k >= 0; k--)
                    {
                        var q = Vector2.Lerp(a, b, k / 10f);
                        var sp = d.Rig.WorldToScreen(q);
                        if (Clear(sp, d.TouchMode) && sp.y > Screen.height * 0.12f)
                        {
                            screenPoint = sp;
                            return true;
                        }
                    }
                }
                return false;
            }
            if (target.StartsWith("body:"))
            {
                // The middle of the thing's own picture, where a player clicks on it.
                var it = d.World.Interactables.Find(i => i.Id == target.Substring(5));
                if (it == null || it.HitSprite == null) return false;
                return OnScreen(d.Rig.WorldToScreen(it.HitSprite.bounds.center), out screenPoint);
            }
            if (target.StartsWith("world:"))
            {
                var p = target.Substring(6).Split(',');
                var w = d.Layout.TileToWorld(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
                return OnScreen(d.Rig.WorldToScreen(w), out screenPoint);
            }
            if (target.StartsWith("ui:"))
            {
                var name = target.Substring(3);
                foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                    if (rt.name == name && rt.gameObject.activeInHierarchy && PlaytestAim.Ui(rt, out screenPoint)) return true;
                return false;
            }
            if (target == "close")
            {
                var top = d.OverlayStack.Count > 0 ? d.OverlayStack[d.OverlayStack.Count - 1].overlay : null;
                if (top == null) return false;
                foreach (var b in top.GetComponentsInChildren<UiButton>())
                    if (b.name == "Close" && b.isActiveAndEnabled) return PlaytestAim.Ui(b.Rect, out screenPoint);
                return false;
            }
            if (target == "action") return PlaytestAim.Ui(d.Touch.ActionRect, out screenPoint);
            if (target == "center") { screenPoint = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); return true; }
            return false;
        }

        public MarketReadout Read()
        {
            var d = Director;
            var r = new MarketReadout();
            if (d == null || d.World == null) return r;
            r.state = d.Current.ToString();
            var stack = d.OverlayStack;
            r.overlayCount = stack.Count;
            r.overlay = stack.Count > 0 ? stack[stack.Count - 1].overlay.GetType().Name : "";
            r.dialogueOpen = d.Dialogue.IsOpen;
            r.focus = d.Focused != null ? d.Focused.Id : "";
            r.stamps = d.Progress.Stamps.Count;
            r.finds = d.Progress.Finds.Count;
            r.tasting = d.Progress.Tasting.Count;
            r.outfit = d.Progress.Coat + "-" + d.Progress.Hat;
            r.finaleShown = d.Progress.FinaleShown;
            r.playerX = d.World.Player.Feet.x;
            r.playerY = d.Layout.Height - d.World.Player.Feet.y;
            r.touchMode = d.TouchMode;
            r.hudVisible = d.Hud != null && d.Hud.gameObject.activeInHierarchy;
            r.touchVisible = d.Touch != null && d.Touch.transform.Find("Touch") != null && d.Touch.transform.Find("Touch").gameObject.activeInHierarchy;
            r.district = d.DistrictId;
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            r.moveLocked = (bool)typeof(MarketDirector).GetField("moveLocked", bf).GetValue(d);
            var mv = (UnityEngine.InputSystem.InputAction)typeof(MarketDirector).GetField("move", bf).GetValue(d);
            r.moveX = mv.ReadValue<Vector2>().x;
            r.trayLines = d.Tray.Count;
            r.orders = d.Progress.OrdersPlaced;
            r.holograms = Object.FindAnyObjectByType<OrderHolograms>() != null;
            r.marketCode = d.CurrentMarketCode();
            r.moving = d.World.Player.Moving;
            r.hasDestination = d.World.Player.HasDestination;
            foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
                if (t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text) && r.visibleText.Count < 40) r.visibleText.Add(t.text);
            return r;
        }
    }
}

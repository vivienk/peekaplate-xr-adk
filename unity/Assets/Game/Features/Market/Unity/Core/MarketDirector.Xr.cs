using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// Immersive VR (WebXR) for headsets such as PICO: the market is seen from the player's own eyes, the UI floats on a
    /// panel in front, and the motion controllers walk (left stick, or room-scale steps), snap-turn (right stick), point
    /// and pull the trigger to use, press A/X to use what is in reach and B/Y to pause or go back. Where VR can't start,
    /// the window mode stays exactly as it was.
    /// </summary>
    public sealed partial class MarketDirector
    {
        const float VrWalkSpeed = 0.5f;          // of the window's walking speed: about 2.6 m/s
        const float VrSnapDegrees = 45f;
        const float VrTeleportRange = 14f;

        XrRig xr;
        bool inVr, vrAct, vrBack;
        Vector2 vrMove;
        bool vrTurnArmed = true;
        Mouse vrMouse;
        bool vrUiPress;
        Vector2 vrPointerPixel = new Vector2(-1000, -1000);
        GameObject vrHover;
        Canvas uiCanvas;
        AudioListener screenListener, vrListener;
        float vrBlinkT = -1f;
        System.Action vrBlinkAction;
        int vrLastVisibility;
        readonly List<RaycastResult> vrHits = new List<RaycastResult>();
        readonly List<(Graphic g, Color c)> vrScrims = new List<(Graphic, Color)>();
        float peoplePush, playerPush, rainFade;
        static readonly int NearId = Shader.PropertyToID("_MkNear");

        public bool InVr => inVr;
        public bool VrAvailable => XrBridge.Supported;
        public bool VrCanLeave => XrBridge.CanLeave;
        public XrRig Xr => xr;

        void VrSetup()
        {
            XrBridge.Init();
            uiCanvas = canvasRt.GetComponent<Canvas>();
            screenListener = FindAnyObjectByType<AudioListener>();
        }

        public void ToggleVr()
        {
            audioMix.Ui("sfx-ui-select");
            if (inVr) XrBridge.Exit();
            else if (XrBridge.State != XrBridge.SessionState.Requesting) XrBridge.Enter();
        }

        public void RecenterVr()
        {
            if (!inVr) return;
            audioMix.Ui("sfx-ui-select");
            xr.Recenter();
        }

        public void SetSeated(bool seated)
        {
            options.Seated = seated;
            if (xr != null) xr.SetSeated(seated);
        }

        /// <summary>Follows the session: starts VR once the headset runs it, leaves it when it ends, explains a refusal.</summary>
        void VrPoll()
        {
            var state = XrBridge.State;
            if (state == XrBridge.SessionState.Running && !inVr) BeginVr();
            else if (state != XrBridge.SessionState.Running && state != XrBridge.SessionState.Requesting && inVr) EndVr();
            if (state == XrBridge.SessionState.Failed) ToastAbove("VR couldn't start here, so the market stays in this window.");
        }

        void BeginVr()
        {
            inVr = true;
            if (xr == null)
            {
                xr = new GameObject("VR").AddComponent<XrRig>();
                xr.transform.SetParent(transform, false);
                vrListener = new GameObject("VrEars").AddComponent<AudioListener>();
                vrListener.transform.SetParent(xr.transform, false);
                vrListener.enabled = false;
            }
            xr.Begin(rig, worldCamera);
            xr.SetSeated(options.Seated);
            // The headset's own frames drive the game: no frame cap.
            Application.targetFrameRate = -1;
            WorldLights.Limit = 40;
            peoplePush = WorldLook.People.GetFloat("_ViewPush");
            playerPush = WorldLook.Player.GetFloat("_ViewPush");
            WorldLook.People.SetFloat("_ViewPush", 0.12f);
            WorldLook.Player.SetFloat("_ViewPush", 0.12f);
            // Things that come within a hand's breadth of the eyes dissolve; rain streaks fade well before the face.
            Shader.SetGlobalVector(NearId, new Vector4(0.14f, 0.45f, 0f, 0f));
            rainFade = WorldLook.Rain.GetFloat("_NearFade");
            WorldLook.Rain.SetFloat("_NearFade", 5f);
            // The panel floats over the street: the full-screen night scrims would only draw a dark slab around it.
            vrScrims.Clear();
            foreach (var g in canvasRt.GetComponentsInChildren<Graphic>(true))
            {
                if (g.name != "Scrim" && g != fade) continue;
                vrScrims.Add((g, g.color));
                var c = g.color;
                c.a = 0f;
                g.color = c;
            }
            rig.SetXr(true);
            UiScreen.Panel = XrRig.PanelPixels;
            uiCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            uiCanvas.worldCamera = xr.PanelCamera;
            uiCanvas.planeDistance = 10f;
            street.GetComponent<Image>().raycastTarget = false;
            street.Release();
            touch.EndStick();
            SetTouchMode(false);
            foreach (var w in worlds) if (w != null) { w.Player.SetHidden(true); w.SetSkyline(true); }
            if (screenListener != null) screenListener.enabled = false;
            vrListener.enabled = true;
            audioMix.SetSpatial(true);
            if (vrMouse == null) vrMouse = InputSystem.AddDevice<Mouse>("VR Pointer");
            vrUiPress = false;
            vrLastVisibility = 0;
            if (Top is PauseOverlay) CloseTop();
            UpdateMetrics();
            Relayout();
            ShowVrHint();
        }

        void EndVr()
        {
            inVr = false;
            xr.End();
            Application.targetFrameRate = 60;
            WorldLights.Limit = 64;
            WorldLook.People.SetFloat("_ViewPush", peoplePush);
            WorldLook.Player.SetFloat("_ViewPush", playerPush);
            Shader.SetGlobalVector(NearId, Vector4.zero);
            WorldLook.Rain.SetFloat("_NearFade", rainFade);
            foreach (var (g, c) in vrScrims) if (g != null) g.color = c;
            vrScrims.Clear();
            UiScreen.Panel = null;
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.worldCamera = null;
            street.GetComponent<Image>().raycastTarget = true;
            rig.SetXr(false);
            foreach (var w in worlds) if (w != null) { w.Player.SetHidden(false); w.SetSkyline(false); }
            rig.Snap(world.Player.Feet);
            vrListener.enabled = false;
            if (screenListener != null) screenListener.enabled = true;
            audioMix.SetSpatial(false);
            if (vrMouse != null)
            {
                InputSystem.RemoveDevice(vrMouse);
                vrMouse = null;
            }
            vrMove = Vector2.zero;
            vrBlinkT = -1f;
            vrBlinkAction = null;
            UpdateMetrics();
            Relayout();
            ToastOver("Back in the window.", art.Icon("headset"), Palette.Ink);
        }

        /// <summary>Reads the headset and the controllers, and turns them into the game's actions for this frame.</summary>
        void VrFrame(float dt)
        {
            VrPoll();
            vrMove = Vector2.zero;
            if (!inVr || !xr.Read()) return;
            var top = Top;

            // The headset's system menu or taking it off pauses, as leaving the browser tab does.
            if (xr.Visibility != 0 && vrLastVisibility == 0 && CanPause()) OpenPause();
            vrLastVisibility = xr.Visibility;

            var left = xr.Hands[0];
            var right = xr.Hands[1];
            vrAct = left.ADown || right.ADown;
            vrBack = left.BDown || right.BDown;
            if (left.StickClickDown || right.StickClickDown) RecenterVr();

            // Left stick walks where the head faces (a right hand alone walks with its stick when there is no left).
            var stick = left.Connected ? left.Stick : Vector2.zero;
            if (stick.magnitude < 0.18f) stick = Vector2.zero;
            if (Current == State.Explore && top == null && vrBlinkT < 0f) vrMove = Vector2.ClampMagnitude(stick, 1f) * VrWalkSpeed;
            if (Current == State.Sitting && stick != Vector2.zero) StandIfSitting();

            // Right stick: snap turns, then it must come back toward the middle.
            var turn = right.Connected ? right.Stick.x : 0f;
            if (vrTurnArmed && Mathf.Abs(turn) > 0.7f)
            {
                vrTurnArmed = false;
                xr.SnapTurn(Mathf.Sign(turn) * VrSnapDegrees);
                audioMix.Ui("sfx-ui-move");
                xr.Haptic(1, 0.2f, 15);
                FinishLookHint();
            }
            else if (Mathf.Abs(turn) < 0.3f) vrTurnArmed = true;

            VrPointer(dt);
        }

        /// <summary>The active hand's ray: the panel's UI first (through a pointer the UI sees as a mouse), else the street.</summary>
        void VrPointer(float dt)
        {
            var hand = xr.Hands[xr.ActiveHand];
            var other = 1 - xr.ActiveHand;
            xr.Point(other, null, Palette.Cream);
            if (!hand.Connected)
            {
                // No controller (hands put down, or hand tracking without a ray): nothing points.
                xr.Point(xr.ActiveHand, null, Palette.Cream);
                xr.Mark(null, false);
                vrUiPress = false;
                if (vrMouse != null) InputSystem.QueueStateEvent(vrMouse, new MouseState { position = new Vector2(-1000, -1000) });
                return;
            }
            var onPanel = xr.PanelHit(hand.Ray, out var pixel, out var panelDistance);
            var overUi = false;
            GameObject hovered = null;
            if (onPanel && EventSystem.current != null)
            {
                var ped = new PointerEventData(EventSystem.current) { position = pixel };
                vrHits.Clear();
                EventSystem.current.RaycastAll(ped, vrHits);
                overUi = vrHits.Count > 0;
                if (overUi)
                {
                    var button = vrHits[0].gameObject.GetComponentInParent<UiButton>();
                    hovered = button != null ? button.gameObject : null;
                }
            }
            if (hovered != null && hovered != vrHover)
            {
                xr.Haptic(xr.ActiveHand, 0.12f, 12);
                // The pink highlighter follows the ray, so the button the trigger will press is the one marked.
                var b = hovered.GetComponent<UiButton>();
                var top = Top;
                if (top != null && b != null)
                {
                    foreach (var item in top.Focus.Items)
                        if (item == b) { top.Focus.Set(b); break; }
                }
                else if (Current == State.Title && b != null) title.FocusButton(b);
            }
            vrHover = hovered;

            if (hand.TriggerDown)
            {
                if (overUi) vrUiPress = true;
                else VrWorldSelect(hand.Ray);
                xr.Haptic(xr.ActiveHand, 0.3f, 20);
            }
            if (!hand.TriggerHeld) vrUiPress = false;

            // The UI's pointer: over the panel it follows the ray; held, it keeps dragging past the panel's edge.
            if (onPanel) vrPointerPixel = pixel;
            else if (!vrUiPress) vrPointerPixel = new Vector2(-1000, -1000);
            if (vrMouse != null)
            {
                var state = new MouseState { position = vrPointerPixel };
                state = state.WithButton(MouseButton.Left, vrUiPress);
                if (onPanel && Mathf.Abs(hand.Stick.y) > 0.3f) state.scroll = new Vector2(0, hand.Stick.y * 900f * dt);
                InputSystem.QueueStateEvent(vrMouse, state);
            }

            // What the ray shows: the panel point, a thing to use (gold), or a teleport mark on the street.
            Vector2? mark = null;
            var markOk = false;
            Vector3? end = null;
            var tint = Palette.Cream;
            var panelEnd = false;
            if (onPanel && (overUi || Top != null || Current == State.Title || Current == State.Dialogue))
            {
                end = hand.Ray.GetPoint(panelDistance);
                panelEnd = true;
                if (overUi) tint = Palette.Lamp;
            }
            else if ((Current == State.Explore || Current == State.Sitting) && Top == null)
            {
                var target = RayTarget(hand.Ray, out var onStreet, out var wp, out var streetDistance, out var block);
                if (target != null)
                {
                    tint = Palette.Lamp;
                    var at = target.TryHitBy(hand.Ray, out var d) ? d : streetDistance;
                    end = hand.Ray.GetPoint(Mathf.Min(at, 30f));
                }
                else if (onStreet && block >= streetDistance)
                {
                    end = hand.Ray.GetPoint(streetDistance);
                    markOk = world.IsStreet(wp) && Vector2.Distance(wp, world.Player.Feet) <= VrTeleportRange && !VrCrowded(wp);
                    mark = wp;
                    tint = markOk ? Palette.Cream : Palette.Hex(0xe0414f);
                }
                else if (block < 30f) end = hand.Ray.GetPoint(block);
            }
            else if (onPanel)
            {
                end = hand.Ray.GetPoint(panelDistance);
                panelEnd = true;
            }
            xr.Point(xr.ActiveHand, end, tint, panelEnd);
            xr.Mark(mark, markOk);
        }

        /// <summary>The trigger on the world: use the thing pointed at (blinking over to it), or blink to a street spot.</summary>
        void VrWorldSelect(Ray ray)
        {
            if (Current == State.Title) { ArmTitle(); return; }
            if (Current == State.Dialogue) { dialogue.Advance(); return; }
            if (Current == State.Sitting) { StandIfSitting(); return; }
            if (Current != State.Explore || Top != null || vrBlinkT >= 0f) return;
            var target = RayTarget(ray, out var onStreet, out var wp, out var streetDistance, out var block);
            if (target != null)
            {
                // Already in reach: use it where you stand.
                if (focus == target)
                {
                    Interact(target);
                    return;
                }
                var goal = ApproachPoint(target);
                var path = world.Paths.Find(world.Player.Feet, goal, true);
                if (path != null)
                {
                    var end = VrStandOff(path, target);
                    VrBlink(() =>
                    {
                        world.Player.Teleport(end);
                        UpdateFocus();
                        Interact(target);
                    });
                    return;
                }
            }
            if (!onStreet) return;
            var ok = block >= streetDistance && world.IsStreet(wp) && Vector2.Distance(wp, world.Player.Feet) <= VrTeleportRange
                && !VrCrowded(wp) && world.Paths.Find(world.Player.Feet, wp) != null;
            if (!ok)
            {
                audioMix.Play("sfx-bump", 1f, 0f, true);
                xr.Haptic(xr.ActiveHand, 0.6f, 60);
                return;
            }
            if (hints.Showing == HintPlate.Kind.Walk) { walkHintDone = true; hints.Hide(); }
            VrBlink(() => world.Player.Teleport(wp));
        }

        /// <summary>The street footprint of a thing that stands up (a person, an ad, a sign), where the eyes would end up inside it.</summary>
        static bool Footprint(Interactable it, out Rect foot)
        {
            foot = default;
            if (float.IsNaN(it.Base) || it.Kind == InteractKind.Puddle || it.Kind == InteractKind.Bench) return false;
            foot = new Rect(it.Hit.xMin - 0.35f, it.Base - 0.6f, it.Hit.width + 0.7f, 1.2f);
            return true;
        }

        /// <summary>True where a hop would put the eyes inside something standing in the street.</summary>
        bool VrCrowded(Vector2 at)
        {
            foreach (var it in world.Interactables)
                if (it.Kind != InteractKind.Restaurant && Footprint(it, out var foot) && foot.Contains(at)) return true;
            return false;
        }

        /// <summary>
        /// Where to stand to use a thing in VR: its approach point, unless that is inside the thing itself (an ad, a
        /// person, a sign), then the last point of the way there that is clear of it, so the eyes see it from in front.
        /// </summary>
        Vector2 VrStandOff(List<Vector2> path, Interactable target)
        {
            var end = path[path.Count - 1];
            if (target.Kind == InteractKind.Restaurant || !Footprint(target, out var foot)) return end;
            var start = world.Player.Feet;
            // Far enough back that the whole of it fits in view (an ad is two tiles wide).
            var clear = Mathf.Max(0.9f, target.Hit.width * 0.75f);
            for (var i = path.Count - 1; i >= 0; i--)
            {
                var a = i > 0 ? path[i - 1] : start;
                var b = path[i];
                for (var k = 10; k >= 0; k--)
                {
                    var p = Vector2.Lerp(a, b, k / 10f);
                    if (!foot.Contains(p) && Vector2.Distance(p, new Vector2(target.Hit.center.x, target.Base)) >= clear) return p;
                }
            }
            return start;
        }

        /// <summary>A note shown even over the title card (it sits above everything until the next ordinary toast).</summary>
        void ToastAbove(string text)
        {
            toasts.transform.SetAsLastSibling();
            rotate.transform.SetAsLastSibling();
            toasts.Show(text, art.Icon("headset"), Palette.Ink);
        }

        /// <summary>A quick blink to black and back, with the move made while the eyes are covered.</summary>
        void VrBlink(System.Action atDark)
        {
            if (!inVr) { atDark(); return; }
            if (vrBlinkT >= 0f) return;
            vrBlinkT = 0f;
            vrBlinkAction = atDark;
            audioMix.Play("sfx-step-wet", 0.8f, 0.05f, true, "sfx-step-wet-1");
        }

        /// <summary>Places the head over the player's feet, poses the world for the eyes and sets the fades.</summary>
        void VrPlace(float dt)
        {
            if (!xr.HasFrame) return;
            var blink = 0f;
            if (vrBlinkT >= 0f)
            {
                var was = vrBlinkT;
                vrBlinkT += dt;
                const float half = 0.09f;
                if (was < half && vrBlinkT >= half && vrBlinkAction != null)
                {
                    var a = vrBlinkAction;
                    vrBlinkAction = null;
                    a();
                }
                blink = vrBlinkT < half ? vrBlinkT / half : 1f - (vrBlinkT - half) / 0.14f;
                if (vrBlinkT >= half + 0.14f) vrBlinkT = -1f;
            }
            var travel = fade.gameObject.activeSelf ? fade.canvasRenderer.GetAlpha() : 0f;
            xr.Fade = Mathf.Clamp01(Mathf.Max(blink, travel));
            var walking = world.Player.Moving && vrMove != Vector2.zero;
            xr.ReducedMotion = options.ReducedMotion;
            xr.Vignette = Mathf.MoveTowards(xr.Vignette, walking ? 1f : 0f, dt / (walking ? 0.15f : 0.3f));
            xr.Modal = Top != null || Current == State.Title || Current == State.Dialogue || dialogue.IsOpen;
            xr.Place(world.Player.Feet, dt);
            rig.XrPose(xr.Head, xr.Facing, world.Player.Feet, xr.PanelCentre, xr.PanelFov);
            vrListener.transform.SetPositionAndRotation(xr.Head, xr.HeadRotation);
        }

        bool vrHintShown;

        /// <summary>The first time in VR, the first-moment hints teach the controllers again.</summary>
        void ShowVrHint()
        {
            if (vrHintShown) return;
            vrHintShown = true;
            walkHintDone = interactHintDone = lookHintDone = false;
            walkMoved = 0;
            if (Current == State.Explore && Top == null) hints.Show(HintPlate.Kind.Walk);
        }
    }
}

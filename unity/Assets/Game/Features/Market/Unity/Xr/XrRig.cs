using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The market seen through a VR headset. The tracking space stands on the street where the player is, so walking in
    /// the room walks the player (with the street's collisions) and the head is always over the player's feet. Each eye
    /// draws the 3D pixel-art street at the window's pixel size per degree, with its own wet-street mirror, then the
    /// floating UI panel, the controllers, their rays and the comfort vignette are drawn over it at the headset's full
    /// resolution, and both pictures go to the headset.
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public sealed class XrRig : MonoBehaviour
    {
        /// <summary>Street tiles per real metre: eye height lands at the market people's heads.</summary>
        public const float WorldPerMeter = 0.85f;
        public const int OverlayLayer = 30;
        /// <summary>The panel's UI is drawn at about the headset's own pixels per degree, so thin print stays solid.</summary>
        public static readonly Vector2Int PanelPixels = new Vector2Int(1280, 720);
        /// <summary>Eye-picture pixels per degree of view, about the window's own (270 lines over its field of view).</summary>
        const float PixelsPerDegree = 7f;
        // Menus come up large in front; the street HUD rides low, like a dashboard below the view of the street.
        const float MenuWidth = 2.1f, MenuDistance = 1.5f, MenuDrop = 0.1f;
        const float HudWidth = 1.7f, HudDistance = 1.35f, HudDrop = 0.55f;
        const float StandingEye = 1.55f;

        public sealed class Hand
        {
            public bool Connected;
            public Vector3 Position;
            public Quaternion Rotation = Quaternion.identity;
            public Vector3 GripPosition;
            public Quaternion GripRotation = Quaternion.identity;
            public float Trigger, Squeeze;
            public Vector2 Stick;
            public bool A, B, StickClick;
            public bool TriggerHeld, TriggerDown, TriggerUp, ADown, BDown, StickClickDown;
            public Ray Ray;
            internal Transform Model, Beam, Dot;
            internal Material BeamMat, DotMat;
        }

        public readonly Hand[] Hands = { new Hand(), new Hand() };
        public int ActiveHand { get; private set; } = 1;

        readonly float[] block = new float[XrBridge.FrameSize];
        public bool HasFrame { get; private set; }
        /// <summary>The tracking space's turn on the street, in degrees (snap turns add to it).</summary>
        public float Yaw { get; private set; }
        /// <summary>Metres added under the head: seated players see the market from standing height.</summary>
        float seatLift;
        public bool Seated { get; private set; }
        bool floorKnown, needsLift = true;
        Vector3 headLocal, lastHeadLocal;
        Quaternion headLocalRot = Quaternion.identity;
        bool haveLast;
        int lastResets = -1;
        public int Visibility { get; private set; }
        public int TargetFps { get; private set; }

        public Vector3 Head { get; private set; }
        public Quaternion HeadRotation { get; private set; } = Quaternion.identity;
        /// <summary>The street direction the head faces.</summary>
        public Vector2 Facing { get; private set; } = Vector2.up;
        /// <summary>How far the head moved over the street since the last frame (room-scale walking).</summary>
        public Vector2 RoomStep { get; private set; }

        Quaternion space = Quaternion.identity;
        Vector3 origin;
        CameraRig view;
        readonly Camera[] eyes = new Camera[2];
        readonly Camera[] overlays = new Camera[2];
        Camera mirrorCam, uiCam;
        readonly RenderTexture[] low = new RenderTexture[2], mirrors = new RenderTexture[2], full = new RenderTexture[2];
        readonly int[] fullIds = new int[2];
        readonly Material[] presents = new Material[2];
        readonly Vector4[] viewports = new Vector4[2];
        readonly Matrix4x4[] projections = new Matrix4x4[2];
        readonly Vector3[] eyePos = new Vector3[2];
        readonly Quaternion[] eyeRot = new Quaternion[2];
        public RenderTexture UiTexture { get; private set; }
        public Camera PanelCamera => uiCam;
        Transform panel, vignette, fade, marker;
        Material panelMat, vignetteMat, fadeMat, markerMat, mirrorView;
        float panelYaw;
        bool panelPlaced;
        float panelFollow;
        public Vector3 PanelCentre { get; private set; }
        public float PanelFov { get; private set; } = 30f;
        public bool Running { get; private set; }

        /// <summary>Set by the game each frame: a menu, dialogue or title is up (the panel comes to the front).</summary>
        public bool Modal;
        /// <summary>0..1: the comfort vignette while the stick walks.</summary>
        public float Vignette;
        /// <summary>0..1: black over both eyes (teleports, district travel).</summary>
        public float Fade;
        public bool ReducedMotion;

        static readonly int ReflTexId = Shader.PropertyToID("_MkReflTex");
        static readonly int TexelId = Shader.PropertyToID("_TexelSize");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        float ToWorld => WorldPerMeter;

        public void Begin(CameraRig rig, Camera world)
        {
            view = rig;
            WorldLook.Load();
            var shader = Resources.Load<Shader>("Market/Xr/XrOverlay");
            var mask = world.cullingMask & ~(1 << OverlayLayer);
            if (eyes[0] == null)
            {
                for (var e = 0; e < 2; e++)
                {
                    eyes[e] = MakeCamera("Eye" + e, mask);
                    eyes[e].clearFlags = CameraClearFlags.SolidColor;
                    eyes[e].transparencySortMode = TransparencySortMode.Perspective;
                    overlays[e] = MakeCamera("EyeOverlay" + e, 1 << OverlayLayer);
                    overlays[e].clearFlags = CameraClearFlags.Depth;
                    presents[e] = new Material(WorldLook.Present) { name = "XrPresent" + e };
                    presents[e].SetFloat("_GammaOut", 1f);
                }
                mirrorCam = MakeCamera("EyeMirror", mask & ~(1 << WorldLook.FlatLayer));
                mirrorCam.clearFlags = CameraClearFlags.SolidColor;
                mirrorCam.backgroundColor = Palette.Hex(0x0b0a24);
                mirrorCam.farClipPlane = 30f;

                UiTexture = new RenderTexture(PanelPixels.x, PanelPixels.y, 24, RenderTextureFormat.ARGB32)
                {
                    name = "VrPanel", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4,
                };
                UiTexture.Create();
                uiCam = new GameObject("VrPanelCamera").AddComponent<Camera>();
                uiCam.transform.SetParent(transform, false);
                uiCam.transform.SetPositionAndRotation(new Vector3(-5000f, -5000f, 0f), Quaternion.identity);
                uiCam.orthographic = true;
                uiCam.orthographicSize = 5f;
                uiCam.nearClipPlane = 0.1f;
                uiCam.farClipPlane = 50f;
                uiCam.clearFlags = CameraClearFlags.SolidColor;
                uiCam.backgroundColor = new Color(0, 0, 0, 0);
                uiCam.cullingMask = (1 << 0) | (1 << 5);
                uiCam.allowHDR = false;
                uiCam.allowMSAA = false;
                uiCam.targetTexture = UiTexture;
                uiCam.depth = -50;

                panelMat = Overlay(shader, "VrPanel", 3000, UiTexture);
                panelMat.SetFloat("_Unpremultiply", 1f);
                panel = MakeMesh("Panel", XrMeshes.Quad(), panelMat).transform;
                vignetteMat = Overlay(shader, "VrVignette", 2900, XrMeshes.VignetteTexture());
                vignette = MakeMesh("Vignette", XrMeshes.Quad(), vignetteMat).transform;
                fadeMat = Overlay(shader, "VrFade", 3400, Texture2D.whiteTexture);
                fade = MakeMesh("Fade", XrMeshes.Quad(), fadeMat).transform;
                markerMat = Overlay(shader, "VrMarker", 3050, Texture2D.whiteTexture);
                marker = MakeMesh("TeleportMark", XrMeshes.TeleportMark(), markerMat).transform;
                var controller = XrMeshes.Controller();
                var controllerMat = new Material(WorldLook.Bodies) { name = "VrController" };
                controllerMat.SetFloat("_NearKeep", 1f);
                for (var h = 0; h < 2; h++)
                {
                    var hand = Hands[h];
                    // The controllers are part of the street's picture: pixel-rendered, lit by the neon and mirrored in the wet stones.
                    var model = MakeMesh(h == 0 ? "LeftController" : "RightController", h == 0 ? XrMeshes.Mirror(controller) : controller, controllerMat);
                    model.layer = 0;
                    hand.Model = model.transform;
                    hand.BeamMat = Overlay(shader, "VrRay", 3200, Texture2D.whiteTexture);
                    hand.BeamMat.SetFloat("_NearFade", 0.1f * WorldPerMeter);
                    hand.Beam = MakeMesh("Ray", XrMeshes.Beam(), hand.BeamMat).transform;
                    hand.DotMat = Overlay(shader, "VrReticle", 3300, Texture2D.whiteTexture);
                    hand.Dot = MakeMesh("Reticle", XrMeshes.Reticle(), hand.DotMat).transform;
                }
                mirrorView = new Material(shader) { name = "VrSpectator" };
                mirrorView.SetFloat("_Out", 1f);
            }
            uiCam.enabled = true;
            Running = true;
            haveLast = false;
            panelPlaced = false;
            needsLift = true;
            lastResets = -1;
            gameObject.SetActive(true);
        }

        public void End()
        {
            Running = false;
            HasFrame = false;
            if (uiCam != null) uiCam.enabled = false;
            gameObject.SetActive(false);
        }

        Camera MakeCamera(string name, int mask)
        {
            var c = new GameObject(name).AddComponent<Camera>();
            c.transform.SetParent(transform, false);
            c.enabled = false;
            c.cullingMask = mask;
            c.allowHDR = false;
            c.allowMSAA = false;
            c.nearClipPlane = 0.04f;
            c.farClipPlane = 90f;
            return c;
        }

        static Material Overlay(Shader shader, string name, int queue, Texture tex)
        {
            var m = new Material(shader) { name = name, renderQueue = queue, mainTexture = tex };
            return m;
        }

        GameObject MakeMesh(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.layer = OverlayLayer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // ---------- tracking ----------

        /// <summary>Reads this frame's headset data. False when the frame isn't the headset's (the page's own frame).</summary>
        public bool Read()
        {
            HasFrame = Running && XrBridge.Read(block);
            if (!HasFrame) return false;
            var d = block;
            Visibility = (int)d[12];
            floorKnown = d[13] > 0.5f;
            TargetFps = (int)d[14];
            headLocal = new Vector3(d[4], d[5], d[6]);
            headLocalRot = Norm(new Quaternion(d[7], d[8], d[9], d[10]));
            var resets = (int)d[11];
            for (var e = 0; e < 2; e++)
            {
                var o = XrBridge.Views + e * XrBridge.ViewStride;
                var m = new Matrix4x4();
                for (var c = 0; c < 4; c++) m.SetColumn(c, new Vector4(d[o + c * 4], d[o + c * 4 + 1], d[o + c * 4 + 2], d[o + c * 4 + 3]));
                projections[e] = m;
                eyePos[e] = new Vector3(d[o + 16], d[o + 17], d[o + 18]);
                eyeRot[e] = Norm(new Quaternion(d[o + 19], d[o + 20], d[o + 21], d[o + 22]));
                viewports[e] = new Vector4(d[o + 23], d[o + 24], d[o + 25], d[o + 26]);
                if (d[o + 27] < 0.5f && e == 1)
                {
                    // A single view (a flat preview): both eyes see it.
                    projections[1] = projections[0];
                    eyePos[1] = eyePos[0];
                    eyeRot[1] = eyeRot[0];
                    viewports[1] = viewports[0];
                }
            }
            for (var h = 0; h < 2; h++)
            {
                var o = XrBridge.Hands + h * XrBridge.HandStride;
                var hand = Hands[h];
                var wasTrigger = hand.TriggerHeld;
                var wasA = hand.A;
                var wasB = hand.B;
                var wasClick = hand.StickClick;
                hand.Connected = d[o] > 0.5f;
                hand.Position = new Vector3(d[o + 1], d[o + 2], d[o + 3]);
                hand.Rotation = Norm(new Quaternion(d[o + 4], d[o + 5], d[o + 6], d[o + 7]));
                hand.GripPosition = new Vector3(d[o + 8], d[o + 9], d[o + 10]);
                hand.GripRotation = Norm(new Quaternion(d[o + 11], d[o + 12], d[o + 13], d[o + 14]));
                hand.Trigger = d[o + 15];
                hand.Squeeze = d[o + 16];
                hand.Stick = new Vector2(d[o + 17], d[o + 18]);
                hand.A = d[o + 19] > 0.5f;
                hand.B = d[o + 20] > 0.5f;
                hand.StickClick = d[o + 21] > 0.5f;
                // The trigger clicks past 0.55 and lets go under 0.35, so a resting finger never double-clicks.
                hand.TriggerHeld = hand.Connected && (wasTrigger ? hand.Trigger > 0.35f : hand.Trigger > 0.55f);
                hand.TriggerDown = hand.TriggerHeld && !wasTrigger;
                hand.TriggerUp = !hand.TriggerHeld && wasTrigger;
                hand.ADown = hand.A && !wasA;
                hand.BDown = hand.B && !wasB;
                hand.StickClickDown = hand.StickClick && !wasClick;
                if (hand.TriggerDown) ActiveHand = h;
                // The ray from last frame's placement of the space; Place() refreshes it once the player has moved.
                hand.Ray = new Ray(WorldPoint(hand.Position), space * hand.Rotation * Vector3.forward);
            }
            if (!Hands[ActiveHand].Connected && Hands[1 - ActiveHand].Connected) ActiveHand = 1 - ActiveHand;

            // Room-scale steps: how far the head moved over the floor, turned onto the street.
            RoomStep = Vector2.zero;
            if (haveLast && resets == lastResets)
            {
                var step = headLocal - lastHeadLocal;
                step.y = 0;
                if (step.magnitude < 0.5f) RoomStep = (Vector2)(Turn() * step) * ToWorld;
            }
            if (resets != lastResets && lastResets >= 0) needsLift = true;
            lastResets = resets;
            lastHeadLocal = headLocal;
            haveLast = true;
            if (needsLift) Recenter();
            return true;
        }

        static Quaternion Norm(Quaternion q)
        {
            var m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return m < 1e-5f ? Quaternion.identity : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }

        /// <summary>The tracking space's rotation: its +y is the street's up (−z), its +z the street direction at <see cref="Yaw"/>.</summary>
        Quaternion Turn() => Quaternion.AngleAxis(Yaw, Vector3.back) * Quaternion.LookRotation(Vector3.up, Vector3.back);

        public void SnapTurn(float degrees)
        {
            Yaw = Mathf.Repeat(Yaw + degrees, 360f);
            panelYaw = Mathf.Repeat(panelYaw + degrees, 360f);
        }

        public void SetSeated(bool seated)
        {
            Seated = seated;
            needsLift = true;
        }

        /// <summary>Recenters: the eye height is set again (seated, or a headset without a floor) and the panel comes in front.</summary>
        public void Recenter()
        {
            needsLift = false;
            seatLift = Seated || !floorKnown ? Mathf.Max(0f, StandingEye - headLocal.y) : 0f;
            panelPlaced = false;
        }

        /// <summary>Stands the tracking space so the head is over the player's feet, and places everything that follows the head.</summary>
        public void Place(Vector2 feet, float dt)
        {
            space = Turn();
            var flat = new Vector3(headLocal.x, 0, headLocal.z);
            origin = new Vector3(feet.x, feet.y, 0f) - space * flat * ToWorld + Vector3.back * (seatLift * ToWorld);
            Head = WorldPoint(headLocal);
            HeadRotation = space * headLocalRot;
            var fwd = HeadRotation * Vector3.forward;
            var f2 = new Vector2(fwd.x, fwd.y);
            if (f2.sqrMagnitude < 0.01f)
            {
                var up = HeadRotation * Vector3.up;
                f2 = new Vector2(-up.x, -up.y) * Mathf.Sign(fwd.z);
            }
            if (f2.sqrMagnitude > 1e-6f) Facing = f2.normalized;

            for (var h = 0; h < 2; h++)
            {
                var hand = Hands[h];
                hand.Ray = new Ray(WorldPoint(hand.Position), space * hand.Rotation * Vector3.forward);
            }
            PlacePanel(dt);
        }

        public Vector3 WorldPoint(Vector3 local) => origin + space * local * ToWorld;

        /// <summary>A street point in the tracking space's metres (previews and playtests aim with it).</summary>
        public Vector3 LocalPoint(Vector3 world) => Quaternion.Inverse(space) * (world - origin) / ToWorld;

        /// <summary>A panel pixel (origin bottom-left) as a street point.</summary>
        public Vector3 PanelPoint(Vector2 pixel) =>
            panel.TransformPoint(new Vector3(pixel.x / PanelPixels.x - 0.5f, pixel.y / PanelPixels.y - 0.5f, 0f));

        float HeadYaw => Mathf.Atan2(Facing.x, Facing.y) * Mathf.Rad2Deg;

        bool wasModal;

        void PlacePanel(float dt)
        {
            var headYaw = HeadYaw;
            // A menu, dialogue or the title comes up right in front of wherever the player looks.
            if (Modal && !wasModal) panelPlaced = false;
            wasModal = Modal;
            var off = Mathf.DeltaAngle(panelYaw, headYaw);
            if (!panelPlaced) { panelYaw = headYaw; panelPlaced = true; panelFollow = 0; }
            else if (Mathf.Abs(off) > (Modal ? 32f : 40f)) panelFollow = 1f;
            if (panelFollow > 0)
            {
                // The panel turns after the head lazily and stops once it is roughly in front again.
                panelYaw = Mathf.MoveTowardsAngle(panelYaw, headYaw, Mathf.Max(60f, Mathf.Abs(off) * 3f) * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(panelYaw, headYaw)) < 4f) panelFollow = 0;
            }
            var a = panelYaw * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
            var eyeHeight = -Head.z;
            var drop = (Modal ? MenuDrop : HudDrop) * ToWorld;
            var reach = (Modal ? MenuDistance : HudDistance) * ToWorld;
            var centre = new Vector3(Head.x, Head.y, 0f) + dir * reach + Vector3.back * (eyeHeight - drop);
            PanelCentre = centre;
            var width = (Modal ? MenuWidth : HudWidth) * ToWorld;
            var height = width * PanelPixels.y / PanelPixels.x;
            panel.SetPositionAndRotation(centre, Quaternion.LookRotation(centre - Head, Vector3.back));
            panel.localScale = new Vector3(width, height, 1f);
            PanelFov = 2f * Mathf.Atan(height * 0.5f / Vector3.Distance(Head, centre)) * Mathf.Rad2Deg;
        }

        /// <summary>Where a ray meets the floating panel, in panel pixels (origin bottom-left).</summary>
        public bool PanelHit(Ray ray, out Vector2 pixel, out float distance)
        {
            pixel = default;
            distance = 0;
            var plane = new Plane(panel.forward, panel.position);
            if (!plane.Raycast(ray, out distance) || distance <= 0) return false;
            var p = panel.InverseTransformPoint(ray.GetPoint(distance));
            if (Mathf.Abs(p.x) > 0.5f || Mathf.Abs(p.y) > 0.5f) return false;
            pixel = new Vector2((p.x + 0.5f) * PanelPixels.x, (p.y + 0.5f) * PanelPixels.y);
            return true;
        }

        // ---------- pointers ----------

        /// <summary>Draws a hand's ray to <paramref name="end"/> with a reticle there (null: a short idle ray, no reticle).</summary>
        public void Point(int h, Vector3? end, Color tint, bool onPanel = false)
        {
            var hand = Hands[h];
            var on = hand.Connected && Running && hand.Ray.direction.sqrMagnitude > 0.5f;
            hand.Model.gameObject.SetActive(on);
            hand.Beam.gameObject.SetActive(on);
            hand.Dot.gameObject.SetActive(on && end.HasValue);
            if (!on) return;
            var grip = WorldPoint(hand.GripPosition);
            hand.Model.SetPositionAndRotation(grip, space * hand.GripRotation);
            hand.Model.localScale = Vector3.one * ToWorld;
            var length = end.HasValue ? Vector3.Distance(hand.Ray.origin, end.Value) : 0.35f * ToWorld;
            hand.Beam.SetPositionAndRotation(hand.Ray.origin, Quaternion.LookRotation(hand.Ray.direction, HeadRotation * Vector3.up));
            hand.Beam.localScale = new Vector3(ToWorld, ToWorld, Mathf.Max(0.01f, length));
            var beam = tint;
            beam.a *= end.HasValue ? 0.85f : 0.4f;
            hand.BeamMat.SetColor(ColorId, beam);
            if (!end.HasValue) return;
            var dist = Vector3.Distance(Head, end.Value);
            hand.Dot.SetPositionAndRotation(end.Value, Quaternion.LookRotation(end.Value - Head, Vector3.back));
            hand.Dot.localScale = Vector3.one * Mathf.Max(0.008f, dist * (onPanel ? 0.0055f : 0.012f));
            hand.DotMat.SetColor(ColorId, tint);
        }

        /// <summary>The teleport mark on the street (null hides it).</summary>
        public void Mark(Vector2? at, bool ok)
        {
            marker.gameObject.SetActive(at.HasValue && Running);
            if (!at.HasValue) return;
            marker.SetPositionAndRotation(new Vector3(at.Value.x, at.Value.y, -0.02f), Quaternion.identity);
            marker.localScale = Vector3.one * 0.42f;
            markerMat.SetColor(ColorId, ok ? Palette.Lamp : Palette.Hex(0xe0414f));
        }

        public void Haptic(int hand, float strength, int ms) => XrBridge.Pulse(hand, strength, ms);

        // ---------- drawing ----------

        void LateUpdate()
        {
            if (!Running || !HasFrame || view == null) return;
            // Head-locked pieces: the vignette tightens while the stick walks; the fade covers both eyes.
            vignette.gameObject.SetActive(Vignette > 0.01f);
            vignette.SetPositionAndRotation(Head + HeadRotation * Vector3.forward * (0.25f * ToWorld), HeadRotation);
            vignette.localScale = new Vector3(0.95f, 0.95f, 1f) * ToWorld;
            vignetteMat.SetColor(ColorId, new Color(0, 0, 0, Mathf.Clamp01(Vignette) * (ReducedMotion ? 1f : 0.85f)));
            fade.gameObject.SetActive(Fade > 0.001f);
            fade.SetPositionAndRotation(Head + HeadRotation * Vector3.forward * (0.12f * ToWorld), HeadRotation);
            fade.localScale = new Vector3(2f, 2f, 1f) * ToWorld;
            fadeMat.SetColor(ColorId, new Color(0.03f, 0.02f, 0.08f, Mathf.Clamp01(Fade)));

            var flip = Matrix4x4.Scale(new Vector3(1, 1, -1));
            var sky = WorldLights.Sky;
            for (var e = 0; e < 2; e++)
            {
                Size(e);
                var eye = eyes[e];
                eye.transform.SetPositionAndRotation(WorldPoint(eyePos[e]), space * eyeRot[e]);
                eye.projectionMatrix = projections[e];
                eye.backgroundColor = sky;
                eye.targetTexture = low[e];

                // The wet street's mirror for this eye: the same view flipped under the street, without the street.
                mirrorCam.transform.position = flip.MultiplyPoint(eye.transform.position);
                mirrorCam.worldToCameraMatrix = eye.worldToCameraMatrix * flip;
                mirrorCam.projectionMatrix = projections[e];
                mirrorCam.targetTexture = mirrors[e];
                GL.invertCulling = true;
                try { mirrorCam.Render(); }
                finally { GL.invertCulling = false; }
                Shader.SetGlobalTexture(ReflTexId, mirrors[e]);
                eye.Render();

                Graphics.Blit(low[e], full[e], presents[e]);
                var over = overlays[e];
                over.transform.SetPositionAndRotation(eye.transform.position, eye.transform.rotation);
                over.projectionMatrix = projections[e];
                over.targetTexture = full[e];
                over.Render();
            }
            XrBridge.Submit(full[0], full[1], fullIds[0], fullIds[1]);
            view.ShowEye(full[0], mirrorView);
        }

        /// <summary>Keeps an eye's three pictures at the sizes the headset asks for this frame.</summary>
        void Size(int e)
        {
            var vp = viewports[e];
            var w = Mathf.Max(64, Mathf.RoundToInt(vp.z));
            var h = Mathf.Max(64, Mathf.RoundToInt(vp.w));
            var p = projections[e];
            var up = (1f + p.m12) / p.m11;
            var down = (1f - p.m12) / p.m11;
            var fov = (Mathf.Atan(Mathf.Abs(up)) + Mathf.Atan(Mathf.Abs(down))) * Mathf.Rad2Deg;
            var lh = Mathf.Clamp(Mathf.RoundToInt(fov * PixelsPerDegree), 300, 900);
            var lw = Mathf.Max(64, Mathf.RoundToInt(lh * w / (float)h));
            if (full[e] == null || full[e].width != w || full[e].height != h)
            {
                Release(full[e]);
                full[e] = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "VrEye" + e, filterMode = FilterMode.Bilinear, useMipMap = false,
                };
                full[e].Create();
                fullIds[e] = (int)full[e].GetNativeTexturePtr();
            }
            if (low[e] == null || low[e].width != lw || low[e].height != lh)
            {
                Release(low[e]);
                Release(mirrors[e]);
                low[e] = new RenderTexture(lw, lh, 24, RenderTextureFormat.ARGB32)
                {
                    name = "VrEyePixels" + e, filterMode = FilterMode.Point, useMipMap = false,
                };
                low[e].Create();
                var mk = BrowserDevice.LowPower ? 2 : 1;
                mirrors[e] = new RenderTexture(Mathf.Max(1, lw / (mk * 2)), Mathf.Max(1, lh / (mk * 2)), 24, RenderTextureFormat.ARGB32)
                {
                    name = "VrEyeMirror" + e, filterMode = FilterMode.Bilinear, useMipMap = false,
                };
                mirrors[e].Create();
                presents[e].SetVector(TexelId, new Vector4(lw, lh, 1f / lw, 1f / lh));
            }
        }

        static void Release(RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
        }

        /// <summary>The last finished picture of an eye (captures and checks).</summary>
        public RenderTexture EyePicture(int e) => full[e];

        void OnDestroy()
        {
            for (var e = 0; e < 2; e++)
            {
                Release(low[e]);
                Release(mirrors[e]);
                Release(full[e]);
            }
            if (UiTexture != null) UiTexture.Release();
        }
    }
}

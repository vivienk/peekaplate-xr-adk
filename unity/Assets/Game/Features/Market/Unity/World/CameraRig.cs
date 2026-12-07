using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// Player-controlled perspective camera. The orbit stays centred on the street the player is walking,
    /// and the picture is rendered at low resolution for the market's pixel style.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        const float OverviewPitch = 42f;
        const float OverviewDistance = 21f;
        const float FieldOfView = 35f;
        const float MinPitch = 9f, MaxPitch = 64f;
        const float MinDistance = 7.5f, MaxDistance = 26f;
        const float NearClip = 0.18f;

        public Camera Cam;
        IReadOnlyList<StorefrontView> storefronts = System.Array.Empty<StorefrontView>();
        Vector2 pos, vel;
        float desiredYaw, desiredPitch = OverviewPitch, desiredDistance = OverviewDistance;
        float yaw, pitch = OverviewPitch, distance = OverviewDistance;
        float arm = 1f;
        Vector2 forward = Vector2.up;
        Vector4 cut;
        public float Yaw => yaw;
        public float Pitch => pitch;
        public float Distance => distance;
        public Quaternion Billboard { get; private set; } = WorldLook.Billboard;
        /// <summary>Screen pixels per low-res pixel.</summary>
        public int Scale { get; private set; } = 4;
        RenderTexture target, mirror;
        Camera mirrorCam;
        static readonly int ReflTexId = Shader.PropertyToID("_MkReflTex");
        static readonly int WetId = Shader.PropertyToID("_MkWet");
        RawImage present;
        Camera clearCam;
        Vector2 feet;

        static readonly int PlayerId = Shader.PropertyToID("_MkPlayer");
        static readonly int TexelId = Shader.PropertyToID("_TexelSize");
        static readonly int CutId = Shader.PropertyToID("_MkCutParams");
        static readonly int ForwardId = Shader.PropertyToID("_MkViewForward");

        public void Init(Camera cam)
        {
            WorldLook.Load();
            Cam = cam;
            cam.orthographic = false;
            cam.fieldOfView = FieldOfView;
            cam.nearClipPlane = NearClip;
            cam.farClipPlane = 90f;
            cam.backgroundColor = Palette.Hex(0x070614);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.transparencySortMode = TransparencySortMode.Perspective;
            cam.cullingMask |= 1 << WorldLook.FlatLayer;

            // Something must clear the real screen now that the world draws into its own small picture.
            clearCam = new GameObject("ScreenClear").AddComponent<Camera>();
            clearCam.transform.SetParent(transform, false);
            clearCam.cullingMask = 0;
            clearCam.clearFlags = CameraClearFlags.SolidColor;
            clearCam.backgroundColor = Color.black;
            clearCam.depth = cam.depth - 1;

            // The wet street's mirror: the same view flipped under the street, without the street itself.
            mirrorCam = new GameObject("StreetMirror").AddComponent<Camera>();
            mirrorCam.transform.SetParent(transform, false);
            mirrorCam.enabled = false;
            mirrorCam.cullingMask = cam.cullingMask & ~(1 << WorldLook.FlatLayer);
            mirrorCam.clearFlags = CameraClearFlags.SolidColor;
            mirrorCam.backgroundColor = Palette.Hex(0x0b0a24);
            mirrorCam.allowHDR = false;
            mirrorCam.allowMSAA = false;
            Shader.SetGlobalFloat(WetId, 0.62f);

            var canvasGo = new GameObject("WorldPicture");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1000;
            present = new GameObject("Picture").AddComponent<RawImage>();
            present.transform.SetParent(canvasGo.transform, false);
            present.raycastTarget = false;
            present.material = WorldLook.Present;
            var rt = present.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            UpdateTarget();
        }

        void UpdateTarget()
        {
            var w = Mathf.Max(1, UiScreen.Width);
            var h = Mathf.Max(1, UiScreen.Height);
            Scale = Mathf.Max(1, Mathf.RoundToInt(h / 270f));
            var tw = Mathf.CeilToInt(w / (float)Scale);
            var th = Mathf.CeilToInt(h / (float)Scale);
            var crop = new Rect(0, 0, w / (float)(tw * Scale), h / (float)(th * Scale));
            if (target != null && target.width == tw && target.height == th)
            {
                if (!Xr) present.uvRect = crop;
                return;
            }
            if (target != null)
            {
                Cam.targetTexture = null;
                target.Release();
                Destroy(target);
            }
            target = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "WorldPixels", useMipMap = false };
            target.Create();
            if (mirror != null)
            {
                mirror.Release();
                Destroy(mirror);
            }
            var mk = BrowserDevice.LowPower ? 2 : 1;
            mirror = new RenderTexture(Mathf.Max(1, tw / mk), Mathf.Max(1, th / mk), 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "StreetMirror", useMipMap = false };
            mirror.Create();
            mirrorCam.targetTexture = mirror;
            Shader.SetGlobalTexture(ReflTexId, mirror);
            Cam.targetTexture = target;
            Cam.aspect = tw / (float)th;
            if (Xr) return;
            present.texture = target;
            // The picture is a whole number of screen pixels per texel; crop the overhang on the right and top.
            present.uvRect = crop;
            WorldLook.Present.SetVector(TexelId, new Vector4(tw, th, 1f / tw, 1f / th));
        }

        /// <summary>True while a VR headset draws the market from the player's own eyes: no orbit, no cutaway.</summary>
        public bool Xr { get; private set; }

        /// <summary>Hands the view to a VR headset (or takes it back). The screen then shows one eye for anyone watching.</summary>
        public void SetXr(bool on)
        {
            if (Xr == on) return;
            Xr = on;
            Cam.enabled = !on;
            if (on)
            {
                Shader.SetGlobalVector(CutId, Vector4.zero);
                foreach (var shop in storefronts)
                {
                    shop.Clearing = false;
                    shop.FadeTo(1f, 1f);
                }
                return;
            }
            present.material = WorldLook.Present;
            present.texture = target;
            UpdateTarget();
            Shader.SetGlobalTexture(ReflTexId, mirror);
            WorldLook.Present.SetVector(TexelId, new Vector4(target.width, target.height, 1f / target.width, 1f / target.height));
        }

        /// <summary>Shows a VR eye's picture on the screen, cropped to fill it.</summary>
        public void ShowEye(Texture eye, Material material)
        {
            present.texture = eye;
            present.material = material;
            var eyeAspect = eye.width / (float)Mathf.Max(1, eye.height);
            var screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (screenAspect >= eyeAspect)
            {
                var f = eyeAspect / screenAspect;
                present.uvRect = new Rect(0, (1 - f) * 0.5f, 1, f);
            }
            else
            {
                var f = screenAspect / eyeAspect;
                present.uvRect = new Rect((1 - f) * 0.5f, 0, f, 1);
            }
        }

        /// <summary>
        /// In VR: sprites stand upright facing the viewer, the lights nearest where they look are lit, and the (unrendered)
        /// camera looks from the head at the floating UI panel, so world points map onto the panel's pixels.
        /// </summary>
        public void XrPose(Vector3 head, Vector2 facing, Vector2 at, Vector3 panelCentre, float panelFov)
        {
            UpdateTarget();
            feet = at;
            pos = at;
            vel = Vector2.zero;
            if (facing.sqrMagnitude > 1e-6f) forward = facing.normalized;
            yaw = desiredYaw = Mathf.Repeat(Mathf.Atan2(forward.x, forward.y) * Mathf.Rad2Deg, 360f);
            Billboard = Quaternion.AngleAxis(yaw, Vector3.back) * WorldLook.Stand;
            Cam.transform.SetPositionAndRotation(head, Quaternion.LookRotation(panelCentre - head, Vector3.back));
            Cam.fieldOfView = panelFov;
            WorldLights.Focus = new Vector3(at.x + forward.x * 3f, at.y + forward.y * 3f, -1f);
            Shader.SetGlobalVector(PlayerId, new Vector4(at.x, at.y, -0.8f, 0f));
            Shader.SetGlobalVector(ForwardId, new Vector4(forward.x, forward.y, 0, 0));
            Shader.SetGlobalVector(CutId, Vector4.zero);
            Cam.backgroundColor = WorldLights.Sky;
        }

        internal void SetStorefronts(IReadOnlyList<StorefrontView> views) => storefronts = views;

        public bool Turn(float around, float tilt)
        {
            var next = Mathf.Clamp(desiredPitch + tilt, MinPitch, MaxPitch);
            if (around == 0 && Mathf.Approximately(next, desiredPitch)) return false;
            desiredYaw = Mathf.Repeat(desiredYaw + around, 360f);
            desiredPitch = next;
            return true;
        }

        /// <summary>Positive zoom brings the view closer, by an equal proportion at any distance.</summary>
        public bool Zoom(float amount)
        {
            var next = Mathf.Clamp(desiredDistance * Mathf.Exp(-amount), MinDistance, MaxDistance);
            if (Mathf.Approximately(next, desiredDistance)) return false;
            desiredDistance = next;
            return true;
        }

        public void SetView(float around, float tilt, float radius)
        {
            desiredYaw = Mathf.Repeat(around, 360f);
            desiredPitch = Mathf.Clamp(tilt, MinPitch, MaxPitch);
            desiredDistance = Mathf.Clamp(radius, MinDistance, MaxDistance);
        }

        public void ResetView() => SetView(0f, OverviewPitch, OverviewDistance);

        public Vector2 ToStreetDirection(Vector2 input) => new Vector2(
            forward.y * input.x + forward.x * input.y,
            -forward.x * input.x + forward.y * input.y);

        public int FacingRow(Vector2 facing)
        {
            var x = facing.x * forward.y - facing.y * forward.x;
            var y = Vector2.Dot(facing, forward);
            if (Mathf.Abs(x) > Mathf.Abs(y)) return x > 0 ? 3 : 2;
            return y > 0 ? 1 : 0;
        }

        public void Snap(Vector2 target)
        {
            UpdateTarget();
            if (Xr) { feet = pos = target; return; }
            feet = target;
            pos = target;
            vel = Vector2.zero;
            AdvanceView(1f);
            Apply(1f);
        }

        public void Follow(Vector2 target, Vector2 lookDir, bool reducedMotion, float dt)
        {
            UpdateTarget();
            feet = target;
            var goal = target + (reducedMotion ? Vector2.zero : lookDir * (12f / 16f));
            if (dt > 0) pos = Vector2.SmoothDamp(pos, goal, ref vel, 0.15f, Mathf.Infinity, dt);
            AdvanceView(reducedMotion ? 1f : 1f - Mathf.Exp(-dt * 18f));
            Apply(reducedMotion ? 1f : 1f - Mathf.Exp(-dt * 7f));
        }

        void AdvanceView(float t)
        {
            yaw = Mathf.Repeat(Mathf.LerpAngle(yaw, desiredYaw, t), 360f);
            pitch = Mathf.Lerp(pitch, desiredPitch, t);
            distance = Mathf.Lerp(distance, desiredDistance, t);
            var angle = yaw * Mathf.Deg2Rad;
            forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Billboard = Quaternion.AngleAxis(yaw, Vector3.back) * Quaternion.Euler(-90f + pitch * (24f / OverviewPitch), 0f, 0f);
        }

        void Apply(float recover)
        {
            var elevated = Mathf.InverseLerp(MinPitch, OverviewPitch, pitch);
            var lead = Mathf.Lerp(0.32f, 1.8f, elevated) * Mathf.InverseLerp(2f, OverviewDistance, distance);
            var focus = pos + forward * lead;
            var look = new Vector3(focus.x, focus.y, Mathf.Lerp(-1.04f, 0f, elevated));
            var angle = pitch * Mathf.Deg2Rad;
            var rise = Mathf.Sin(angle);
            var span = Mathf.Cos(angle);
            var back = new Vector3(-forward.x * span, -forward.y * span, -rise) * distance;
            var chest = new Vector3(feet.x, feet.y, -0.8f);
            var offset = look + back - chest;
            var length = offset.magnitude;
            var ray = new Ray(chest, offset / length);
            // Farther walls can shorten the orbit. A shop right behind the player fades instead,
            // so turning near a counter can keep the requested angle and a clear view of the street.
            var clear = length;
            foreach (var shop in storefronts)
            {
                var hit = float.PositiveInfinity;
                var hits = !shop.Bounds.Contains(chest) && shop.Bounds.IntersectRay(ray, out hit) && hit < length;
                shop.Clearing = hits && hit < (shop.Clearing ? 5.3f : 4.6f);
                shop.FadeTo(shop.Clearing ? 0f : 1f, shop.Clearing ? Mathf.Min(1f, recover * 3f) : recover);
                if (hits && !shop.Clearing) clear = Mathf.Min(clear, hit - 0.35f);
            }
            var free = clear / length;
            arm = free < arm ? free : Mathf.Lerp(arm, free, recover);
            var position = chest + offset * arm;
            var horizontal = Vector2.Distance(position, feet);
            // Aim a little above the player so signs and upper floors stay in the picture at a low angle.
            var lift = Mathf.Lerp(1.05f, 0.82f, elevated);
            var aim = Vector3.Lerp(chest, look, arm) + Vector3.back * Mathf.Lerp(0.26f, lift, arm);
            Cam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position, Vector3.back));
            Cam.fieldOfView = FieldOfView + 22f * Mathf.SmoothStep(0f, 1f, 1f - arm);
            WorldLights.Focus = Vector3.Lerp(chest, look, 0.65f);

            var halfView = Vector3.Distance(position, chest) * Mathf.Tan(Cam.fieldOfView * Mathf.Deg2Rad * 0.5f) * Cam.aspect;
            var cutWidth = Mathf.Max(3.4f, halfView * Mathf.Lerp(0.68f, 1.15f, elevated));
            Shader.SetGlobalVector(PlayerId, new Vector4(chest.x, chest.y, chest.z, 0f));
            Shader.SetGlobalVector(ForwardId, new Vector4(forward.x, forward.y, 0, 0));
            cut = new Vector4(Mathf.Lerp(0.14f, 0.30f, elevated), cutWidth, horizontal + 3.5f, horizontal + 6f);
            Shader.SetGlobalVector(CutId, cut);
            Cam.backgroundColor = WorldLights.Sky;
        }

        void OnPreCull()
        {
            if (mirrorCam == null || mirror == null) return;
            // Mirror the view in the street plane (z = 0) and draw what stands above it upside down.
            var flip = Matrix4x4.Scale(new Vector3(1, 1, -1));
            mirrorCam.worldToCameraMatrix = Cam.worldToCameraMatrix * flip;
            mirrorCam.projectionMatrix = Cam.projectionMatrix;
            mirrorCam.transform.position = flip.MultiplyPoint(Cam.transform.position);
            GL.invertCulling = true;
            try { mirrorCam.Render(); }
            finally { GL.invertCulling = false; }
        }

        /// <summary>A world point in screen pixels (origin bottom-left), as the UI places things.</summary>
        public Vector2 WorldToScreen(Vector3 world)
        {
            TryWorldToScreen(world, out var screen);
            return screen;
        }

        public bool TryWorldToScreen(Vector3 world, out Vector2 screen)
        {
            var vp = Cam.WorldToViewportPoint(world);
            screen = new Vector2(vp.x * target.width * Scale, vp.y * target.height * Scale);
            return vp.z >= NearClip;
        }

        public Ray ScreenRay(Vector2 screen) =>
            Cam.ViewportPointToRay(new Vector3(screen.x / (target.width * Scale), screen.y / (target.height * Scale), 0));

        /// <summary>The street below a ray. Upward rays and the horizon have no walking destination.</summary>
        public bool TryStreetPoint(Ray ray, out Vector2 point, out float distance)
        {
            distance = ray.direction.z > 0.0001f ? -ray.origin.z / ray.direction.z : float.PositiveInfinity;
            point = default;
            if (distance < 0f || distance > Cam.farClipPlane) return false;
            point = ray.GetPoint(distance);
            return true;
        }

        /// <summary>Finds an intervening city facade, using the same foreground corridor as the rendered blocks.</summary>
        public float FirstBlockOnRay(MarketWorld world, Ray ray, float limit)
        {
            const float stride = 0.16f;
            for (var t = 0f; t < limit; t += stride)
            {
                var p = ray.GetPoint(t);
                var h = world.BlockHeight(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (-p.z <= 0.12f || -p.z >= h) continue;
                if (Xr) return t; // no cutaway in VR: every block stands at its full height

                var delta = feet - (Vector2)p;
                var along = Vector2.Dot(delta, forward);
                var across = Mathf.Abs(delta.x * forward.y - delta.y * forward.x);
                var width = cut.y + Mathf.Max(0, along) * 0.24f;
                var nearSide = Smooth(-0.75f, -0.10f, along);
                var farSide = 1f - Smooth(cut.z, cut.w, along);
                var sides = 1f - Smooth(width, width + 2.2f, across);
                var ceiling = cut.x + (1f - nearSide * farSide * sides) * 14f;
                if (-p.z < ceiling - 0.08f) return t;
            }
            return float.PositiveInfinity;
        }

        static float Smooth(float from, float to, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        void OnDestroy()
        {
            if (target != null) target.Release();
            if (mirror != null) mirror.Release();
        }
    }

    /// <summary>Rain falling through the 3D street around the camera, a little slanted by the wind, with splashes on the cobbles.</summary>
    public sealed class RainFx : MonoBehaviour
    {
        SpriteRenderer[] drops;
        float[] speeds;
        CameraRig rig;
        MarketClock clock;
        Sprite[] splash;
        float splashTimer;
        System.Func<Vector2, bool> isStreet;
        Vector3 fall;
        Quaternion drawnRotation;
        public int Count = 180;
        const float Top = 11f;

        public void Init(MarketArt art, CameraRig r, MarketClock c, System.Func<Vector2, bool> street, bool phone)
        {
            rig = r;
            clock = c;
            isStreet = street;
            splash = art.Frames("world/fx/rain-splash", 8, 4);
            var streak = art.Single("world/fx/rain-streak", 0.5f, 0.5f);
            drops = new SpriteRenderer[180];
            speeds = new float[180];
            Count = phone ? 110 : 180;
            var rot = Quaternion.AngleAxis(-12f, Vector3.up) * WorldLook.Stand;
            drawnRotation = rot;
            fall = rot * Vector3.down;
            for (var i = 0; i < drops.Length; i++)
            {
                var go = new GameObject("Drop");
                go.transform.SetParent(transform, false);
                go.transform.rotation = rot;
                go.transform.localScale = new Vector3(1f, 1.6f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = streak;
                sr.sharedMaterial = WorldLook.Rain;
                sr.color = new Color(0.75f, 0.85f, 1f, 0.55f);
                sr.sortingOrder = Order.Rain;
                drops[i] = sr;
                speeds[i] = Random.Range(260f, 320f) / 16f;
                Place(i, true);
            }
        }

        void Place(int i, bool anywhere)
        {
            var f = WorldLights.Focus;
            var x = f.x + Random.Range(-15f, 15f);
            var y = f.y + Random.Range(-11f, 13f);
            var z = anywhere ? -Random.Range(0f, Top) : -Top - Random.Range(0f, 2f);
            drops[i].transform.position = new Vector3(x, y, z);
        }

        void Update()
        {
            var n = clock.ReducedMotion ? 40 : Count;
            var dt = clock.Dt;
            var f = WorldLights.Focus;
            var rotation = rig.Billboard * Quaternion.Euler(0, 0, -12f);
            if (rotation != drawnRotation)
            {
                drawnRotation = rotation;
                foreach (var drop in drops) drop.transform.rotation = rotation;
            }
            for (var i = 0; i < drops.Length; i++)
            {
                var on = i < n;
                if (drops[i].enabled != on) drops[i].enabled = on;
                if (!on) continue;
                var p = drops[i].transform.position + fall * speeds[i] * dt;
                if (p.z > 0 || Mathf.Abs(p.x - f.x) > 16f || p.y < f.y - 12f || p.y > f.y + 14f)
                {
                    Place(i, false);
                    continue;
                }
                drops[i].transform.position = p;
            }
            if (dt <= 0) return;
            // A long stall (or a broken clock) must not spawn a flood of splashes.
            splashTimer = Mathf.Max(splashTimer - Mathf.Min(dt, 0.25f), -0.25f);
            while (splashTimer <= 0)
            {
                splashTimer += clock.ReducedMotion ? 0.1f : 0.035f;
                var pt = new Vector2(f.x + Random.Range(-12f, 12f), f.y + Random.Range(-7f, 9f));
                pt = new Vector2(Mathf.Round(pt.x * 16) / 16, Mathf.Round(pt.y * 16) / 16);
                if (isStreet(pt)) OneShot.Play(transform, clock, splash, pt, 0.06f, Order.Decal + 5);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Game.Market.Unity
{
    /// <summary>
    /// The installed-app headset (a native PICO app through OpenXR, or any Unity XR plug-in): fills the same frame block
    /// as <c>WebXr.jslib</c> from Unity's XR input and display, and puts the rig's finished eye pictures on the headset
    /// through a presenter camera. It is active only while an XR display runs, so the browser build and the Editor
    /// without a headset never use it. See <c>NimbleFox/Headset/NATIVE-PICO.md</c>.
    /// </summary>
    public static class DeviceXr
    {
        /// <summary>Must match the rig's eye cameras, whose projections come from here.</summary>
        const float Near = 0.04f, Far = 90f;

        static readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        static readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        static readonly List<InputDevice> devices = new List<InputDevice>();
        static readonly List<InputFeatureUsage> usages = new List<InputFeatureUsage>();
        static readonly Camera[] cameras = new Camera[32];
        static readonly InputDevice[] hands = new InputDevice[2];
        static readonly InputFeatureUsage<Vector3>[] pointerPos = new InputFeatureUsage<Vector3>[2];
        static readonly InputFeatureUsage<Quaternion>[] pointerRot = new InputFeatureUsage<Quaternion>[2];
        static readonly InputFeatureUsage<float>[] gestureValue = new InputFeatureUsage<float>[2];
        static readonly InputFeatureUsage<bool>[] gestureButton = new InputFeatureUsage<bool>[2];
        static readonly InputFeatureUsage<float>[] graspValue = new InputFeatureUsage<float>[2];
        static readonly bool[] hasPointer = new bool[2];
        static readonly bool[] isHand = new bool[2];
        static InputDevice head;
#if !UNITY_WEBGL || UNITY_EDITOR
        static int activeFrame = -1;
        static bool active;
#endif
        static bool hooked, warned;
        static int resets;
        static DevicePresenter presenter;

        /// <summary>True while a headset's XR display runs this app.</summary>
        public static bool Active
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                if (activeFrame == Time.frameCount) return active;
                activeFrame = Time.frameCount;
                SubsystemManager.GetSubsystems(displays);
                active = false;
                foreach (var d in displays) active |= d.running;
                return active;
#endif
            }
        }

        public static void Init()
        {
            if (hooked || !Active) return;
            hooked = true;
            SubsystemManager.GetSubsystems(inputs);
            foreach (var input in inputs)
            {
                // Standing play needs the real floor; the rig lifts the eyes itself where only a seated origin exists.
                input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                input.trackingOriginUpdated += _ => resets++;
            }
        }

        static bool FloorKnown()
        {
            SubsystemManager.GetSubsystems(inputs);
            foreach (var input in inputs)
                if (input.running && input.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor) return true;
            return false;
        }

        static float RefreshRate()
        {
            foreach (var d in displays)
                if (d.running && d.TryGetDisplayRefreshRate(out var hz) && hz > 1f) return hz;
            return 72f;
        }

        static void FindDevices()
        {
            if (!head.isValid)
            {
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
                head = devices.Count > 0 ? devices[0] : default;
            }
            for (var h = 0; h < 2; h++)
            {
                if (hands[h].isValid) continue;
                var side = h == 0 ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right;
                InputDevices.GetDevicesWithCharacteristics(side | InputDeviceCharacteristics.Controller, devices);
                hands[h] = devices.Count > 0 ? devices[0] : default;
                // PICO exposes tracked hands as a separate XR input device when hand tracking is enabled.
                // Keep controller selection first, then fall back to the corresponding hand so the same
                // pointer/pose path drives the market UI in either interaction mode.
                if (!hands[h].isValid)
                {
                    InputDevices.GetDevicesWithCharacteristics(side | InputDeviceCharacteristics.HandTracking, devices);
                    hands[h] = devices.Count > 0 ? devices[0] : default;
                }
                if (!hands[h].isValid)
                {
                    InputDevices.GetDevicesWithCharacteristics(side | InputDeviceCharacteristics.TrackedDevice, devices);
                    hands[h] = devices.Count > 0 ? devices[0] : default;
                }
                hasPointer[h] = false;
                isHand[h] = hands[h].isValid && (hands[h].characteristics & InputDeviceCharacteristics.HandTracking) != 0;
                if (!hands[h].isValid || !hands[h].TryGetFeatureUsages(usages)) continue;
                // OpenXR's aim pose (the ray the system draws); plug-ins name it differently, so match loosely.
                foreach (var u in usages)
                {
                    var n = u.name.ToLowerInvariant();
                    if (!n.Contains("pointer")) continue;
                    if (n.Contains("position") && u.type == typeof(Vector3)) pointerPos[h] = u.As<Vector3>();
                    if (n.Contains("rotation") && u.type == typeof(Quaternion)) { pointerRot[h] = u.As<Quaternion>(); hasPointer[h] = true; }
                    if ((n.Contains("pointeractivatevalue") || n.Contains("pinchvalue") || n.Contains("pinchstrengthindex")) && u.type == typeof(float)) gestureValue[h] = u.As<float>();
                    if ((n.Contains("pointeractivated") || n.Contains("pinchtouched") || n.Contains("indexpressed")) && u.type == typeof(bool)) gestureButton[h] = u.As<bool>();
                    if (n.Contains("graspvalue") && u.type == typeof(float)) graspValue[h] = u.As<float>();
                }
                if (hasPointer[h] && pointerPos[h].name == null) hasPointer[h] = false;
            }
        }

        /// <summary>Fills the frame block as <c>WebXr.jslib</c> does; false until the head is tracked.</summary>
        public static bool Fill(float[] d)
        {
            System.Array.Clear(d, 0, d.Length);
            if (!Active) return false;
            Init();
            Present().Sweep();
            FindDevices();
            if (!head.isValid) return false;
            if (!head.TryGetFeatureValue(CommonUsages.centerEyePosition, out var headPos))
                head.TryGetFeatureValue(CommonUsages.devicePosition, out headPos);
            if (!head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var headRot))
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out headRot);
            var w = Mathf.Max(64, XRSettings.eyeTextureWidth);
            var h = Mathf.Max(64, XRSettings.eyeTextureHeight);
            d[0] = 1;
            d[1] = 2;
            d[2] = w * 2;
            d[3] = h;
            Put(d, 4, headPos, headRot);
            d[11] = resets;
            // The system menu or the proximity sensor takes focus away: the game pauses as when a browser tab is hidden.
            var present = !head.TryGetFeatureValue(CommonUsages.userPresence, out var on) || on;
            d[12] = !present ? 2 : Application.isFocused ? 0 : 1;
            d[13] = FloorKnown() ? 1 : 0;
            d[14] = RefreshRate();
            var cam = presenter.Cam;
            for (var e = 0; e < 2; e++)
            {
                var o = XrBridge.Views + e * XrBridge.ViewStride;
                var proj = cam.stereoEnabled
                    ? cam.GetStereoProjectionMatrix(e == 0 ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right)
                    : Matrix4x4.zero;
                // Before the first stereo frame the matrix can be empty: a plain 100° view stands in for a frame or two.
                if (Mathf.Approximately(proj.m00, 0f) || Mathf.Approximately(proj.m11, 0f))
                    proj = Matrix4x4.Perspective(100f, w / (float)h, Near, Far);
                for (var c = 0; c < 4; c++)
                    for (var r = 0; r < 4; r++)
                        d[o + c * 4 + r] = proj[r, c];
                var posUsage = e == 0 ? CommonUsages.leftEyePosition : CommonUsages.rightEyePosition;
                var rotUsage = e == 0 ? CommonUsages.leftEyeRotation : CommonUsages.rightEyeRotation;
                if (!head.TryGetFeatureValue(posUsage, out var eyePos))
                    eyePos = headPos + headRot * new Vector3((e == 0 ? -0.5f : 0.5f) * 0.064f, 0f, 0f);
                if (!head.TryGetFeatureValue(rotUsage, out var eyeRot)) eyeRot = headRot;
                Put(d, o + 16, eyePos, eyeRot);
                d[o + 23] = e * w;
                d[o + 24] = 0;
                d[o + 25] = w;
                d[o + 26] = h;
                d[o + 27] = 1;
            }
            for (var i = 0; i < 2; i++)
            {
                var hand = hands[i];
                if (!hand.isValid) continue;
                var o = XrBridge.Hands + i * XrBridge.HandStride;
                hand.TryGetFeatureValue(CommonUsages.devicePosition, out var gripPos);
                hand.TryGetFeatureValue(CommonUsages.deviceRotation, out var gripRot);
                var rayPos = gripPos;
                var rayRot = gripRot;
                if (hasPointer[i])
                {
                    hand.TryGetFeatureValue(pointerPos[i], out rayPos);
                    hand.TryGetFeatureValue(pointerRot[i], out rayRot);
                }
                // A plug-in that doesn't report tracking counts a found controller as connected.
                var known = hand.TryGetFeatureValue(CommonUsages.isTracked, out var tracked);
                d[o] = !known || tracked ? 1 : 0;
                Put(d, o + 1, rayPos, rayRot);
                Put(d, o + 8, gripPos, gripRot);
                var trigger = 0f;
                var squeeze = 0f;
                if (!isHand[i])
                {
                    hand.TryGetFeatureValue(CommonUsages.trigger, out trigger);
                    hand.TryGetFeatureValue(CommonUsages.grip, out squeeze);
                }
                else
                {
                    // PICO hand devices expose pinch/select instead of controller trigger/grip usages.
                    if (gestureValue[i].name != null) hand.TryGetFeatureValue(gestureValue[i], out trigger);
                    if (gestureButton[i].name != null && hand.TryGetFeatureValue(gestureButton[i], out var pressed))
                        trigger = pressed ? 1f : 0f;
                    if (graspValue[i].name != null) hand.TryGetFeatureValue(graspValue[i], out squeeze);
                }
                hand.TryGetFeatureValue(CommonUsages.primary2DAxis, out var stick);
                hand.TryGetFeatureValue(CommonUsages.primaryButton, out var a);
                hand.TryGetFeatureValue(CommonUsages.secondaryButton, out var b);
                hand.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out var click);
                d[o + 15] = trigger;
                d[o + 16] = squeeze;
                d[o + 17] = stick.x;
                d[o + 18] = stick.y;
                d[o + 19] = a ? 1 : 0;
                d[o + 20] = b ? 1 : 0;
                d[o + 21] = click ? 1 : 0;
                d[o + 22] = 1;
            }
            return true;
        }

        /// <summary>Hands the rig's two finished eye pictures to the headset's next frame.</summary>
        public static bool Submit(RenderTexture left, RenderTexture right)
        {
            if (!Active) return false;
            var p = Present();
            p.Left = left;
            p.Right = right;
            if (p.RightPresenter != null)
            {
                p.RightPresenter.Left = left;
                p.RightPresenter.Right = right;
            }
            return true;
        }

        public static void Pulse(int hand, float strength, int ms)
        {
            if (hand < 0 || hand > 1 || !hands[hand].isValid) return;
            hands[hand].SendHapticImpulse(0u, Mathf.Clamp01(strength), ms / 1000f);
        }

        /// <summary>Leaves the app: an installed app has no window to go back to.</summary>
        public static void Quit() => Application.Quit();

        static DevicePresenter Present()
        {
            if (presenter != null) return presenter;
            if (XRSettings.stereoRenderingMode != XRSettings.StereoRenderingMode.MultiPass && !warned)
            {
                warned = true;
                Debug.LogWarning("Peekaplate VR: set the XR plug-in's stereo render mode to Multi Pass (NimbleFox/Headset/NATIVE-PICO.md).");
            }
            var go = new GameObject("HeadsetPresenter");
            Object.DontDestroyOnLoad(go);
            var cam = go.AddComponent<Camera>();
            ConfigurePresenterCamera(cam, StereoTargetEyeMask.Left);
            presenter = go.AddComponent<DevicePresenter>();
            presenter.Cam = cam;
            presenter.Copy = new Material(Resources.Load<Shader>("Market/Xr/XrDevicePresent")) { name = "XrDevicePresent" };
            // The rig's pictures are gamma-encoded (the browser's layer wants that); a linear project's eye buffers decode them.
            presenter.Copy.SetFloat("_Decode", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f);

            // PICO's Android runtime can invoke a single OnRenderImage callback for the left eye when one
            // camera targets Both. Use one explicit camera per eye so the right-eye render texture cannot be
            // silently replaced by the left texture.
            var rightGo = new GameObject("HeadsetPresenterRight");
            Object.DontDestroyOnLoad(rightGo);
            var rightCam = rightGo.AddComponent<Camera>();
            ConfigurePresenterCamera(rightCam, StereoTargetEyeMask.Right);
            var rightPresenter = rightGo.AddComponent<DevicePresenter>();
            rightPresenter.Cam = rightCam;
            rightPresenter.RightEye = true;
            rightPresenter.Copy = new Material(Resources.Load<Shader>("Market/Xr/XrDevicePresent")) { name = "XrDevicePresentRight" };
            rightPresenter.Copy.SetFloat("_Decode", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f);
            presenter.RightPresenter = rightPresenter;
            return presenter;
        }

        static void ConfigurePresenterCamera(Camera cam, StereoTargetEyeMask eye)
        {
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = Near;
            cam.farClipPlane = Far;
            cam.depth = 100;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.stereoTargetEye = eye;
        }

        static void Put(float[] d, int o, Vector3 p, Quaternion q)
        {
            d[o] = p.x; d[o + 1] = p.y; d[o + 2] = p.z;
            d[o + 3] = q.x; d[o + 4] = q.y; d[o + 5] = q.z; d[o + 6] = q.w;
        }

        /// <summary>The only camera the headset shows: each eye's pass copies that eye's finished picture.</summary>
        sealed class DevicePresenter : MonoBehaviour
        {
            public Camera Cam;
            public DevicePresenter RightPresenter;
            public Material Copy;
            public RenderTexture Left, Right;
            public bool RightEye;

            /// <summary>Every other screen camera stays off the headset (the window's clear and views are not drawn there).</summary>
            public void Sweep()
            {
                var n = Camera.GetAllCameras(cameras);
                for (var i = 0; i < n; i++)
                {
                    var c = cameras[i];
                    if (c != Cam && (RightPresenter == null || c != RightPresenter.Cam) && c.targetTexture == null && c.stereoTargetEye != StereoTargetEyeMask.None)
                        c.stereoTargetEye = StereoTargetEyeMask.None;
                }
            }

            void OnRenderImage(RenderTexture src, RenderTexture dst)
            {
                var eye = RightEye ? Right : Left;
                if (eye == null) Graphics.Blit(src, dst);
                else Graphics.Blit(eye, dst, Copy);
            }
        }
    }
}

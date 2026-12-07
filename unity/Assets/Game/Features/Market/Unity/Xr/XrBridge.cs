using System.Runtime.InteropServices;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The game's side of <c>WebXr.jslib</c>: whether immersive VR can start here, the session's state, the frame block
    /// (viewer, eyes and controllers, already in Unity's axes) and handing back one picture per eye. In the Editor a
    /// simulated headset (<see cref="Sim"/>) stands in, so playtests and previews can drive the VR mode. As an installed
    /// headset app (<see cref="DeviceXr"/>) the same block comes from Unity's XR plug-in, and VR runs from the start.
    /// </summary>
    public static class XrBridge
    {
        public const int FrameSize = 128;
        public const int Views = 16, ViewStride = 28, Hands = 72, HandStride = 24;

        public enum SessionState { None = 0, Requesting = 1, Running = 2, Failed = 3 }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MkXrInit();
        [DllImport("__Internal")] static extern int MkXrSupport();
        [DllImport("__Internal")] static extern int MkXrState();
        [DllImport("__Internal")] static extern void MkXrEnter();
        [DllImport("__Internal")] static extern void MkXrExit();
        [DllImport("__Internal")] static extern int MkXrRead(float[] block, int length);
        [DllImport("__Internal")] static extern int MkXrSubmit(int left, int right, int width, int height);
        [DllImport("__Internal")] static extern void MkXrPulse(int hand, float strength, int ms);
        static bool Native => !Simulate;
#else
        static void MkXrInit() { }
        static int MkXrSupport() => 0;
        static int MkXrState() => 0;
        static void MkXrEnter() { }
        static void MkXrExit() { }
        static int MkXrRead(float[] block, int length) => 0;
        static int MkXrSubmit(int left, int right, int width, int height) => 0;
        static void MkXrPulse(int hand, float strength, int ms) { }
        static bool Native => false;
#endif

        /// <summary>Plays as if a headset were connected (Editor playtests and previews).</summary>
        public static bool Simulate;
        public static readonly XrSim Sim = new XrSim();
        static SessionState simState;

        /// <summary>An installed headset app: the XR plug-in's display runs, and there is no window to go back to.</summary>
        static bool Device => !Simulate && DeviceXr.Active;

        public static void Init()
        {
            if (Native) MkXrInit();
            else DeviceXr.Init();
        }

        /// <summary>True once the browser has said it can run immersive VR here.</summary>
        public static bool Supported => Simulate || (Native && MkXrSupport() == 1) || Device;

        /// <summary>False in an installed headset app: leaving VR quits the app.</summary>
        public static bool CanLeave => !Device;

        /// <summary>The session's state; a failed request reads as <see cref="SessionState.Failed"/> once.</summary>
        public static SessionState State
        {
            get
            {
                if (Device) return SessionState.Running;
                if (!Native)
                {
                    if (!Simulate) simState = SessionState.None;
                    var s = simState;
                    if (s == SessionState.Failed) simState = SessionState.None;
                    return s;
                }
                return (SessionState)MkXrState();
            }
        }

        public static void Enter()
        {
            if (Device) return;
            if (Native) MkXrEnter();
            else simState = Simulate ? SessionState.Running : SessionState.Failed;
        }

        public static void Exit()
        {
            if (Device) DeviceXr.Quit();
            else if (Native) MkXrExit();
            else simState = SessionState.None;
        }

        /// <summary>Fills the frame block; true while this frame belongs to the headset.</summary>
        public static bool Read(float[] block)
        {
            if (Device) return DeviceXr.Fill(block);
            if (Native) return MkXrRead(block, block.Length) == 1;
            if (simState != SessionState.Running) return false;
            Sim.Fill(block);
            return true;
        }

        public static bool Submit(RenderTexture left, RenderTexture right, int leftId, int rightId)
        {
            if (Device) return DeviceXr.Submit(left, right);
            if (Native) return MkXrSubmit(leftId, rightId, left.width, left.height) == 1;
            Sim.Left = left;
            Sim.Right = right;
            return simState == SessionState.Running;
        }

        public static void Pulse(int hand, float strength, int ms)
        {
            if (Device) DeviceXr.Pulse(hand, strength, ms);
            else if (Native) MkXrPulse(hand, strength, ms);
            else Sim.Pulses++;
        }
    }

    /// <summary>A headset for the Editor: a viewer standing at a set height, two eyes and two controllers posed by code.</summary>
    public sealed class XrSim
    {
        public Vector3 Head = new Vector3(0f, 1.6f, 0f);
        public Quaternion HeadRotation = Quaternion.identity;
        public bool Floor = true;
        public float Ipd = 0.064f;
        public int EyeWidth = 1600, EyeHeight = 1600;
        public float Fov = 100f;
        public readonly Hand[] Hands = { new Hand { Ray = new Vector3(-0.2f, 1.3f, 0.3f) }, new Hand { Ray = new Vector3(0.2f, 1.3f, 0.3f) } };
        public int Resets;
        public int Visibility;
        public RenderTexture Left, Right;
        public int Pulses;

        public sealed class Hand
        {
            public bool Connected = true;
            public Vector3 Ray;
            public Quaternion RayRotation = Quaternion.identity;
            public float Trigger, Squeeze;
            public Vector2 Stick;
            public bool A, B, StickClick;
        }

        /// <summary>Points a hand's ray at a point in its own (rig-local) space.</summary>
        public void Aim(int hand, Vector3 at) =>
            Hands[hand].RayRotation = Quaternion.LookRotation(at - Hands[hand].Ray, Vector3.up);

        public void Fill(float[] d)
        {
            System.Array.Clear(d, 0, d.Length);
            d[0] = 1;
            d[1] = 2;
            d[2] = EyeWidth * 2;
            d[3] = EyeHeight;
            Put(d, 4, Head, HeadRotation);
            d[11] = Resets;
            d[12] = Visibility;
            d[13] = Floor ? 1 : 0;
            d[14] = 72;
            var proj = Matrix4x4.Perspective(Fov, EyeWidth / (float)EyeHeight, 0.04f, 160f);
            for (var e = 0; e < 2; e++)
            {
                var o = XrBridge.Views + e * XrBridge.ViewStride;
                for (var c = 0; c < 4; c++)
                    for (var r = 0; r < 4; r++)
                        d[o + c * 4 + r] = proj[r, c];
                var eye = Head + HeadRotation * new Vector3((e == 0 ? -0.5f : 0.5f) * Ipd, 0, 0);
                Put(d, o + 16, eye, HeadRotation);
                d[o + 23] = e * EyeWidth;
                d[o + 24] = 0;
                d[o + 25] = EyeWidth;
                d[o + 26] = EyeHeight;
                d[o + 27] = 1;
            }
            for (var h = 0; h < 2; h++)
            {
                var hand = Hands[h];
                if (!hand.Connected) continue;
                var o = XrBridge.Hands + h * XrBridge.HandStride;
                d[o] = 1;
                Put(d, o + 1, hand.Ray, hand.RayRotation);
                Put(d, o + 8, hand.Ray, hand.RayRotation);
                d[o + 15] = hand.Trigger;
                d[o + 16] = hand.Squeeze;
                d[o + 17] = hand.Stick.x;
                d[o + 18] = hand.Stick.y;
                d[o + 19] = hand.A ? 1 : 0;
                d[o + 20] = hand.B ? 1 : 0;
                d[o + 21] = hand.StickClick ? 1 : 0;
                d[o + 22] = 1;
            }
        }

        static void Put(float[] d, int o, Vector3 p, Quaternion q)
        {
            d[o] = p.x; d[o + 1] = p.y; d[o + 2] = p.z;
            d[o + 3] = q.x; d[o + 4] = q.y; d[o + 5] = q.z; d[o + 6] = q.w;
        }
    }
}

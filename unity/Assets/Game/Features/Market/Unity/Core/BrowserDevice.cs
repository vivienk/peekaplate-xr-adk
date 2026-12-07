using System.Runtime.InteropServices;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>What the browser runs on: a standalone headset (PICO and the like) plays with its controller's pointer.</summary>
    public static class BrowserDevice
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int MarketBrowserIsHeadset();
        static bool Detect() => MarketBrowserIsHeadset() == 1;
#else
        static bool Detect() => false;
#endif
        static bool? headset;

        /// <summary>Set in the Editor (playtests, previews) to play as in a headset's browser.</summary>
        public static bool? Override;

        public static bool IsHeadset => Override ?? (headset ??= Detect());

        /// <summary>Phones and headsets get the lighter rain and street mirror.</summary>
        public static bool LowPower => Application.isMobilePlatform || IsHeadset;
    }
}

using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// The screen the UI is laid out on. In the window it is the browser's screen; in VR the UI is drawn onto a floating
    /// panel of a fixed size instead, and every screen-space measure of the UI uses that panel.
    /// </summary>
    public static class UiScreen
    {
        /// <summary>The panel's pixel size while the UI is drawn onto it; null for the real screen.</summary>
        public static Vector2Int? Panel;

        public static int Width => Panel?.x ?? Screen.width;
        public static int Height => Panel?.y ?? Screen.height;
        public static Rect SafeArea => Panel.HasValue ? new Rect(0, 0, Panel.Value.x, Panel.Value.y) : Screen.safeArea;
    }
}

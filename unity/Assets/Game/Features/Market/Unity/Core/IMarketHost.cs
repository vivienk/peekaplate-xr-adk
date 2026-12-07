using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    public enum OverlayId { Menu, Tasting, Passport, Map, Kiosk, Pause, Finale, DistrictFinale, ArPortal, OrderTray, OrderPortal, MarketCode, CodeEntry }

    /// <summary>A placed demo order, as the ticket shows it.</summary>
    public sealed class OrderTicket
    {
        public int Number;
        public string Code;
        public string DistrictName;
        public readonly System.Collections.Generic.List<(DishRecord dish, int qty)> Lines = new System.Collections.Generic.List<(DishRecord, int)>();
    }

    /// <summary>Canvas-unit layout facts for the current screen (GDD, Spacing and layout grid).</summary>
    public sealed class UiMetrics
    {
        public float W = 1920, H = 1080;
        public float SafeL = 48, SafeR = 48, SafeT = 48, SafeB = 48;
        public bool Touch;
        public float SafeWidth => W - SafeL - SafeR;
        public float SafeCenterX => SafeL + SafeWidth * 0.5f;
        /// <summary>Overlay panel width = min(cap, safe width).</summary>
        public float PanelWidth(float cap = 1680) => Mathf.Min(cap, SafeWidth);
        public bool Narrow => PanelWidth() < 1600;
    }

    /// <summary>What overlays and HUD parts may ask of the running market.</summary>
    public interface IMarketHost
    {
        MarketArt Art { get; }
        MarketCatalog Catalog { get; }
        MarketLayout Layout { get; }
        MarketProgress Progress { get; }
        PlayerOptions Options { get; }
        MarketAudio Audio { get; }
        UiMetrics Metrics { get; }
        /// <summary>True when the player's last input was touch: show the Action disc and tap copy instead of key caps.</summary>
        bool TouchMode { get; }
        /// <summary>True in a VR headset's browser (PICO and the like) until a key is pressed: teach the controller's point-and-click, no key caps.</summary>
        bool HeadsetPointer { get; }
        /// <summary>True while the market is seen in a VR headset (immersive WebXR): teach the motion controllers.</summary>
        bool InVr { get; }
        /// <summary>True when this browser can show the market in a VR headset (the Enter VR buttons appear).</summary>
        bool VrAvailable { get; }
        /// <summary>False in the installed headset app: there is no window, so Pause offers Quit instead of Exit VR.</summary>
        bool VrCanLeave { get; }
        /// <summary>Starts immersive VR, or goes back to the window (quits the installed headset app).</summary>
        void ToggleVr();
        /// <summary>In VR: sets the eye height again and brings the panel in front.</summary>
        void RecenterVr();
        /// <summary>Seated play: the market is seen from standing height while sitting.</summary>
        void SetSeated(bool seated);
        /// <summary>The player's feet in world units (one unit per tile, y up).</summary>
        Vector2 PlayerPosition { get; }
        /// <summary>The map drawn at one pixel per tile (point filtered).</summary>
        Texture MapTexture { get; }

        void Toast(string text, Sprite icon, Color iconTint);
        /// <summary>A toast that is the only feedback of an action taken inside an overlay (tray full, locked swatch, order changes): shown above it.</summary>
        void ToastOver(string text, Sprite icon, Color iconTint);
        void ToastStamp(string text, Sprite stamp);
        /// <summary>Opens an overlay. With <paramref name="returnHere"/>, closing it comes back to the overlay open now.</summary>
        void Open(OverlayId id, bool returnHere = false);
        void OpenRestaurant(RestaurantRecord restaurant);
        /// <summary>Opens the dish detail; from the Tasting List, Back returns there.</summary>
        void OpenDish(DishRecord dish, bool fromTasting);
        /// <summary>Closes the top overlay (back to the one it came from, or to the street).</summary>
        void CloseTop();
        void ToggleSave(DishRecord dish);
        void SetOutfit(string coat, string hat);
        void RestartMarket();
        /// <summary>A player frame for the given outfit (row 0 col 0 = facing down, idle).</summary>
        Sprite PlayerSprite(string coat, string hat, int frame);

        // ---------- full game ----------
        OrderTray Tray { get; }
        /// <summary>The district the player is in (<see cref="MarketDistricts"/> id) and its name.</summary>
        string DistrictId { get; }
        string DistrictName { get; }
        DishModels Models { get; }
        /// <summary>Adds a new tray line at qty 1 with its toast and sound; a 7th dish is refused ("Your tray is full").</summary>
        void AddToOrder(DishRecord dish);
        /// <summary>+1 / −1 on a tray line (+ stops at 3; − at 1 removes the line), with toast and sound.</summary>
        void StepOrder(DishRecord dish, int delta);
        void RemoveFromOrder(DishRecord dish);
        /// <summary>Opens the AR Portal over the dish detail (closing returns to the detail).</summary>
        void OpenArPortal(DishRecord dish);
        /// <summary>Places the tray as a demo order: counts it, empties the tray, schedules the holograms. Null when the tray is empty.</summary>
        OrderTicket PlaceOrder();
        /// <summary>Applies an outfit when both items are unlocked; a locked item plays the bad sound and toasts "Find n to unlock …".</summary>
        bool TrySetOutfit(string coat, string hat);
        /// <summary>The live Market code for the current progress (XXXXXX-XXXXXX-XXXXXX).</summary>
        string CurrentMarketCode();
        /// <summary>Checks a typed code. Good: plays the ok sound, restores progress and enters at the gate; bad: returns false (the caller shows the error).</summary>
        bool SubmitMarketCode(string typed);
        /// <summary>Any district's map (parsed on first use) and its one-pixel-per-tile map texture.</summary>
        MarketLayout LayoutOf(string district);
        Texture MapOf(string district);
        /// <summary>Title → Start: a new market.</summary>
        void BeginNewMarket();
        /// <summary>Title → Continue with code.</summary>
        void OpenCodeEntry();
    }
}

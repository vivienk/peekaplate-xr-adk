using System;
using System.Collections.Generic;

namespace Game.Market.Logic
{
    /// <summary>
    /// The market's progress: stamps, hidden finds, the Tasting List, the outfit, orders, visited districts and the finale flags.
    /// Lasts while the page is open; only the Market code carries it to a later visit.
    /// </summary>
    public sealed class MarketProgress
    {
        public const int FindTotal = 28;
        public const int UnlockStep = 4;

        /// <summary>Wardrobe colours in Market code order.</summary>
        public static readonly string[] Coats = { "yellow", "cherry", "teal", "lavender", "mint", "coral", "midnight", "peach" };
        public static readonly string[] CoatNames = { "Yellow", "Cherry", "Teal", "Lavender", "Mint", "Coral", "Midnight", "Peach" };
        public static readonly int[] CoatSwatches = { 0xf5c518, 0xe0414f, 0x1fb5a8, 0xa98be6, 0x5fd49a, 0xff8a66, 0x2f3f8f, 0xffbb8e };
        /// <summary>Headwear in Market code order.</summary>
        public static readonly string[] Hats = { "hood", "buckethat", "catbeanie", "souwester" };
        public static readonly string[] HatNames = { "Hood", "Bucket hat", "Cat beanie", "Sou'wester" };

        /// <summary>The 28 finds in Market code bit order (GDD, Find order).</summary>
        public static readonly string[] FindOrder =
        {
            "cat-1", "cat-2", "cat-3", "charm-koi", "charm-moon", "charm-star", "npc-suzu", "npc-kenta", "npc-rin", "ad-1", "ad-2", "ad-3",
            "cat-4", "cat-5", "charm-jade", "charm-blossom", "npc-mei", "npc-jun", "ad-4", "wish-board",
            "cat-6", "cat-7", "charm-shell", "charm-anchor", "npc-ola", "npc-pip", "ad-5", "bottle",
        };

        /// <summary>Find thresholds of the six unlockable items, in unlock order.</summary>
        public static readonly (int finds, bool coat, string id)[] Unlocks =
        {
            (4, true, "mint"), (8, false, "catbeanie"), (12, true, "coral"), (16, false, "souwester"), (20, true, "midnight"), (24, true, "peach"),
        };

        readonly List<string> stamps = new List<string>();
        readonly List<string> finds = new List<string>();
        readonly List<string> tasting = new List<string>();
        readonly HashSet<string> districtFinales = new HashSet<string>();
        readonly int restaurantCount;

        public MarketProgress(int restaurantCount) => this.restaurantCount = restaurantCount;

        public IReadOnlyList<string> Stamps => stamps;
        public IReadOnlyList<string> Finds => finds;
        public IReadOnlyList<string> Tasting => tasting;
        public int RestaurantCount => restaurantCount;
        public string Coat { get; private set; } = "yellow";
        public string Hat { get; private set; } = "hood";
        public bool FinaleShown { get; private set; }
        public int OrdersPlaced { get; private set; }
        public bool VisitedSteps { get; set; }
        public bool VisitedPier { get; set; }

        public bool AllStamped => stamps.Count >= restaurantCount;
        public bool FinaleDue => AllStamped && !FinaleShown;

        public event Action Changed;

        public bool HasStamp(string restaurantId) => stamps.Contains(restaurantId);
        public bool HasFind(string id) => finds.Contains(id);
        public bool IsSaved(string dishId) => tasting.Contains(dishId);

        /// <summary>Adds the restaurant's stamp; returns its number (1-based) or 0 when it was stamped already.</summary>
        public int AddStamp(string restaurantId)
        {
            if (stamps.Contains(restaurantId)) return 0;
            stamps.Add(restaurantId);
            Changed?.Invoke();
            return stamps.Count;
        }

        /// <summary>Records a hidden find; returns its number (1-based) or 0 when already found.</summary>
        public int AddFind(string id)
        {
            if (finds.Contains(id)) return 0;
            finds.Add(id);
            Changed?.Invoke();
            return finds.Count;
        }

        /// <summary>Toggles a dish in the Tasting List; returns true when it is now saved.</summary>
        public bool ToggleSaved(string dishId)
        {
            var saved = !tasting.Remove(dishId);
            if (saved) tasting.Add(dishId);
            Changed?.Invoke();
            return saved;
        }

        /// <summary>The finds needed to wear the item (0 = open from the start).</summary>
        public static int Threshold(string id)
        {
            foreach (var u in Unlocks) if (u.id == id) return u.finds;
            return 0;
        }

        public bool IsUnlocked(string id) => finds.Count >= Threshold(id);

        /// <summary>The item unlocked by reaching exactly this many finds, or null.</summary>
        public static (bool coat, string id)? UnlockAt(int findCount)
        {
            foreach (var u in Unlocks) if (u.finds == findCount) return (u.coat, u.id);
            return null;
        }

        public static string ItemName(string id)
        {
            var c = Array.IndexOf(Coats, id);
            if (c >= 0) return CoatNames[c];
            var h = Array.IndexOf(Hats, id);
            return h >= 0 ? HatNames[h] : id;
        }

        public void SetOutfit(string coat, string hat)
        {
            if (Array.IndexOf(Coats, coat) < 0 || Array.IndexOf(Hats, hat) < 0) return;
            Coat = coat;
            Hat = hat;
            Changed?.Invoke();
        }

        public void MarkFinaleShown() => FinaleShown = true;

        public bool DistrictFinaleShown(string district) => districtFinales.Contains(district);

        public void MarkDistrictFinale(string district) => districtFinales.Add(district);

        /// <summary>Counts one placed order; returns the order number (PP-n).</summary>
        public int AddOrder()
        {
            OrdersPlaced++;
            Changed?.Invoke();
            return OrdersPlaced;
        }

        public int CountFinds(string prefix)
        {
            var n = 0;
            foreach (var f in finds) if (f.StartsWith(prefix)) n++;
            return n;
        }

        public void Reset()
        {
            stamps.Clear();
            finds.Clear();
            tasting.Clear();
            districtFinales.Clear();
            Coat = "yellow";
            Hat = "hood";
            FinaleShown = false;
            OrdersPlaced = 0;
            VisitedSteps = VisitedPier = false;
            Changed?.Invoke();
        }

        /// <summary>Replaces the progress with a decoded Market code's (finds in find order, the Tasting List in menu order).</summary>
        public void Restore(MarketSave save, IReadOnlyList<string> restaurantIds, IReadOnlyList<string> dishIds)
        {
            Reset();
            for (var i = 0; i < restaurantIds.Count && i < save.Stamps.Length; i++) if (save.Stamps[i]) stamps.Add(restaurantIds[i]);
            for (var i = 0; i < FindOrder.Length; i++) if (save.Finds[i]) finds.Add(FindOrder[i]);
            for (var i = 0; i < dishIds.Count && i < save.Tasting.Length; i++) if (save.Tasting[i]) tasting.Add(dishIds[i]);
            Coat = Coats[save.Coat];
            Hat = Hats[save.Hat];
            FinaleShown = save.GrandFinale;
            OrdersPlaced = save.Orders;
            VisitedSteps = save.VisitedSteps;
            VisitedPier = save.VisitedPier;
            Changed?.Invoke();
        }

        /// <summary>The fields the Market code carries.</summary>
        public MarketSave ToSave(IReadOnlyList<string> restaurantIds, IReadOnlyList<string> dishIds)
        {
            var s = new MarketSave();
            for (var i = 0; i < restaurantIds.Count && i < 7; i++) s.Stamps[i] = stamps.Contains(restaurantIds[i]);
            for (var i = 0; i < FindOrder.Length; i++) s.Finds[i] = finds.Contains(FindOrder[i]);
            for (var i = 0; i < dishIds.Count && i < 32; i++) s.Tasting[i] = tasting.Contains(dishIds[i]);
            s.Coat = Math.Max(0, Array.IndexOf(Coats, Coat));
            s.Hat = Math.Max(0, Array.IndexOf(Hats, Hat));
            s.GrandFinale = FinaleShown;
            s.Orders = Math.Min(15, OrdersPlaced);
            s.VisitedSteps = VisitedSteps;
            s.VisitedPier = VisitedPier;
            return s;
        }
    }
}

namespace Game.Market.Logic
{
    /// <summary>The three districts in market order (GDD, Districts and travel).</summary>
    public static class MarketDistricts
    {
        public const string RainAlley = "d1-rain-alley";
        public const string LanternSteps = "d2-lantern-steps";
        public const string FoglinePier = "d3-fogline-pier";

        public static readonly string[] Ids = { RainAlley, LanternSteps, FoglinePier };
        public static readonly string[] Names = { "Rain Alley", "Lantern Steps", "Fogline Pier" };
        public static readonly string[] Fixtures = { "market-map", "district-lantern-steps", "district-fogline-pier" };
        public static readonly string[] Music = { "mus-market", "mus-steps", "mus-pier" };
        public static readonly string[] Ambience = { null, "amb-steps-crowd", "amb-pier" };

        public static int IndexOf(string id) => System.Array.IndexOf(Ids, id);

        public static string NameOf(string id)
        {
            var i = IndexOf(id);
            return i >= 0 ? Names[i] : id;
        }

        /// <summary>The district a find belongs to, by its place in the find order.</summary>
        public static string OfFind(string findId)
        {
            var i = System.Array.IndexOf(MarketProgress.FindOrder, findId);
            return i < 12 ? RainAlley : i < 20 ? LanternSteps : FoglinePier;
        }
    }
}

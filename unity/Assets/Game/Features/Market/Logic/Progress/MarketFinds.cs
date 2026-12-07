namespace Game.Market.Logic
{
    /// <summary>The finds' names, toast labels and lines (GDD, Hidden finds and Dialogue copy).</summary>
    public static class MarketFinds
    {
        public static string CatName(string id)
        {
            switch (id)
            {
                case "cat-4": return "Calico cat";
                case "cat-6": return "Ginger cat";
                case "cat-7": return "Smoky cat";
                default: return "Black cat";
            }
        }

        public static string CatLine(string id)
        {
            switch (id)
            {
                case "cat-4": return "Mrrp? The calico blinks slowly, then headbutts your knee.";
                case "cat-5": return "The cat stretches one white paw toward the warm stall lights.";
                case "cat-6": return "The ginger cat purrs like a tiny boat motor.";
                case "cat-7": return "The smoky cat watches the fog roll in, then you. Mostly the fog.";
                default: return "Mrrrp. The cat leans into your hand and purrs.";
            }
        }

        /// <summary>The toast label after "Find n/28: ".</summary>
        public static string Label(string id)
        {
            if (id.StartsWith("cat-")) return CatName(id);
            if (id.StartsWith("npc-")) return "Chat with " + PersonName(id);
            if (id.StartsWith("ad-")) return "Holo ad scanned";
            switch (id)
            {
                case "charm-koi": return "Koi charm";
                case "charm-moon": return "Crescent moon charm";
                case "charm-star": return "Star lantern charm";
                case "charm-jade": return "Jade coin charm";
                case "charm-blossom": return "Peach blossom charm";
                case "charm-shell": return "Seashell charm";
                case "charm-anchor": return "Anchor charm";
                case "wish-board": return "Wish hung on the lantern board";
                case "bottle": return "Note from the bottle read";
                default: return id;
            }
        }

        /// <summary>The toast icon name for a find.</summary>
        public static string Icon(string id)
        {
            if (id.StartsWith("cat-")) return "cat";
            if (id.StartsWith("npc-")) return "person";
            if (id.StartsWith("ad-")) return "holo";
            return id == "wish-board" ? "lantern" : "charm";
        }

        public static string PersonName(string id)
        {
            switch (id)
            {
                case "npc-suzu": return "Grandma Suzu";
                case "npc-kenta": return "Kenta";
                case "npc-rin": return "Rin";
                case "npc-mei": return "Auntie Mei";
                case "npc-jun": return "Jun";
                case "npc-ola": return "Captain Ola";
                default: return "Pip";
            }
        }

        public static string PersonSheet(string id)
        {
            switch (id)
            {
                case "npc-suzu": return "npc-street-elder";
                case "npc-kenta": return "npc-street-seller";
                case "npc-rin": return "npc-street-busker";
                default: return "npc-street-" + id.Substring(4);
            }
        }

        public static string[] PersonLines(string id)
        {
            switch (id)
            {
                case "npc-suzu":
                    return new[]
                    {
                        "Rain like this brings out the best smells. Try the ramen counter on the corner, dear.",
                        "I've walked this lane for fifty years. The cats know me better than the shopkeepers.",
                        "Save a dish or two for later. Your passport will thank you.",
                    };
                case "npc-kenta": return new[] { "Umbrellas! Umbrellas! …Oh, you've got a raincoat. Never mind.", "The puddles here show more than your face. Look closer." };
                case "npc-rin": return new[] { "This song is about soup. Every song is about soup, really.", "If you find all three stamps, the lanterns go up. Worth seeing." };
                case "npc-mei": return new[] { "Sit, sit. Tea tastes better when it rains.", "The pepper buns sell out by midnight. Don't tell anyone I said so." };
                case "npc-jun": return new[] { "I paint a new lantern every night. This one's for you, maybe.", "Red for luck, gold for good food. Easy rule." };
                case "npc-ola": return new[] { "Forty years on this bay and the fog still surprises me.", "Fish aren't biting. The chowder truck is, though." };
                default: return new[] { "I'm chalking a giant sushi on the planks. The rain keeps editing it.", "Art tip: if it washes away, you get to draw it again!" };
            }
        }

        public static string HoloLine(string id)
        {
            switch (id)
            {
                case "ad-1": return "ZAPPU COLA! Now with 40% more lightning. Do not drink during storms.";
                case "ad-2": return "HYPER NOODLE 9000: Slurp the future. Results may vary.";
                case "ad-3": return "NEKO-NET: Fast internet for cats. Humans, please wait.";
                case "ad-4": return "BOBA-BOT 3000: Now with 40% more pearls! Bounce responsibly.";
                default: return "FOGWAVE RADIO: All fog, all night, all smooth. Tune in, drift off.";
            }
        }

        public static string SignpostLine(string to)
        {
            if (to == MarketDistricts.LanternSteps) return "This way to Lantern Steps: tea stalls and grills up the stone stairs.";
            if (to == MarketDistricts.FoglinePier) return "This way to Fogline Pier: chowder and sushi by the bay.";
            return "Back to Rain Alley, where the market began.";
        }
    }
}

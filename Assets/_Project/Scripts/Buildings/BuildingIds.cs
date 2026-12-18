namespace CityBuilder.Buildings
{
    /// <summary>
    /// The handful of building ids the game's rules name directly -- the ones where losing the
    /// building or standing next to it means something, rather than just another entry in the
    /// hotbar.
    ///
    /// They live here because an id is the model's file name as much as it is a row in the balance
    /// sheet, and the taxonomy renames things: the Ратуша's id is "Castle" because its model is
    /// Castle1-lvl1.fbx. The last rename of this one had to be made in six files at once, and a
    /// missed one would not have failed to compile -- it would have quietly stopped the town hall
    /// from being a town hall.
    /// </summary>
    public static class BuildingIds
    {
        /// <summary>The Ратуша: the settlement's first and mandatory building, whose loss is the game's defeat condition and whose model is the castle.</summary>
        public const string TownHall = "Castle";

        /// <summary>The Казарма: where soldiers are hired (in a run, by the buttons beside the «!», UI.FocusHireBar).</summary>
        public const string Barracks = "Barracks";

        /// <summary>The roster widening (the user, 2026-11-05): the Конюшня hires the knight, the Мастерская builds the siege machines, the Church the monk.</summary>
        public const string Stable = "Stable";
        public const string Workshop = "Workshop";
        public const string Church = "Church";

        /// <summary>The Плавильня (the user, 2026-11-12): its metals are picked by the bar buttons beside the «!» (UI.FocusHireBar).</summary>
        public const string Smelter = "Smelter";

        /// <summary>The gatherers' yards: the Invasion's run chain puts them into the hand first (BuildingPlacer.RunChainIds).</summary>
        public const string Sawmill = "Sawmill";
        public const string Quarry = "Quarry";

        /// <summary>
        /// Buildings put away for now (the user, 2026-11-02, the food rework): the Windmill is gone
        /// from the food chain and the Barns from storage -- every food sits in the Pantries. They
        /// keep their data and models; only the build menu and the Laboratory leave them out. The Water
        /// Mill and the Dock went the same way (the user, 2026-11-03: "they are not needed").
        /// </summary>
        public static readonly System.Collections.Generic.HashSet<string> Hidden =
            new System.Collections.Generic.HashSet<string> { "Windmill", "Barn", "BigBarn", "WaterMill", "Dock" };

        // the food rework's buildings (FoodOutput)
        public const string FisherHut = "FisherHut";
        public const string Farm = "Farm";
        public const string Orchard = "Orchard";
        public const string PigFarm = "PigFarm";
        public const string Baker = "Baker";
        public const string Smokehouse = "Smokehouse";
        /// <summary>The Tax House (the user, 2026-11-02): each level raises what a citizen pays a day; its levels cost crystals.</summary>
        public const string TaxHouse = "TaxHouse";

        /// <summary>The Кладбище (the user, 2026-11-13): takes the island's dead, graves appear on it.</summary>
        public const string Cemetery = "Cemetery";

        /// <summary>The Diplomacy Hall (the user, 2026-11-03): built, it opens relations with the bot kingdom.</summary>
        public const string DiplomacyHall = "DiplomacyHall";

        /// <summary>The Рудник кристаллов (the user, 2026-11-14): the PAID building -- bought in the shop, it mines crystals
        /// into its own store while the player is on the map; a tap on the crystal over it collects them.</summary>
        public const string CrystalMine = "CrystalMine";
        public const string Lighthouse = "Lighthouse";

        /// <summary>The Хижина охотника (the user, 2026-11-21, card hunting.md): its hunters shoot the herds on their island.</summary>
        public const string HunterHut = "HunterHut";
        /// <summary>Дом строителя (sandbox): its builders mend the island's buildings for free (Buildings.Builders).</summary>
        public const string BuilderHouse = "BuilderHouse";

        /// <summary>The stores (the storage rework, the user 2026-11-17): the start chain gives the three ordinary ones.</summary>
        public const string Warehouse = "Warehouse";
        public const string Granary = "Granary";
        public const string Treasury = "Treasury";

        /// <summary>Buildings a town may have only one of (the user, 2026-11-02: one Tax House; 2026-11-03: one Diplomacy Hall;
        /// 2026-11-14: one Crystal Mine a map; 2026-12-18: one Laboratory, its card says «1/1» once it stands).</summary>
        public const string Laboratory = "Laboratory";

        public static readonly System.Collections.Generic.HashSet<string> OnlyOne = new System.Collections.Generic.HashSet<string> { TownHall, TaxHouse, DiplomacyHall, CrystalMine, Laboratory };   // + Town Hall (the user, 2026-12-18)

        /// <summary>Buildings an ISLAND may have only one of (the user, 2026-11-21: one Hunter's Hut an island).</summary>
        public static readonly System.Collections.Generic.HashSet<string> OnePerIsland = new System.Collections.Generic.HashSet<string> { HunterHut, BuilderHouse };
    }
}

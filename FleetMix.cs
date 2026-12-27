using System;
using System.Collections.Generic;

namespace EqualizerMod
{
    /// <summary>
    /// Which ships an ordinary AI side may have, for a mod whose commanders buy them. The game itself never
    /// buys a ship, so nothing here changes missions that place theirs.
    /// </summary>
    public static class FleetMix
    {
        private const float RareWeight = 0.25f;
        private const string Boscali = "Boscali";
        private const string Primeva = "Primeva";

        /// <summary>
        /// Ships of one side only: Western and Japanese ones sail for Boscali, Russian and Chinese ones for Primeva,
        /// as in the missions that place them. Invented ones, and those not listed, serve both.
        /// </summary>
        private static readonly Dictionary<string, string> OnlyFor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["cwnp_CG47"] = Boscali,
            ["cwnp_CG52"] = Boscali,
            ["cwnp_DDG993"] = Boscali,
            ["Akizuki_DD"] = Boscali,
            ["Constellation_FFG"] = Boscali,
            ["Cyclone_PB"] = Boscali,
            ["Defiant_BB"] = Boscali,
            ["Gravely_DD"] = Boscali,
            ["Missouri_BB"] = Boscali,
            ["Mogami_FFG"] = Boscali,
            ["R91CharlesDeGaulle_CVN"] = Boscali,
            ["Shirane_DD"] = Boscali,
            ["Takanami_DD"] = Boscali,
            ["Ticonderoga_CG"] = Boscali,
            ["cwnp_Atlant1164"] = Primeva,
            ["cwnp_Orlan1144"] = Primeva,
            ["cwnp_Sarych956"] = Primeva,
            ["AdmiralGorshkov_FFG"] = Primeva,
            ["Huaqing_BB"] = Primeva,
            ["Liren_CG"] = Primeva,
            ["Project956EM_DD"] = Primeva,
            ["Project956E_DD"] = Primeva,
            ["Reasonix_Carrier004_Graybox"] = Primeva,
            ["Type022E_PB"] = Primeva,
            ["Type052C_DD"] = Primeva,
            ["Type052D_DD"] = Primeva,
            ["Type053H_FFG"] = Primeva,
            ["Type054A_FFG"] = Primeva,
            ["Type054B_FFG"] = Primeva,
            ["Type055_DD"] = Primeva,
            ["Type056A_Corvette"] = Primeva,
            ["P_Corvette1"] = Primeva,
            ["P_Cruiser1"] = Primeva,
            ["P_DroneBoat1"] = Primeva,
            ["P_Ekranoplan1"] = Primeva,
            ["P_SuperCarrier1"] = Primeva
        };

        /// <summary>Superweapons: the flying fleet, and the two ships that carry nuclear weapons.</summary>
        private static readonly HashSet<string> Super = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "P1112_Aigaion", "P1113_Kottos", "P1114_Gyges", "1509_Battleship1_N", "UT_K99B"
        };

        /// <summary>
        /// The superweapons that leave a dock like any other ship. The flying fleet does not: it needs a mission that
        /// puts it in the air.
        /// </summary>
        private static readonly HashSet<string> SuperFromDock = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1509_Battleship1_N", "UT_K99B"
        };

        /// <summary>Ships that do nothing for a fleet without a crew to run them: a supply ship and an unmanned boat.</summary>
        private static readonly HashSet<string> NotForFleets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Aryx_SupplyShip1", "Aryx_USV1"
        };

        /// <summary>Battleships and battlecruisers, and the ekranoplan: a sight now and then, not the core of a fleet.</summary>
        private static readonly HashSet<string> Rare = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "cwnp_Orlan1144", "1509_Battleship1", "Aryx_Battlecruiser1", "Battlecruiser2000_CG", "Defiant_BB", "Huaqing_BB",
            "Missouri_BB", "P_Ekranoplan1", "SuperAlsace_BB", "Teton_BB", "YamatoAegis_BB"
        };

        /// <summary>Ships built to find submarines.</summary>
        private static readonly HashSet<string> SubmarineHunters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UT_Fathom", "UT_DynamoS"
        };

        /// <summary>
        /// How often a side should field a ship compared with an ordinary one: 1 for ordinary ones, less for rare
        /// ones, and 0 for one of the other side, a superweapon, or one an AI has no use for.
        /// </summary>
        public static float ShareOf(ShipDefinition ship, FactionHQ hq)
        {
            if (ship == null || hq == null || IsSuper(ship) || NotForFleets.Contains(ship.jsonKey)) return 0f;
            if (OnlyFor.TryGetValue(ship.jsonKey, out string side)
                && !string.Equals(hq.faction?.factionName, side, StringComparison.OrdinalIgnoreCase)) return 0f;
            return Rare.Contains(ship.jsonKey) ? RareWeight : 1f;
        }

        public static bool IsSuper(ShipDefinition ship)
        {
            return ship != null && Super.Contains(ship.jsonKey);
        }

        /// <summary>A superweapon that a commander may earn late in a match, because a dock can launch it.</summary>
        public static bool IsSuperFromDock(ShipDefinition ship)
        {
            return ship != null && SuperFromDock.Contains(ship.jsonKey);
        }

        public static bool IsSubmarineHunter(ShipDefinition ship)
        {
            return ship != null && SubmarineHunters.Contains(ship.jsonKey);
        }

        public static bool IsSubmarine(ShipDefinition ship)
        {
            return ship != null && ReadyLoadouts.IsSubmarine(ship.jsonKey);
        }
    }
}

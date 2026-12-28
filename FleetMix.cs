using System;
using System.Collections.Generic;

namespace EqualizerMod
{
    /// <summary>
    /// Which ships an ordinary AI side may have, for a mod whose commanders buy them. The game itself never
    /// buys a ship, so nothing here changes missions that place theirs. What it knows about single ships is in
    /// <see cref="UnitTables"/>.
    /// </summary>
    public static class FleetMix
    {
        private const float RareWeight = 0.25f;

        /// <summary>
        /// How often a side should field a ship compared with an ordinary one: 1 for ordinary ones, less for rare
        /// ones, and 0 for one of the other side, a superweapon, or one an AI has no use for.
        /// </summary>
        public static float ShareOf(ShipDefinition ship, FactionHQ hq)
        {
            if (ship == null || hq == null || IsSuper(ship) || UnitTables.UselessShips.Contains(ship.jsonKey)) return 0f;
            if (UnitTables.ShipSide.TryGetValue(ship.jsonKey, out string side)
                && !string.Equals(hq.faction?.factionName, side, StringComparison.OrdinalIgnoreCase)) return 0f;
            if (!FactionArsenals.Allows(ship, hq)) return 0f;
            return UnitTables.RareShips.Contains(ship.jsonKey) ? RareWeight : 1f;
        }

        public static bool IsSuper(ShipDefinition ship)
        {
            return ship != null && (UnitTables.PlacedShips.Contains(ship.jsonKey) || UnitTables.EarnedShips.Contains(ship.jsonKey));
        }

        /// <summary>A superweapon that a commander may earn late in a match, because a dock can launch it.</summary>
        public static bool IsSuperFromDock(ShipDefinition ship)
        {
            return ship != null && UnitTables.EarnedShips.Contains(ship.jsonKey);
        }

        public static bool IsSubmarineHunter(ShipDefinition ship)
        {
            return ship != null && UnitTables.SubmarineHunters.Contains(ship.jsonKey);
        }

        public static bool IsSubmarine(ShipDefinition ship)
        {
            return ship != null && ReadyLoadouts.IsSubmarine(ship.jsonKey);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;

namespace EqualizerMod
{
    /// <summary>
    /// A mission option that keeps each side to its own aircraft, ships and vehicles: Boscali flies and drives western
    /// ones, Primeva eastern ones, and <see cref="UnitTables.Arsenal"/> says whose each unit is. A tag on the mission
    /// turns it on, so the choice is saved with the mission and reaches everyone in the match.
    /// What a mission stocks is not changed. A side's stock pays for units of its own that do the same work, so
    /// neither side gets fewer. Units placed in the mission, and those other mods spawn themselves, stay as they are.
    /// </summary>
    public static class FactionArsenals
    {
        /// <summary>The mission tag that turns the option on.</summary>
        public const string Tag = "Faction Arsenals";

        // The game's own missions ban at most nine aircraft for a side, story missions with a line-up of their own over 70.
        private const int OwnLineUp = 40;

        // Its hangars and rows of targets are there to try out everything.
        private const string TestRange = "Modpack Test Range";

        /// <summary>Whether the option can be used in a mission. A menu that offers it should ask first.</summary>
        public static bool Fits(Mission mission)
        {
            return mission != null
                && EqualizerPlugin.EqualizeEnabled != null && EqualizerPlugin.EqualizeEnabled.Value
                && AiDeployment.Enabled.Value && !AiDeployment.IsSkipped(mission.Name)
                && !string.Equals(mission.Name, TestRange, StringComparison.OrdinalIgnoreCase)
                && !(mission.factions != null && mission.factions.Any(side => side.restrictions?.aircraft != null && side.restrictions.aircraft.Count > OwnLineUp));
        }

        /// <summary>Whether the mission being played keeps each side to its own arsenal.</summary>
        public static bool Active
        {
            get
            {
                Mission mission = MissionManager.CurrentMission;
                List<MissionTag> tags = mission?.missionSettings?.Tags;
                if (tags == null) return false;
                foreach (MissionTag tag in tags)
                    if (string.Equals(tag.Tag, Tag, StringComparison.OrdinalIgnoreCase)) return Fits(mission);
                return false;
            }
        }

        /// <summary>Whether a side may have this unit: always, unless the option is on and the unit is the other side's.</summary>
        public static bool Allows(UnitDefinition unit, FactionHQ hq)
        {
            return unit == null || hq == null || !IsOfTheOtherSide(unit.jsonKey, hq.faction?.factionName) || !Active;
        }

        private static bool IsOfTheOtherSide(string key, string side)
        {
            return key != null && side != null && UnitTables.Arsenal.TryGetValue(key, out string owner)
                && !string.Equals(owner, side, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Takes the other side's aircraft off a side's hangar list, the way a mission bans an aircraft. Call it when the
        /// game has filled that list, before players join: they get it from the host.
        /// </summary>
        public static void CloseHangars(FactionHQ hq)
        {
            string side = hq.faction?.factionName;
            if (side == null || !Active) return;
            int before = hq.restrictedAircraft.Count;
            foreach (AircraftDefinition ac in Encyclopedia.i.aircraft)
                if (ac != null && IsOfTheOtherSide(ac.jsonKey, side) && !hq.restrictedAircraft.Contains(ac.jsonKey))
                    hq.restrictedAircraft.Add(ac.jsonKey);
            EqualizerPlugin.Log.LogInfo($"Faction arsenals: {side} keeps to its own, {hq.restrictedAircraft.Count - before} aircraft of the other side are off its list");
        }

        /// <summary>The vehicle a side's depot sends out for one in its stock: the same one, or its own of that kind.</summary>
        public static VehicleDefinition OwnVehicle(VehicleDefinition asked, FactionHQ hq)
        {
            if (Allows(asked, hq) || !UnitTables.Counterpart.TryGetValue(asked.jsonKey, out string key)) return asked;
            return Encyclopedia.Lookup.TryGetValue(key, out UnitDefinition found) && found is VehicleDefinition own && own.unitPrefab != null
                ? own : asked;
        }
    }
}

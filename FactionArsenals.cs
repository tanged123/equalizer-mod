using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;

namespace EqualizerMod
{
    /// <summary>
    /// A mission option that keeps each side to its own aircraft, ships and vehicles: Boscali flies and drives western
    /// ones, Primeva eastern ones, and <see cref="UnitTables.Arsenal"/> says whose each unit is. It is on unless the mission
    /// is made for mixed sides (<see cref="OnByDefault"/>). A tag on the mission overrules that either way, so the choice
    /// is saved with the mission and reaches everyone in the match.
    /// What a mission stocks is not changed. A side's stock pays for units of its own that do the same work, so
    /// neither side gets fewer. Units placed in the mission, and those other mods spawn themselves, stay as they are.
    /// </summary>
    public static class FactionArsenals
    {
        /// <summary>The mission tag that turns the option on where it is off by default.</summary>
        public const string Tag = "Faction Arsenals";

        /// <summary>The mission tag that turns the option off: both sides may have everything.</summary>
        public const string MixedTag = "Mixed Arsenals";

        // The game's own missions ban at most nine aircraft for a side, story missions with a line-up of their own over 70.
        private const int OwnLineUp = 40;

        // Their hangars and rows of targets are there to try out everything.
        private const string TestRanges = "Modpack Test Range";

        // The game's own missions for trying out any aircraft: both sides stock 99 of each.
        private const string FreeFlights = "Free Flight";

        // Asked for every unit a commander thinks of buying, so the answer for the mission being played is kept.
        private static Mission lastMission;
        private static bool lastDefault;

        /// <summary>Whether the option can be used in a mission. A menu that offers it should ask first.</summary>
        public static bool Fits(Mission mission)
        {
            return mission != null
                && EqualizerPlugin.EqualizeEnabled != null && EqualizerPlugin.EqualizeEnabled.Value
                && AiDeployment.Enabled.Value && !AiDeployment.IsSkipped(mission.Name)
                && !IsNamed(mission, TestRanges)
                && !(mission.factions != null && mission.factions.Any(side => side.restrictions?.aircraft != null && side.restrictions.aircraft.Count > OwnLineUp));
        }

        /// <summary>
        /// Whether the option is on in a mission that has neither tag: yes, except in free flight and where the mission
        /// itself puts the player into an aircraft of the other side.
        /// </summary>
        public static bool OnByDefault(Mission mission)
        {
            return !IsNamed(mission, FreeFlights)
                && !(mission.aircraft != null && mission.aircraft.Any(ac => ac.playerControlled && IsOfTheOtherSide(ac.type, ac.faction)));
        }

        /// <summary>Whether the option is on in a mission that it <see cref="Fits"/>.</summary>
        public static bool IsOn(Mission mission)
        {
            return ChoiceOf(mission) ?? OnByDefault(mission);
        }

        /// <summary>Turns the option on or off in a mission. Without a tag it follows the default, so one is added only to differ from it.</summary>
        public static void Turn(Mission mission, bool on)
        {
            List<MissionTag> tags = mission.missionSettings.Tags ?? (mission.missionSettings.Tags = new List<MissionTag>());
            tags.RemoveAll(tag => Is(tag, Tag) || Is(tag, MixedTag));
            if (on == OnByDefault(mission)) return;
            string added = on ? Tag : MixedTag;
            tags.Add(new MissionTag(added, MissionTag.GetCustomTagColor(added)));
        }

        /// <summary>Whether the mission being played keeps each side to its own arsenal.</summary>
        public static bool Active
        {
            get
            {
                Mission mission = MissionManager.CurrentMission;
                if (mission == null) return false;
                bool? choice = ChoiceOf(mission);
                if (choice == null && !ReferenceEquals(mission, lastMission))
                {
                    lastDefault = OnByDefault(mission);
                    lastMission = mission;
                }
                return (choice ?? lastDefault) && Fits(mission);
            }
        }

        /// <summary>What the mission's tags say, or null if they leave it to the default. With both tags, sides are mixed.</summary>
        private static bool? ChoiceOf(Mission mission)
        {
            List<MissionTag> tags = mission.missionSettings?.Tags;
            if (tags == null) return null;
            bool? choice = null;
            foreach (MissionTag tag in tags)
            {
                if (Is(tag, MixedTag)) return false;
                if (Is(tag, Tag)) choice = true;
            }
            return choice;
        }

        private static bool Is(MissionTag tag, string name) => string.Equals(tag.Tag, name, StringComparison.OrdinalIgnoreCase);

        private static bool IsNamed(Mission mission, string start) => mission.Name != null && mission.Name.StartsWith(start, StringComparison.OrdinalIgnoreCase);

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

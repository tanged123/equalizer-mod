using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EqualizerMod
{
    /// <summary>
    /// Decides which aircraft an ordinary faction launches next. The game picks evenly among the
    /// types in stock; this picks one of the mission's own stocked types the same way, then may
    /// send a modded aircraft with the same job in its place. The launch is paid for with the
    /// stocked airframe, so factions get variety without getting more aircraft, and the modded
    /// stock a player can draw on is left as it was.
    /// </summary>
    public static class AiDeployment
    {
        private const string Section = "AI Aircraft Mix";

        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<float> ModdedShare;
        public static ConfigEntry<float> RareWeight;
        public static ConfigEntry<int> RareSquadron;
        public static ConfigEntry<float> MaxRareShare;
        public static ConfigEntry<int> StartRank;
        public static ConfigEntry<float> MinutesPerRank;
        public static ConfigEntry<bool> BlockMega;
        public static ConfigEntry<string> MegaNames;
        public static ConfigEntry<float> MegaCost;
        public static ConfigEntry<float> MegaBlast;
        public static ConfigEntry<string> SkipMissions;
        public static ConfigEntry<bool> LogLaunches;

        private static readonly AccessTools.FieldRef<FactionHQ, List<Aircraft>> ActiveAircraft =
            AccessTools.FieldRefAccess<FactionHQ, List<Aircraft>>("activeAIAircraft");
        private static readonly AccessTools.FieldRef<FactionHQ, List<(Airbase airbase, float priority)>> SortedAirbases =
            AccessTools.FieldRefAccess<FactionHQ, List<(Airbase airbase, float priority)>>("airbasesSorted");

        private static readonly AccessTools.FieldRef<Hangar, AircraftDefinition[]> HangarAircraft =
            AccessTools.FieldRefAccess<Hangar, AircraftDefinition[]>("availableAircraft");

        private class FactionState
        {
            /// <summary>Modded types the mission itself stocks or builds, as opposed to ones Equalizer added.</summary>
            public readonly HashSet<AircraftDefinition> MissionStock = new HashSet<AircraftDefinition>();
            /// <summary>Stocked airframes that modded aircraft are flying in place of, by modded type.</summary>
            public readonly Dictionary<AircraftDefinition, Queue<AircraftDefinition>> StandIns =
                new Dictionary<AircraftDefinition, Queue<AircraftDefinition>>();
            public readonly Queue<AircraftDefinition> Recent = new Queue<AircraftDefinition>();
            /// <summary>Rare types with a squadron on its way, and how many of it have been launched.</summary>
            public readonly Dictionary<AircraftDefinition, int> Forming = new Dictionary<AircraftDefinition, int>();
            /// <summary>Said once in the log: with faction arsenals, no aircraft of this side could be launched.</summary>
            public bool NothingToLaunch;
        }

        private static readonly Dictionary<FactionHQ, FactionState> States = new Dictionary<FactionHQ, FactionState>();

        private static readonly Dictionary<AircraftDefinition, AiJob> JobCache = new Dictionary<AircraftDefinition, AiJob>();
        private static readonly Dictionary<AircraftDefinition, bool> FlyableCache = new Dictionary<AircraftDefinition, bool>();
        private static readonly HashSet<Hangar> PreparedHangars = new HashSet<Hangar>();

        /// <summary>One attempt by one faction to launch an aircraft.</summary>
        public class Attempt
        {
            public FactionHQ HQ;
            public AircraftDefinition Slot;
            public AircraftDefinition Pick;
            public Airbase Airbase;
            public string Loadout;
            public int StockBefore;
            public int StockOffered;
            public System.Diagnostics.Stopwatch Timer;
            /// <summary>Milliseconds spent choosing the aircraft, arming it and having the game spawn it.</summary>
            public double ChooseTime, ArmTime, SpawnTime;
        }

        /// <summary>The attempt the game is working on right now, or null.</summary>
        public static Attempt Current { get; private set; }

        public static void BindConfig(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true,
                "Let ordinary AI factions fly a mix of the installed aircraft, and keep the ones marked AceOnly out of their hands. Off = the game's own choice from whatever is in stock.");
            ModdedShare = config.Bind(Section, "Modded Share", 0.65f, new ConfigDescription(
                "Largest share of AI launches that use a modded aircraft with the same job instead of the stocked one.",
                new AcceptableValueRange<float>(0f, 1f)));
            RareWeight = config.Bind(Section, "Rare Weight", 0.25f, new ConfigDescription(
                "How often a Rare aircraft is chosen compared with a Common one.", new AcceptableValueRange<float>(0f, 1f)));
            RareSquadron = config.Bind(Section, "Rare Squadron Size", 4, new ConfigDescription(
                "Rare aircraft come as a squadron of this many of one type, launched over time. Also the most of one Rare type a faction's AI has in the air at once.",
                new AcceptableValueRange<int>(1, 20)));
            MaxRareShare = config.Bind(Section, "Max Rare Share", 0.25f, new ConfigDescription(
                "Largest part of a faction's AI aircraft limit that may be Rare aircraft of any type. One squadron is always allowed.",
                new AcceptableValueRange<float>(0f, 1f)));
            StartRank = config.Bind(Section, "Start Rank", 2, new ConfigDescription(
                "Highest rank of modded aircraft the AI may swap in when a mission starts. Aircraft of the same rank as the one they replace are always allowed.",
                new AcceptableValueRange<int>(0, 7)));
            MinutesPerRank = config.Bind(Section, "Minutes Per Rank", 10f, new ConfigDescription(
                "Minutes until the AI may swap in modded aircraft one rank higher. 0 allows every rank from the start.",
                new AcceptableValueRange<float>(0f, 60f)));
            BlockMega = config.Bind(Section, "Block Mega Weapons", true,
                "Keep oversized modded weapons off ordinary AI aircraft. The game's own weapons still follow the mission's rules.");
            MegaNames = config.Bind(Section, "Mega Weapon Names",
                "TLS, Tactical Laser, Zoisite, EML, Electromagnetic Launcher, Arclight, Railgun, Axial, MPBM, Burst Missile, FAEB, Fuel-Air, ADMM, Nimbus, Malgebolg, Kinzhal, Helios, Starfall, Sunfall, Repentance, YAL1, 5MW, Pulse Laser",
                "Modded weapons with any of these in their name count as mega weapons (comma-separated).");
            MegaCost = config.Bind(Section, "Mega Weapon Cost", 5f, "A modded weapon costing at least this much per round (in millions) counts as a mega weapon.");
            MegaBlast = config.Bind(Section, "Mega Weapon Blast", 1000f, "A modded weapon with at least this much blast damage counts as a mega weapon.");
            SkipMissions = config.Bind(Section, "Leave These Missions Alone", "",
                "Names of missions (comma-separated) in which Equalizer adds no aircraft and doesn't change what the AI flies.");
            LogLaunches = config.Bind(Section, "Log Launches", true, "Write each AI launch to BepInEx\\LogOutput.log.");
        }

        public static bool MissionSkipped()
        {
            return IsSkipped(MissionManager.CurrentMission?.Name);
        }

        public static bool IsSkipped(string mission)
        {
            if (string.IsNullOrEmpty(mission) || string.IsNullOrEmpty(SkipMissions.Value)) return false;
            return SkipMissions.Value.Split(',').Any(n => string.Equals(n.Trim(), mission, StringComparison.OrdinalIgnoreCase));
        }

        private static bool Active => EqualizerPlugin.EqualizeEnabled.Value && Enabled.Value && !MissionSkipped();

        private static FactionState StateOf(FactionHQ hq)
        {
            if (!States.TryGetValue(hq, out FactionState state)) States[hq] = state = new FactionState();
            return state;
        }

        /// <summary>Call when a mission has stocked a faction, before Equalizer adds anything to it.</summary>
        public static void RememberMissionStock(FactionHQ hq)
        {
            foreach (FactionHQ old in States.Keys.Where(k => k == null).ToList()) States.Remove(old);
            HangarCheckCost.Install();
            PreparedHangars.RemoveWhere(h => h == null);
            FactionState state = States[hq] = new FactionState();
            foreach (AircraftDefinition ac in Encyclopedia.i.aircraft)
                if (ac != null && !EqualizerLogic.IsVanillaAircraft(ac) && hq.GetUnitSupply(ac) > 0) state.MissionStock.Add(ac);
        }

        /// <summary>Call when one of the mission's own factories or convoys delivers an aircraft.</summary>
        public static void RememberProduced(FactionHQ hq, AircraftDefinition ac)
        {
            if (!EqualizerLogic.IsVanillaAircraft(ac)) StateOf(hq).MissionStock.Add(ac);
        }

        public static AiUse UseOf(AircraftDefinition ac)
        {
            if (EqualizerLogic.IsVanillaAircraft(ac)) return AiUse.Common;
            return EqualizerPlugin.Instance.AiUseOf(ac);
        }

        public static AiJob JobsOf(AircraftDefinition ac)
        {
            if (JobCache.TryGetValue(ac, out AiJob jobs)) return jobs;
            bool helicopter = ac.unitPrefab != null && ac.unitPrefab.GetComponentInChildren<AutopilotHelo>(true) != null;
            return JobCache[ac] = AiMix.JobsOf(ac.jsonKey, helicopter, ac.roleIdentity.antiAir, ac.roleIdentity.antiSurface, ac.value);
        }

        private static int RankOf(AircraftDefinition ac)
        {
            return ac.aircraftParameters != null ? ac.aircraftParameters.rankRequired : 0;
        }

        private static bool CanAiFly(AircraftDefinition ac)
        {
            if (FlyableCache.TryGetValue(ac, out bool flyable)) return flyable;
            return FlyableCache[ac] = ac.aircraftParameters != null && ac.unitPrefab != null
                && !EqualizerLogic.IsSegregatedAircraft(ac)
                && ac.unitPrefab.GetComponent<Aircraft>()?.weaponManager != null
                && ac.unitPrefab.GetComponentInChildren<Autopilot>(true) != null;
        }

        // Aircraft mods hook Hangar.CanSpawnAircraft and Hangar.GetAvailableAircraft to add
        // themselves, and some do slow work on every call. Asking them about every aircraft at
        // every hangar froze the game for over ten seconds per launch, so the lists are read directly.

        /// <summary>Whether a free hangar here lists and allows the aircraft, without calling the methods other mods hook.</summary>
        public static bool HasRoomFor(Airbase airbase, AircraftDefinition ac)
        {
            return FreeHangars(airbase).Any(h => Array.IndexOf(HangarAircraft(h), ac) >= 0 && AirfieldRules.Allows(h, ac));
        }

        private static IEnumerable<Hangar> FreeHangars(Airbase airbase)
        {
            if (airbase == null || airbase.disabled) return Enumerable.Empty<Hangar>();
            return airbase.hangars.Where(h => h != null && HangarAircraft(h) != null && h.Available);
        }

        /// <summary>Every type a free hangar lists. Not all of them may be allowed there; see <see cref="CanLaunch"/>.</summary>
        private static HashSet<AircraftDefinition> LaunchableTypes(FactionHQ hq)
        {
            PrepareHangars(hq, 2);
            var types = new HashSet<AircraftDefinition>();
            foreach (var entry in SortedAirbases(hq))
                foreach (Hangar hangar in FreeHangars(entry.airbase)) types.UnionWith(HangarAircraft(hangar));
            return types;
        }

        /// <summary>Whether the side can launch this type right now. Check it last: it looks through the hangars.</summary>
        private static bool CanLaunch(FactionHQ hq, AircraftDefinition ac, HashSet<AircraftDefinition> launchable)
        {
            return launchable.Contains(ac) && SortedAirbases(hq).Any(entry => HasRoomFor(entry.airbase, ac));
        }

        /// <summary>Lets the mods that add their aircraft on the first call do so, a few hangars at a time.</summary>
        private static void PrepareHangars(FactionHQ hq, int count)
        {
            foreach (var entry in SortedAirbases(hq))
            {
                foreach (Hangar hangar in FreeHangars(entry.airbase).ToList())
                {
                    if (!PreparedHangars.Add(hangar)) continue;
                    hangar.GetAvailableAircraft();
                    if (--count <= 0) return;
                }
            }
        }

        /// <summary>How many AI aircraft the faction may have in the air; the same sum as the game's.</summary>
        private static float AircraftLimit(FactionHQ hq, int players)
        {
            int enemies = FactionRegistry.GetAllHQs().Where(o => o != hq).Sum(o => o.GetPlayers(sortByScore: false).Count);
            return hq.AIAircraftLimit + enemies * hq.addAIPerEnemyPlayer - players * hq.reduceAIPerFriendlyPlayer;
        }

        /// <summary>AI aircraft in the air, with FQ-102 Hydras counted as a quarter like their own mod does.</summary>
        private static float Flying(FactionHQ hq)
        {
            return ActiveAircraft(hq).Sum(a => a != null && a.definition != null && a.definition.jsonKey == "P_MiniDrone1" ? 0.25f : 1f);
        }

        public static Attempt Begin(FactionHQ hq)
        {
            Current = null;
            if (!Active) return null;

            var attempt = new Attempt { HQ = hq, Timer = System.Diagnostics.Stopwatch.StartNew() };
            int players = hq.GetPlayers(sortByScore: false).Count;
            float limit = AircraftLimit(hq, players);
            if (Flying(hq) < limit) Choose(attempt, hq.reserveAirframes + players * hq.extraReservesPerPlayer, limit);

            attempt.ChooseTime = attempt.Timer.Elapsed.TotalMilliseconds;

            // From here the patches below offer the game this one aircraft and no other. With
            // nothing chosen the game finds nothing to launch and tries again in a few seconds.
            Current = attempt;
            return attempt;
        }

        private static void Choose(Attempt attempt, int reserve, float limit)
        {
            FactionHQ hq = attempt.HQ;
            FactionState state = StateOf(hq);
            HashSet<AircraftDefinition> launchable = LaunchableTypes(hq);
            List<AircraftDefinition> slots = Encyclopedia.i.aircraft.Where(ac => ac != null
                && hq.GetUnitSupply(ac) > reserve
                && (EqualizerLogic.IsVanillaAircraft(ac) || state.MissionStock.Contains(ac))
                && !EqualizerLogic.IsSegregatedAircraft(ac)
                && UseOf(ac) != AiUse.AceOnly
                && CanLaunch(hq, ac, launchable)).ToList();
            if (slots.Count == 0) return;

            attempt.Slot = slots[Random.Range(0, slots.Count)];
            if (FactionArsenals.Allows(attempt.Slot, hq))
                attempt.Pick = StandInFor(attempt.Slot, hq, state, limit, launchable) ?? attempt.Slot;
            else if (!ReplaceFromArsenal(attempt, slots, state, limit, launchable)) return;

            // The game only launches types it has in stock: lend it one until the attempt ends.
            attempt.StockBefore = hq.GetUnitSupply(attempt.Pick);
            attempt.StockOffered = Math.Max(attempt.StockBefore, reserve + 1);
            if (attempt.StockOffered != attempt.StockBefore)
                hq.ModifyUnitSupply(attempt.Pick, attempt.StockOffered - attempt.StockBefore);
        }

        // A known submarine makes its hunters about as likely as a common type.
        private const float HunterBoost = 4f;

        private static bool IsSubmarineHunter(AircraftDefinition ac) => (JobsOf(ac) & AiJob.SubmarineHunter) != 0;

        /// <summary>
        /// Picks an aircraft of the side's own arsenal for a stocked one of the other side: one with the same job, or one
        /// for another stocked aircraft, or as a last resort one with any job. False if the side can launch none.
        /// </summary>
        private static bool ReplaceFromArsenal(Attempt attempt, List<AircraftDefinition> slots, FactionState state,
            float limit, HashSet<AircraftDefinition> launchable)
        {
            FactionHQ hq = attempt.HQ;
            List<AircraftDefinition> order = slots.Where(ac => ac != attempt.Slot).OrderBy(_ => Random.value).Prepend(attempt.Slot).ToList();
            foreach (bool anyJob in new[] { false, true })
            {
                foreach (AircraftDefinition slot in order)
                {
                    AircraftDefinition pick = !anyJob && FactionArsenals.Allows(slot, hq) ? slot
                        : StandInFor(slot, hq, state, limit, launchable, required: true, anyJob);
                    if (pick == null) continue;
                    attempt.Slot = slot;
                    attempt.Pick = pick;
                    return true;
                }
            }
            if (!state.NothingToLaunch)
                EqualizerPlugin.Log.LogWarning($"Faction arsenals: {hq.faction?.factionName} has no aircraft of its own that its bases can launch now");
            state.NothingToLaunch = true;
            return false;
        }

        /// <summary>
        /// An aircraft to launch in place of the stocked one, or null for the stocked one itself. When one is
        /// <paramref name="required"/>, the game's own aircraft are on offer too, and null means that there is none.
        /// </summary>
        private static AircraftDefinition StandInFor(AircraftDefinition slot, FactionHQ hq, FactionState state,
            float limit, HashSet<AircraftDefinition> launchable, bool required = false, bool anyJob = false)
        {
            AiJob jobs = anyJob ? ~AiJob.None : JobsOf(slot);
            List<Aircraft> flying = ActiveAircraft(hq);
            int FlyingOf(AircraftDefinition ac) => flying.Count(a => a != null && a.definition == ac);
            int rareFlying = flying.Count(a => a != null && a.definition != null && UseOf(a.definition) == AiUse.Rare);
            int rareRoom = AiMix.RareLimit(limit, MaxRareShare.Value, RareSquadron.Value) - rareFlying;
            // A new Rare type waits until its whole squadron fits, so they fly as a group and not as one of each.
            bool RareFits(AircraftDefinition ac) => FlyingOf(ac) < RareSquadron.Value
                && rareRoom >= (state.Forming.ContainsKey(ac) ? 1 : RareSquadron.Value);

            int rankLimit = AiMix.RankLimit(RankOf(slot), NetworkSceneSingleton<MissionManager>.i.MissionTime / 60f, StartRank.Value, MinutesPerRank.Value);

            List<AircraftDefinition> Pool(int highestRank) => Encyclopedia.i.aircraft.Where(ac => ac != null && ac != slot
                && (required || !EqualizerLogic.IsVanillaAircraft(ac))
                && RankOf(ac) <= highestRank
                && (JobsOf(ac) & jobs) != 0
                && UseOf(ac) != AiUse.AceOnly
                && (UseOf(ac) != AiUse.Rare || RareFits(ac))
                && FactionArsenals.Allows(ac, hq)
                && (EqualizerLogic.IsVanillaAircraft(ac) || EqualizerPlugin.Instance.IsAircraftAllowed(ac, hq))
                && !(hq.restrictedAircraft != null && hq.restrictedAircraft.Contains(ac.jsonKey))
                && CanAiFly(ac)
                && CanLaunch(hq, ac, launchable)).ToList();

            List<AircraftDefinition> pool = Pool(rankLimit);
            if (required)
            {
                if (pool.Count == 0) pool = Pool(int.MaxValue);
                // The game's own and modded aircraft share the launches as they do for a stocked aircraft of this side.
                List<AircraftDefinition> modded = pool.Where(ac => !EqualizerLogic.IsVanillaAircraft(ac)).ToList();
                if (modded.Count > 0 && modded.Count < pool.Count)
                    pool = Random.value < AiMix.SwapChance(ModdedShare.Value, modded.Count) ? modded : pool.Except(modded).ToList();
            }
            else if (Random.value >= AiMix.SwapChance(ModdedShare.Value, pool.Count)) return null;

            bool submarine = pool.Any(IsSubmarineHunter) && ReadyLoadouts.KnowsEnemySubmarines(hq);
            List<float> weights = pool.Select(ac => AiMix.Weight(UseOf(ac), RareWeight.Value,
                FlyingOf(ac), state.Recent.Contains(ac), state.Forming.ContainsKey(ac))
                * (submarine && IsSubmarineHunter(ac) ? HunterBoost : 1f)).ToList();
            int index = AiMix.Draw(weights, Random.value);
            return index < 0 ? null : pool[index];
        }

        public static void End(Attempt attempt)
        {
            Current = null;
            if (attempt?.Pick == null) return;

            FactionHQ hq = attempt.HQ;
            FactionState state = StateOf(hq);
            int stock = hq.GetUnitSupply(attempt.Pick);
            bool launched = stock < attempt.StockOffered;
            if (attempt.Pick != attempt.Slot)
            {
                if (stock != attempt.StockBefore) hq.ModifyUnitSupply(attempt.Pick, attempt.StockBefore - stock);
                if (launched)
                {
                    hq.ModifyUnitSupply(attempt.Slot, -1);
                    if (!state.StandIns.TryGetValue(attempt.Pick, out Queue<AircraftDefinition> slots))
                        state.StandIns[attempt.Pick] = slots = new Queue<AircraftDefinition>();
                    slots.Enqueue(attempt.Slot);
                }
            }
            if (!launched) return;

            if (UseOf(attempt.Pick) == AiUse.Rare)
            {
                state.Forming.TryGetValue(attempt.Pick, out int sent);
                if (sent + 1 < RareSquadron.Value) state.Forming[attempt.Pick] = sent + 1;
                else state.Forming.Remove(attempt.Pick);
            }

            state.Recent.Enqueue(attempt.Pick);
            while (state.Recent.Count > 4) state.Recent.Dequeue();
            if (LogLaunches.Value)
                EqualizerPlugin.Log.LogInfo($"AI launch, {hq.faction?.factionName}: {attempt.Pick.unitName}"
                    + (attempt.Pick == attempt.Slot ? "" : $" in place of {attempt.Slot.unitName}") + $", loadout \"{attempt.Loadout}\", took {attempt.Timer.ElapsedMilliseconds} ms"
                    + $" (choosing {attempt.ChooseTime:0.0}, arming {attempt.ArmTime:0.0}, spawning {attempt.SpawnTime:0.0})");
        }

        /// <summary>Puts the stocked airframe back when the modded aircraft flying in its place lands.</summary>
        public static void Landed(FactionHQ hq, AircraftDefinition ac, int stockBefore)
        {
            // The game may have handed the airframe to a player who had reserved one.
            if (hq.GetUnitSupply(ac) <= stockBefore) return;
            if (!StateOf(hq).StandIns.TryGetValue(ac, out Queue<AircraftDefinition> slots) || slots.Count == 0) return;
            hq.ModifyUnitSupply(ac, -1);
            hq.ModifyUnitSupply(slots.Dequeue(), 1);
        }
    }

    [HarmonyPatch(typeof(FactionHQ), "DeployAIAircraft")]
    public static class FactionHQ_DeployAIAircraft_Patch
    {
        public static void Prefix(FactionHQ __instance, out AiDeployment.Attempt __state)
        {
            __state = null;
            try
            {
                __state = AiDeployment.Begin(__instance);
            }
            catch (Exception e)
            {
                EqualizerPlugin.Log.LogError($"Choosing an AI aircraft failed, leaving it to the game: {e}");
            }
        }

        public static void Finalizer(AiDeployment.Attempt __state)
        {
            AiDeployment.End(__state);
        }
    }

    [HarmonyPatch(typeof(Airbase), nameof(Airbase.CanSpawnAircraft))]
    public static class Airbase_CanSpawnAircraft_Patch
    {
        /// <summary>During an attempt, answers for every aircraft but the chosen one without asking the hangars.</summary>
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Airbase __instance, AircraftDefinition definition, ref bool __result)
        {
            AiDeployment.Attempt attempt = AiDeployment.Current;
            if (attempt == null) return true;
            if (definition == attempt.Pick && AiDeployment.HasRoomFor(__instance, definition)) return true;
            __result = false;
            return false;
        }

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Airbase __instance, bool __result)
        {
            if (__result && AiDeployment.Current != null) AiDeployment.Current.Airbase = __instance;
        }
    }

    [HarmonyPatch(typeof(AircraftParameters), nameof(AircraftParameters.GetRandomStandardLoadout))]
    public static class AircraftParameters_GetRandomStandardLoadout_Patch
    {
        [HarmonyPriority(Priority.Last)]
        public static void Postfix(AircraftDefinition definition, FactionHQ hq, ref StandardLoadout __result)
        {
            AiDeployment.Attempt attempt = AiDeployment.Current;
            if (attempt == null || definition != attempt.Pick) return;
            double start = attempt.Timer.Elapsed.TotalMilliseconds;
            __result = AiWeapons.Choose(__result, definition, AiDeployment.JobsOf(attempt.Slot), hq, attempt.Airbase);
            attempt.ArmTime += attempt.Timer.Elapsed.TotalMilliseconds - start;
            attempt.Loadout = __result?.Name ?? "";
        }
    }

    /// <summary>Times the game's own spawning, other mods' work on it included, for the launch log.</summary>
    [HarmonyPatch(typeof(Spawner), nameof(Spawner.SpawnAircraft))]
    public static class Spawner_SpawnAircraft_Patch
    {
        [HarmonyPriority(Priority.First)]
        public static void Prefix(out double __state)
        {
            __state = AiDeployment.Current?.Timer.Elapsed.TotalMilliseconds ?? 0;
        }

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(double __state)
        {
            AiDeployment.Attempt attempt = AiDeployment.Current;
            if (attempt != null) attempt.SpawnTime += attempt.Timer.Elapsed.TotalMilliseconds - __state;
        }
    }

    [HarmonyPatch(typeof(Aircraft), nameof(Aircraft.ReturnToInventory))]
    public static class Aircraft_ReturnToInventory_Patch
    {
        public static void Prefix(Aircraft __instance, out int __state)
        {
            bool ai = __instance.Player == null && __instance.NetworkHQ != null;
            __state = ai ? __instance.NetworkHQ.GetUnitSupply(__instance.definition) : int.MaxValue;
        }

        public static void Postfix(Aircraft __instance, int __state)
        {
            if (__state != int.MaxValue && __instance.definition is AircraftDefinition ac)
                AiDeployment.Landed(__instance.NetworkHQ, ac, __state);
        }
    }
}

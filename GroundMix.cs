using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EqualizerMod
{
    /// <summary>
    /// Lets a depot send out a modded vehicle in place of the vanilla one it was about to spawn.
    /// Factories, convoys and missions only ever stock vanilla vehicles, so without this no modded
    /// one is seen outside missions that place it. The vanilla vehicle's stock pays for the
    /// stand-in, so a side never gets more vehicles than the mission gives it.
    /// Missions also hold back several of each type before a depot may send any out, and most
    /// factories need far longer than a normal flight to get past that. So a stand-in drawn for a
    /// vehicle fresh from a factory leaves the nearest free depot right away.
    /// </summary>
    public static class GroundMix
    {
        /// <summary>
        /// Modded vehicles and the vanilla ones they may replace, which do the same work. Most keep to one side by
        /// replacing only vehicles that side has: the game gives AFV8, HLT and MBT to Boscali, and Linebreaker, Truck2
        /// and MBT1 to Primeva. For the ones both sides have, see <see cref="UnitTables.VehicleSide"/>.
        /// </summary>
        public static readonly Dictionary<string, string[]> StandsInFor = UnitTables.StandsInFor;

        private static bool OnItsSide(string key, FactionHQ hq)
        {
            return !UnitTables.VehicleSide.TryGetValue(key, out string side)
                || string.Equals(hq.faction?.factionName, side, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Strong vehicles, and support ones a side needs few of, are picked a quarter as often.</summary>
        private const float RareWeight = 0.25f;

        /// <summary>Older tanks are picked more often at the start of a match and like any other later on.</summary>
        private const float EarlyWeight = 3f;
        private const float EarlyMinutes = 30f;

        private static float WeightOf(string key, float missionMinutes)
        {
            if (UnitTables.RareVehicles.Contains(key)) return RareWeight;
            return UnitTables.EarlyVehicles.Contains(key) ? Mathf.Lerp(EarlyWeight, 1f, missionMinutes / EarlyMinutes) : 1f;
        }

        public static BepInEx.Configuration.ConfigEntry<float> ModdedShare;

        public static void BindConfig(BepInEx.Configuration.ConfigFile config)
        {
            ModdedShare = config.Bind("Ground Mix", "Modded Share", 0.4f, new BepInEx.Configuration.ConfigDescription(
                "Chance that a depot sends out a modded vehicle in place of a vanilla one that does the same work, where one is installed. Also the chance that a vehicle fresh from a factory is replaced and sent out right away. 0 keeps depots vanilla.",
                new BepInEx.Configuration.AcceptableValueRange<float>(0f, 1f)));
        }

        /// <summary>
        /// Whether a depot may send out a stand-in for the vehicle it was asked for. A mod whose commanders order
        /// exact vehicles turns this off for its own missions and asks <see cref="ShareOf"/> what a side may order.
        /// Vehicles fresh from a factory are still replaced.
        /// </summary>
        public static bool DepotsSwap = true;

        /// <summary>
        /// How often a side should field a vehicle compared with an ordinary one: 1 for ordinary and vanilla ones,
        /// less for rare ones, and 0 for one that is not for this side or not for ordinary AI at all.
        /// </summary>
        public static float ShareOf(VehicleDefinition vehicle, FactionHQ hq)
        {
            if (vehicle == null || hq == null) return 0f;
            if (!FactionArsenals.Allows(vehicle, hq)) return 0f;
            if (EqualizerLogic.IsVanillaGround(vehicle)) return 1f;
            if (!StandsInFor.TryGetValue(vehicle.jsonKey, out string[] replaced)
                || !replaced.Any(vanilla => IsUsedBy(vanilla, hq.faction?.factionName))
                || !OnItsSide(vehicle.jsonKey, hq)
                || !EqualizerPlugin.Instance.IsGroundSideAllowed(vehicle, hq)
                || (UnitTables.ShipHunters.Contains(vehicle.jsonKey) && !ReadyLoadouts.KnowsEnemyShips(hq))) return 0f;
            return WeightOf(vehicle.jsonKey, NetworkSceneSingleton<MissionManager>.i.MissionTime / 60f);
        }

        /// <summary>Whether a side has this vanilla vehicle in the game's own missions.</summary>
        public static bool IsUsedBy(string vanillaKey, string side)
        {
            bool Starts(string family) => vanillaKey.StartsWith(family, StringComparison.OrdinalIgnoreCase);
            bool Is(string key) => string.Equals(vanillaKey, key, StringComparison.OrdinalIgnoreCase);
            if (Is("HLT-E")) return true;
            if (Starts("AFV8") || Starts("HLT") || Is("MBT")) return !string.Equals(side, "Primeva", StringComparison.OrdinalIgnoreCase);
            if (Starts("Linebreaker") || Starts("Truck2") || Is("MBT1")) return !string.Equals(side, "Boscali", StringComparison.OrdinalIgnoreCase);
            return true;
        }

        /// <summary>
        /// The vehicle to send out: a modded stand-in, or the one the depot was asked for. With faction arsenals, a
        /// vehicle of the other side first becomes this side's own of that kind.
        /// </summary>
        public static VehicleDefinition Pick(VehicleDefinition asked, FactionHQ hq)
        {
            if (asked == null || hq == null || AiDeployment.MissionSkipped()) return asked;
            asked = FactionArsenals.OwnVehicle(asked, hq);
            List<VehicleDefinition> pool = StandsInFor
                .Where(entry => entry.Value.Contains(asked.jsonKey, StringComparer.OrdinalIgnoreCase) && OnItsSide(entry.Key, hq))
                .Select(entry => Encyclopedia.Lookup.TryGetValue(entry.Key, out UnitDefinition found) ? found as VehicleDefinition : null)
                .Where(modded => modded != null && modded.unitPrefab != null && EqualizerPlugin.Instance.IsGroundSideAllowed(modded, hq))
                .Where(modded => !UnitTables.ShipHunters.Contains(modded.jsonKey) || ReadyLoadouts.KnowsEnemyShips(hq))
                .ToList();
            if (pool.Count == 0) return asked;
            float minutes = NetworkSceneSingleton<MissionManager>.i.MissionTime / 60f;
            List<float> weights = pool.Select(modded => WeightOf(modded.jsonKey, minutes)).ToList();
            // With only a Rare stand-in on offer, the swap itself becomes rare.
            float chance = AiMix.SwapChance(ModdedShare.Value, pool.Count) * Math.Min(1f, weights.Sum());
            if (Random.value >= chance) return asked;
            int index = AiMix.Draw(weights, Random.value);
            return index < 0 ? asked : pool[index];
        }

        private static readonly AccessTools.FieldRef<FactionHQ, List<(VehicleDepot depot, float priority)>> DepotsRef =
            AccessTools.FieldRefAccess<FactionHQ, List<(VehicleDepot depot, float priority)>>("depotSorted");

        /// <summary>
        /// Call when a factory has added a vehicle to a side's stock. Sends out a stand-in for it,
        /// if one is drawn and a depot is free. Otherwise the vehicle stays in stock as usual.
        /// </summary>
        public static void FactoryBuilt(VehicleDefinition built, FactionHQ hq)
        {
            VehicleDefinition pick = Pick(built, hq);
            if (pick == FactionArsenals.OwnVehicle(built, hq)) return;

            // The game keeps this list sorted with the depots closest to the fighting first.
            foreach ((VehicleDepot depot, float _) in DepotsRef(hq))
            {
                if (depot == null || depot.Disabled || !depot.TrySpawnVehicle(pick)) continue;
                hq.ModifyUnitSupply(built, -1);
                if (AiDeployment.LogLaunches.Value)
                    EqualizerPlugin.Log.LogInfo($"Depot, {hq.faction?.factionName}: {pick.unitName} in place of {built.unitName}, fresh from the factory");
                return;
            }
        }
    }

    /// <summary>
    /// Runs before the depot spawns. The game takes the vehicle it asked for out of stock, not the
    /// one that rolled out, so nothing else has to change.
    /// </summary>
    [HarmonyPatch(typeof(VehicleDepot), "TrySpawnVehicle")]
    public static class VehicleDepot_StandIn_Patch
    {
        public static void Prefix(VehicleDepot __instance, ref VehicleDefinition vehicleDefinition, out VehicleDefinition __state)
        {
            __state = vehicleDefinition;
            if (EqualizerPlugin.EqualizeEnabled.Value && GroundMix.DepotsSwap) vehicleDefinition = GroundMix.Pick(vehicleDefinition, __instance.HQ);
        }

        public static void Postfix(VehicleDepot __instance, VehicleDefinition vehicleDefinition, bool __result, VehicleDefinition __state)
        {
            if (__result && vehicleDefinition != __state && AiDeployment.LogLaunches.Value)
                EqualizerPlugin.Log.LogInfo($"Depot, {__instance.HQ?.faction?.factionName}: {vehicleDefinition.unitName} in place of {__state.unitName}");
        }
    }
}

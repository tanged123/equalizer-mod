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
    /// </summary>
    public static class GroundMix
    {
        /// <summary>
        /// Modded vehicles and the vanilla ones they may replace, which do the same work. Left out on
        /// purpose: nuclear and hypersonic launchers, and anything that only works as part of a
        /// battery with its own radar or fire control, such as the Patriot and the S-300.
        /// </summary>
        public static readonly Dictionary<string, string[]> StandsInFor = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Aryx_ADLT_01"] = new[] { "MBT", "MBT1" },
            ["Aryx_FRCV_Artillery"] = new[] { "HLT-MART", "Truck2-MLRS" },
            ["Aryx_CRVL_1_Recon"] = new[] { "LCV45", "Truck2-MRAP" },
            ["Aryx_CRVL_1_Mortar"] = new[] { "LightTruck1_AT", "6x6_1_AT" },
            ["Aryx_HeavyCEV"] = new[] { "HLT-E" },
            ["Aryx_MC260_HLT-ML"] = new[] { "HLT-M" },
            ["cwsp_Shilka"] = new[] { "SPAAG1", "SPAAG2" },
            ["cwsp_Osa"] = new[] { "AFV8_SAM", "Linebreaker_SAM" },
            ["cwsp_Strela10"] = new[] { "AFV8_SAM", "Linebreaker_SAM" },
            ["cwsp_Adats"] = new[] { "AFV8_SAM", "Linebreaker_SAM" },
            ["cwsp_Buk"] = new[] { "RadarSAM1" }
        };

        public static BepInEx.Configuration.ConfigEntry<float> ModdedShare;

        public static void BindConfig(BepInEx.Configuration.ConfigFile config)
        {
            ModdedShare = config.Bind("Ground Mix", "Modded Share", 0.4f, new BepInEx.Configuration.ConfigDescription(
                "Chance that a depot sends out a modded vehicle in place of a vanilla one that does the same work, where one is installed. 0 keeps depots vanilla.",
                new BepInEx.Configuration.AcceptableValueRange<float>(0f, 1f)));
        }

        /// <summary>The vehicle to send out: a modded stand-in, or the one the depot was asked for.</summary>
        public static VehicleDefinition Pick(VehicleDefinition asked, FactionHQ hq)
        {
            if (asked == null || hq == null || AiDeployment.MissionSkipped()) return asked;
            List<VehicleDefinition> pool = StandsInFor
                .Where(entry => entry.Value.Contains(asked.jsonKey, StringComparer.OrdinalIgnoreCase))
                .Select(entry => Encyclopedia.Lookup.TryGetValue(entry.Key, out UnitDefinition found) ? found as VehicleDefinition : null)
                .Where(modded => modded != null && modded.unitPrefab != null && EqualizerPlugin.Instance.IsGroundSideAllowed(modded, hq))
                .ToList();
            if (Random.value >= AiMix.SwapChance(ModdedShare.Value, pool.Count)) return asked;
            return pool[Random.Range(0, pool.Count)];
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
            if (EqualizerPlugin.EqualizeEnabled.Value) vehicleDefinition = GroundMix.Pick(vehicleDefinition, __instance.HQ);
        }

        public static void Postfix(VehicleDepot __instance, VehicleDefinition vehicleDefinition, bool __result, VehicleDefinition __state)
        {
            if (__result && vehicleDefinition != __state && AiDeployment.LogLaunches.Value)
                EqualizerPlugin.Log.LogInfo($"Depot, {__instance.HQ?.faction?.factionName}: {vehicleDefinition.unitName} in place of {__state.unitName}");
        }
    }
}

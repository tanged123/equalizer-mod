using System;
using System.Reflection;
using HarmonyLib;

namespace EqualizerMod
{
    /// <summary>
    /// Asks the Airfield Limits plugin, where it is installed, whether an aircraft may fly from a
    /// hangar. It refuses modded aircraft that are too big for an airfield and land-based ones on
    /// ships, although the hangars still list them.
    /// </summary>
    public static class AirfieldRules
    {
        private static bool _looked;
        private static Func<Hangar, AircraftDefinition, bool> _allows;

        public static bool Allows(Hangar hangar, AircraftDefinition ac)
        {
            if (!_looked)
            {
                _looked = true;
                _allows = Find();
            }
            return _allows == null || _allows(hangar, ac);
        }

        /// <summary>The plugin's method, or null without it or with a version older than 1.1.0.</summary>
        private static Func<Hangar, AircraftDefinition, bool> Find()
        {
            MethodInfo method = AccessTools.TypeByName("AirfieldLimits.Plugin")
                ?.GetMethod("Allows", new[] { typeof(Hangar), typeof(AircraftDefinition) });
            if (method == null || !method.IsStatic || method.ReturnType != typeof(bool)) return null;
            EqualizerPlugin.Log.LogInfo("AI aircraft follow the rules of Airfield Limits.");
            return (Func<Hangar, AircraftDefinition, bool>)method.CreateDelegate(typeof(Func<Hangar, AircraftDefinition, bool>));
        }
    }
}

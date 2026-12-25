using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace EqualizerMod
{
    /// <summary>
    /// The F-35A mod refreshes its weapon bays every time any hangar is asked about any aircraft,
    /// a few milliseconds each. One AI launch asks several times in a single frame, which shows as
    /// a hitch. This lets the refresh run at most once every few seconds when a hangar check asks
    /// for it; the mod's own direct refreshes are not touched.
    /// </summary>
    public static class HangarCheckCost
    {
        private const double SecondsBetweenRefreshes = 10;

        private static readonly Stopwatch SinceRefresh = new Stopwatch();
        private static bool _installed;
        private static bool _inHangarCheck;

        /// <summary>Call once all plugins are loaded. Does nothing without the F-35A mod.</summary>
        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            try
            {
                Assembly mod = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "F35A.Vector");
                if (mod == null) return;
                MethodInfo check = AccessTools.Method(mod.GetType("Vector2080.Plugin"), "EnsureHangar");
                MethodInfo refresh = AccessTools.Method(mod.GetType("Vector2080.Bay"), "Refill");
                if (check == null || refresh == null)
                {
                    EqualizerPlugin.Log.LogWarning("The F-35A mod has changed; its hangar checks are left as they are.");
                    return;
                }
                var harmony = new Harmony("com.equalizer.unified.hangarchecks");
                harmony.Patch(refresh, new HarmonyMethod(typeof(HangarCheckCost), nameof(BeforeRefresh)));
                harmony.Patch(check, new HarmonyMethod(typeof(HangarCheckCost), nameof(BeforeCheck)),
                    finalizer: new HarmonyMethod(typeof(HangarCheckCost), nameof(AfterCheck)));
                EqualizerPlugin.Log.LogInfo("F-35A hangar checks: weapon refresh limited to once every 10 seconds.");
            }
            catch (Exception e)
            {
                EqualizerPlugin.Log.LogWarning($"F-35A hangar checks are left as they are: {e.Message}");
            }
        }

        private static void BeforeCheck()
        {
            _inHangarCheck = true;
        }

        private static void AfterCheck()
        {
            _inHangarCheck = false;
        }

        private static bool BeforeRefresh()
        {
            if (_inHangarCheck && SinceRefresh.IsRunning && SinceRefresh.Elapsed.TotalSeconds < SecondsBetweenRefreshes) return false;
            SinceRefresh.Restart();
            return true;
        }
    }
}

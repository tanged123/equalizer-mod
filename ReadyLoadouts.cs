using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NuclearOption.SavedMission;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EqualizerMod
{
    /// <summary>What a loadout can be used against.</summary>
    [Flags]
    public enum Targets
    {
        None = 0,
        Air = 1,
        Surface = 2
    }

    /// <summary>
    /// Which of an aircraft's ready-made loadouts suits a launch. Free of Unity types on purpose, so
    /// the choice can be run and checked outside the game.
    /// </summary>
    public static class LoadoutMix
    {
        private const AiJob AnyStrike = AiJob.Prop | AiJob.Light | AiJob.Attack | AiJob.Bomber | AiJob.AttackHelo | AiJob.Drone;

        // The jobs whose aircraft fly each kind of loadout. Kinds that are missing here, such as
        // Multirole and Stealth, go by what their weapons can hit.
        private static readonly Dictionary<string, AiJob> JobsByName = new Dictionary<string, AiJob>
        {
            ["Air to air"] = AiJob.Fighter | AiJob.Light | AiJob.Drone,
            ["Long range"] = AiJob.Fighter,
            ["Close support"] = AiJob.Prop | AiJob.Light | AiJob.Attack | AiJob.AttackHelo | AiJob.UtilityHelo | AiJob.Drone,
            ["Gunship"] = AiJob.Attack | AiJob.AttackHelo | AiJob.UtilityHelo | AiJob.Transport,
            ["Strike"] = AnyStrike,
            ["Bombing"] = AiJob.Attack | AiJob.Bomber,
            ["Cruise missiles"] = AiJob.Bomber,
            ["Anti-ship"] = AnyStrike,
            ["Submarine hunt"] = AiJob.Bomber | AiJob.AttackHelo | AiJob.UtilityHelo,
            ["SEAD"] = AiJob.Attack | AiJob.Bomber | AiJob.Support,
            ["Jamming"] = AiJob.Support,
            ["Radar patrol"] = AiJob.Support,
            ["Drones"] = AiJob.Bomber | AiJob.Transport | AiJob.Support
        };

        private const AiJob AirJobs = AiJob.Fighter | AiJob.Light | AiJob.Drone;

        public static bool Fits(string name, AiJob job, Targets targets)
        {
            if (JobsByName.TryGetValue(name ?? "", out AiJob jobs)) return (jobs & job) != 0;
            return ((targets & Targets.Air) != 0 && (job & AirJobs) != 0)
                || ((targets & Targets.Surface) != 0 && (job & AnyStrike) != 0);
        }

        /// <summary>
        /// The share of flights each loadout gets, for a list that starts with the aircraft's
        /// strength. That one takes half of them, or a third when it does not suit the job. The
        /// others share the rest, and those that suit the job come up three times as often.
        /// </summary>
        public static float[] Weights(IList<bool> fits, bool startsWithStrength)
        {
            var weights = new float[fits.Count];
            int first = startsWithStrength ? 1 : 0;
            float total = 0f;
            for (int i = first; i < weights.Length; i++) total += weights[i] = fits[i] ? 3f : 1f;
            for (int i = first; i < weights.Length; i++) weights[i] /= total;
            if (startsWithStrength && weights.Length > 0) weights[0] = fits[0] ? 1f : 0.5f;
            return weights;
        }
    }

    /// <summary>
    /// Arms AI aircraft with the ready-made loadouts of the Modpack Balance plugin, where it is
    /// installed. The first one of an aircraft shows its strength, the others its further jobs.
    /// </summary>
    public static class ReadyLoadouts
    {
        private static readonly StandardLoadout[] None = Array.Empty<StandardLoadout>();
        private static bool _looked;
        private static Func<AircraftDefinition, StandardLoadout[]> _for;

        /// <summary>A copy of a loadout that suits the job the aircraft is launched for, or null without one.</summary>
        public static StandardLoadout Choose(AircraftDefinition definition, WeaponManager weapons, AiJob job, FactionHQ hq, Airbase airbase)
        {
            StandardLoadout[] all = For(definition);
            if (all.Length == 0) return null;

            var usable = new List<StandardLoadout>();
            bool hasStrength = false;
            Lazy<HashSet<string>> known = new Lazy<HashSet<string>>(() => KnownTargets(hq));
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].disabled || !IsWorthwhile(all[i].Name, known)) continue;
                StandardLoadout allowed = Allowed(all[i], weapons, hq, airbase);
                if (allowed == null) continue;
                hasStrength |= i == 0;
                usable.Add(allowed);
            }
            if (usable.Count == 0) return null;

            List<bool> fits = usable.Select(p => LoadoutMix.Fits(p.Name, job, TargetsOf(p))).ToList();
            return usable[Math.Max(0, AiMix.Draw(LoadoutMix.Weights(fits, hasStrength), Random.value))];
        }

        private static StandardLoadout[] For(AircraftDefinition definition)
        {
            if (!_looked)
            {
                _looked = true;
                _for = Find();
            }
            return _for?.Invoke(definition) ?? None;
        }

        /// <summary>The plugin's method, or null without it or with a version that has no such list.</summary>
        private static Func<AircraftDefinition, StandardLoadout[]> Find()
        {
            MethodInfo method = AccessTools.TypeByName("ModpackBalance.ReadyLoadouts")
                ?.GetMethod("For", new[] { typeof(AircraftDefinition) });
            if (method == null || !method.IsStatic || method.ReturnType != typeof(StandardLoadout[])) return null;
            EqualizerPlugin.Log.LogInfo("AI aircraft use the ready-made loadouts of Modpack Balance.");
            return (Func<AircraftDefinition, StandardLoadout[]>)method.CreateDelegate(typeof(Func<AircraftDefinition, StandardLoadout[]>));
        }

        /// <summary>Specialised loadouts wait until the faction knows of something to use them on.</summary>
        private static bool IsWorthwhile(string name, Lazy<HashSet<string>> known)
        {
            return name != "Anti-ship" && name != "Submarine hunt" && name != "SEAD" || known.Value.Contains(name);
        }

        /// <summary>The specialised loadouts that the enemies on the faction's map give a reason for.</summary>
        private static HashSet<string> KnownTargets(FactionHQ hq)
        {
            var known = new HashSet<string>();
            foreach (PersistentID id in hq.trackingDatabase.Keys)
            {
                if (!UnitRegistry.TryGetUnit(id, out Unit unit) || unit == null || unit.disabled || unit.NetworkHQ == hq) continue;
                if (unit is Ship)
                {
                    // The submarine mod's boats are ships to the game. Their keys all start like this.
                    bool submarine = unit.definition?.jsonKey != null && unit.definition.jsonKey.StartsWith("LVT_", StringComparison.Ordinal);
                    known.Add(submarine ? "Submarine hunt" : "Anti-ship");
                }
                if (!(unit is Aircraft) && unit.radar is Radar) known.Add("SEAD");
                if (known.Count == 3) break;
            }
            return known;
        }

        /// <summary>
        /// A copy without the weapons this faction may not use here, or null if that leaves less
        /// than half of what the loadout is for.
        /// </summary>
        private static StandardLoadout Allowed(StandardLoadout ready, WeaponManager weapons, FactionHQ hq, Airbase airbase)
        {
            HardpointSet[] sets = weapons.hardpointSets;
            if (ready.loadout == null || ready.loadout.mounts.Count != sets.Length) return null;

            Loadout loadout = ready.loadout.Clone();
            for (int i = 0; i < sets.Length; i++)
            {
                WeaponMount mount = loadout.mounts[i].WeaponMount;
                if (mount == null) continue;
                bool allowed = WeaponChecker.MountAllowedHQ(mount, hq)
                    && WeaponChecker.MountAllowedAirbase(mount, airbase)
                    && WeaponChecker.MountAllowedHardpoint(mount, sets[i])
                    && !(mount.info != null && mount.info.nuclear)
                    && !(AiDeployment.BlockMega.Value && AiWeapons.IsMega(mount));
                if (!allowed) loadout.mounts[i] = Loadout.Mount.Empty;
            }

            int before = Weapons(ready.loadout, sets);
            if (before == 0 || Weapons(loadout, sets) * 2 < before) return null;
            return new StandardLoadout { Name = ready.Name, loadout = loadout, FuelRatio = ready.FuelRatio };
        }

        /// <summary>
        /// Number of pylons with something the AI can use. Guns count only on an aircraft that
        /// carries nothing else, so a fighter without its missiles does not pass as armed.
        /// </summary>
        private static int Weapons(Loadout loadout, HardpointSet[] sets)
        {
            int guns = 0, others = 0;
            for (int i = 0; i < sets.Length; i++)
            {
                WeaponMount mount = loadout.mounts[i].WeaponMount;
                if (mount == null || !AiWeapons.IsUseful(mount)) continue;
                int pylons = Math.Max(1, sets[i].hardpoints.Count);
                if (mount.info != null && mount.info.gun) guns += pylons;
                else others += pylons;
            }
            return others > 0 ? others : guns;
        }

        private static Targets TargetsOf(StandardLoadout preset)
        {
            Targets targets = Targets.None;
            foreach (Loadout.Mount mount in preset.loadout.mounts)
            {
                WeaponInfo info = mount.WeaponMount?.info;
                if (info == null || info.gun) continue;
                if (AiWeapons.AirValue(info) > 0f) targets |= Targets.Air;
                if (AiWeapons.SurfaceValue(info) > 0f) targets |= Targets.Surface;
            }
            return targets;
        }
    }
}

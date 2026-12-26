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
            ["Submarine hunt"] = AiJob.Bomber | AiJob.AttackHelo | AiJob.UtilityHelo | AiJob.Support,
            ["SEAD"] = AiJob.Attack | AiJob.Bomber | AiJob.Support,
            ["Jamming"] = AiJob.Support,
            ["AWACS"] = AiJob.Support,
            ["Missile defence"] = AiJob.Support,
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
        /// How often each loadout is flown, for a list that starts with the aircraft's strength. The
        /// strength comes up as often as all others that suit the job together, or half as often
        /// when it does not suit the job itself. The ones that don't suit it stay a rare exception.
        /// </summary>
        public static float[] Weights(IList<bool> fits, bool startsWithStrength)
        {
            int first = startsWithStrength ? 1 : 0;
            int suited = fits.Skip(first).Count(f => f), others = fits.Count - first - suited;
            var weights = new float[fits.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                if (i < first) weights[i] = fits[i] ? 1f : 0.5f;
                else weights[i] = fits[i] ? 1f / suited : 0.25f / others;
            }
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
        private static readonly HashSet<string> UndertowBoats = new HashSet<string> { "UT_Murmur", "UT_Scylla", "UT_Warden", "UT_Maelstrom", "UT_K99B" };
        private const float SubmarineContactAge = 600f;
        private static bool _looked;
        private static Func<AircraftDefinition, StandardLoadout[]> _for;

        /// <summary>A copy of a loadout that suits the job the aircraft is launched for, or null without one.</summary>
        public static StandardLoadout Choose(AircraftDefinition definition, WeaponManager weapons, AiJob job, FactionHQ hq, Airbase airbase)
        {
            StandardLoadout[] all = For(definition);
            if (all.Length == 0) return null;
            // An aircraft with nothing but specialised loadouts still flies those.
            return Choose(all, weapons, job, hq, airbase, false) ?? Choose(all, weapons, job, hq, airbase, true);
        }

        private static StandardLoadout Choose(StandardLoadout[] all, WeaponManager weapons, AiJob job, FactionHQ hq, Airbase airbase, bool anyTarget)
        {
            var usable = new List<StandardLoadout>();
            bool hasStrength = false;
            Lazy<HashSet<string>> known = new Lazy<HashSet<string>>(() => KnownTargets(hq));
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].disabled || !(anyTarget || IsWorthwhile(all[i].Name, known))) continue;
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

        /// <summary>Whether an enemy ship, other than a submarine, is on the faction's map.</summary>
        public static bool KnowsEnemyShips(FactionHQ hq)
        {
            return KnownTargets(hq).Contains("Anti-ship");
        }

        /// <summary>Whether an enemy submarine was heard or seen lately enough to search for it.</summary>
        public static bool KnowsEnemySubmarines(FactionHQ hq)
        {
            return KnownTargets(hq).Contains("Submarine hunt");
        }

        /// <summary>The specialised loadouts that the enemies on the faction's map give a reason for.</summary>
        private static HashSet<string> KnownTargets(FactionHQ hq)
        {
            var known = new HashSet<string>();
            foreach (KeyValuePair<PersistentID, TrackingInfo> seen in hq.trackingDatabase)
            {
                if (!UnitRegistry.TryGetUnit(seen.Key, out Unit unit) || unit == null || unit.disabled || unit.NetworkHQ == hq) continue;
                if (IsSubmarine(unit.definition?.jsonKey))
                {
                    // Contacts stay on the map for good, but a submarine doesn't stay where it was heard.
                    if (Time.timeSinceLevelLoad - seen.Value.lastSpottedTime < SubmarineContactAge) known.Add("Submarine hunt");
                }
                else if (unit is Ship) known.Add("Anti-ship");
                if (!(unit is Aircraft) && unit.radar is Radar) known.Add("SEAD");
                if (known.Count == 3) break;
            }
            return known;
        }

        /// <summary>To the game, the boats of the Submarine Pack ("LVT_...") are aircraft and those of Undertow are ships.</summary>
        public static bool IsSubmarine(string key)
        {
            return key != null && (key.StartsWith("LVT_", StringComparison.Ordinal) || UndertowBoats.Contains(key));
        }

        /// <summary>
        /// A copy without the weapons this faction may not use here, or null if that leaves less
        /// than half of what the loadout is for.
        /// </summary>
        private static StandardLoadout Allowed(StandardLoadout ready, WeaponManager weapons, FactionHQ hq, Airbase airbase)
        {
            HardpointSet[] sets = weapons.hardpointSets;
            Loadout loadout = AiWeapons.Fitted(ready.loadout, weapons);
            if (loadout == null) return null;

            int before = Weapons(loadout, sets);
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
                // The game rates most bombs a little against aircraft too, so the higher rating decides.
                float air = AiWeapons.AirValue(info), surface = AiWeapons.SurfaceValue(info);
                if (air > 0f && air >= surface) targets |= Targets.Air;
                if (surface > 0f && surface >= air) targets |= Targets.Surface;
            }
            return targets;
        }
    }
}

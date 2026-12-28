using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EqualizerMod
{
    /// <summary>Keeps oversized modded weapons off ordinary AI aircraft and arms the ones without a usable preset.</summary>
    public static class AiWeapons
    {
        // The game's own aircraft weapons. Missions already decide who gets those, nuclear ones
        // included, so they are never treated as oversized here.
        private static readonly HashSet<string> VanillaWeapons = new HashSet<string>
        {
            "AAM1_info", "AAM2_info", "AAM3_info", "AAM4_info", "ARH1_info", "ARM1_info", "ARM2_info", "AShM2_info",
            "AShM3_info", "CargoHook_info", "GTG1_info", "Grenade_40mm", "Grenade_40mm_short", "Gun12.7mm",
            "Gun12.7mm_Rotary", "Gun127mm_Guided_Naval", "Gun130mm_Tank", "Gun155mm_Guided", "Gun20mm_CIWS",
            "Gun20mm_Pod", "Gun20mm_Rotary", "Gun20mm_Rotary_Turret", "Gun23mm_Autocannon", "Gun25mm_Autocannon",
            "Gun25mm_Rotary", "Gun27mm_Autocannon", "Gun30mm_Chaingun_Turret", "Gun30mm_Rotary", "Gun30mm_Rotary_Turret",
            "Gun30mm_SPAAG", "Gun35mm_Autocannon", "Gun40mm_Naval", "Gun57mm_Aerial", "Gun57mm_Naval", "Gun57mm_Pod",
            "Gun57mm_SPAAG", "Gun7.5mm", "Gun70mm_RCL", "Gun76mm_Guided", "Gun76mm_Guided_Naval", "JATO_F", "JATO_R",
            "JammingPod1", "Laser_APS1", "Laser_APS2", "Laser_CargoJet1", "Laser_EW1", "Radar_CJ1", "Radome",
            "SpecialFlarePod_info", "SpecialSmokePod_info", "Submunition1_info", "Troopsx8_info", "UCAV1_internal_A2A",
            "UCAV1_internal_A2G", "UnitCargo", "ballisticMissile1_info", "ballisticMissile1_tacNuke_info", "info_AGM1",
            "info_AGM2", "info_AGM_heavy", "info_AGM_scanner1", "info_AShM1", "info_Bomb_cluster1", "info_CruiseMissile1",
            "info_CruiseMissile20kt", "info_blastFrag500", "info_bomb_125_1", "info_bomb_125_HD", "info_bomb_250_1",
            "info_bomb_250_glide", "info_bomb_500_glide", "info_bomb_demolition", "info_bomb_glide1",
            "info_bomb_penetrator1", "info_nuclearBomb1", "info_nuclearBomb1_strategic", "info_rocket1", "info_rocket2",
            "info_rocket_MLRS1"
        };

        private static readonly string[] UnarmedPresetNames = { "clean", "ferry", "unarmed" };
        private static readonly List<WeaponMount> Options = new List<WeaponMount>();
        private static string _namesSource;
        private static string[] _names = Array.Empty<string>();

        public static bool IsMega(WeaponMount mount)
        {
            if (mount == null || mount.info == null) return false;
            WeaponInfo info = mount.info;
            if (VanillaWeapons.Contains(info.name)) return false;
            if (info.nuclear || info.strategic) return true;
            if (info.costPerRound >= AiDeployment.MegaCost.Value && !IsOwnDrone(mount)) return true;
            if (info.blastDamage >= AiDeployment.MegaBlast.Value) return true;

            string source = AiDeployment.MegaNames.Value ?? "";
            if (source != _namesSource)
            {
                _names = source.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
                _namesSource = source;
            }
            return _names.Any(n => Has(info.name, n) || Has(info.weaponName, n) || Has(info.shortName, n)
                                   || Has(mount.name, n) || Has(mount.mountName, n));
        }

        /// <summary>
        /// The game's own drone with weapons of a mod's choice (the C-75 Mothership's classes). Its price is a whole
        /// aircraft's, which says nothing about how strong its weapons are.
        /// </summary>
        private static bool IsOwnDrone(WeaponMount mount)
        {
            MountedUnit carried = mount.prefab != null ? mount.prefab.GetComponentInChildren<MountedUnit>(true) : null;
            return carried != null && carried.definition != null && carried.definition.jsonKey == "UCAV1";
        }

        private static bool Has(string text, string part)
        {
            return text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// The preset the AI should fly. The game's own aircraft keep the one the game drew. Others
        /// get a ready-made loadout for the job, else one of their mod's presets, else one put
        /// together from what the pylons offer.
        /// </summary>
        /// <param name="job">The jobs of the stocked aircraft that this launch is for.</param>
        public static StandardLoadout Choose(StandardLoadout drawn, AircraftDefinition definition, AiJob job, FactionHQ hq, Airbase airbase)
        {
            // The game's own aircraft may fly any of their presets, as long as no mod put a mega weapon in it.
            if (drawn?.loadout != null && EqualizerLogic.IsVanillaAircraft(definition) && !HasMega(drawn)) return drawn;

            // A transport's own presets carry the troops and cargo it is launched for.
            bool carrier = (job & (AiJob.Transport | AiJob.UtilityHelo)) != 0;
            if (carrier && IsAcceptable(drawn)) return drawn;

            WeaponManager weapons = definition.unitPrefab.GetComponent<Aircraft>().weaponManager;
            StandardLoadout ready = ReadyLoadouts.Choose(definition, weapons, job, hq, airbase);
            if (ready != null) return ready;

            if (IsAcceptable(drawn)) return drawn;
            StandardLoadout[] presets = definition.aircraftParameters.StandardLoadouts ?? Array.Empty<StandardLoadout>();
            List<StandardLoadout> usable = presets
                .Where(p => IsAcceptable(p) && !p.disabled && p.AllowedByHQ(weapons, hq))
                .ToList();
            if (usable.Count > 0) return usable[Random.Range(0, usable.Count)];
            return UsualLoadout(definition, weapons, hq) ?? Build(definition, weapons, hq, airbase);
        }

        /// <summary>
        /// The player's default weapons, for a jammer or radar plane, which built loadouts would arm
        /// like a fighter, and for a bomber whose mod gives it no presets at all.
        /// </summary>
        private static StandardLoadout UsualLoadout(AircraftDefinition definition, WeaponManager weapons, FactionHQ hq)
        {
            Loadout usual = Fitted(definition.aircraftParameters.DefaultPlayerLoadout, weapons);
            if (usual == null) return null;

            AiJob jobs = AiDeployment.JobsOf(definition);
            StandardLoadout[] presets = definition.aircraftParameters.StandardLoadouts;
            bool bareBomber = (jobs & AiJob.Bomber) != 0 && (presets == null || presets.Length == 0);
            if ((jobs & AiJob.Support) == 0 && !bareBomber) return null;

            var preset = new StandardLoadout
            {
                Name = bareBomber ? "Equalizer default bombs" : "Equalizer support",
                loadout = usual,
                FuelRatio = definition.aircraftParameters.DefaultFuelLevel
            };
            bool nuclear = usual.mounts.Any(m => m.WeaponMount?.info != null && m.WeaponMount.info.nuclear);
            return !nuclear && IsAcceptable(preset) && preset.AllowedByHQ(weapons, hq) ? preset : null;
        }

        /// <summary>
        /// A copy with an entry for every station of the prefab, or null if it is made for other
        /// stations. The game compares the two counts when the aircraft appears and swaps a
        /// loadout that differs for the default one.
        /// </summary>
        internal static Loadout Fitted(Loadout loadout, WeaponManager weapons)
        {
            if (loadout == null) return null;
            Loadout copy = loadout.Clone();
            HardpointSet[] sets = weapons.hardpointSets;
            if (copy.mounts.Count == sets.Count(s => !IsMenuStore(s)))
            {
                for (int i = 0; i < sets.Length; i++)
                    if (IsMenuStore(sets[i])) copy.mounts.Insert(i, Loadout.Mount.Empty);
            }
            return copy.mounts.Count == sets.Length ? copy : null;
        }

        /// <summary>
        /// Whether a station only holds the choices for a menu. The BG-280 Bastion's prefab has one
        /// until a player has launched that aircraft, and its mod removes it from aircraft that spawn.
        /// </summary>
        private static bool IsMenuStore(HardpointSet set)
        {
            return set != null && set.name == "SHGT_ArmamentCatalog";
        }

        private static bool IsAcceptable(StandardLoadout preset)
        {
            if (preset == null || preset.loadout == null) return false;
            if (UnarmedPresetNames.Any(n => Has(preset.Name, n)) || HasMega(preset)) return false;
            return preset.loadout.mounts.Any(m => m.MountType == MountType.Cargo
                || (m.WeaponMount != null && IsUseful(m.WeaponMount)));
        }

        private static bool HasMega(StandardLoadout preset)
        {
            return AiDeployment.BlockMega.Value && preset.loadout.mounts.Any(m => IsMega(m.WeaponMount));
        }

        internal static bool IsUseful(WeaponMount mount)
        {
            if (mount.Troops || mount.radar) return true;
            WeaponInfo info = mount.info;
            return info != null && (info.jammer || info.troops || info.cargo || AirValue(info) > 0f || SurfaceValue(info) > 0f);
        }

        internal static float AirValue(WeaponInfo info)
        {
            return info.effectiveness.antiAir;
        }

        internal static float SurfaceValue(WeaponInfo info)
        {
            return Mathf.Max(info.effectiveness.antiSurface, info.effectiveness.antiRadar);
        }

        private static StandardLoadout Build(AircraftDefinition definition, WeaponManager weapons, FactionHQ hq, Airbase airbase)
        {
            RoleIdentity role = definition.roleIdentity;
            float airShare = role.antiAir + role.antiSurface > 0f ? role.antiAir / (role.antiAir + role.antiSurface) : 0.5f;
            bool airMission = Random.value < airShare;

            HardpointSet[] sets = weapons.hardpointSets;
            Loadout loadout = new Loadout(Enumerable.Repeat(Loadout.Mount.Empty, sets.Length).ToList());
            for (int i = 0; i < sets.Length; i++)
            {
                if (IsMenuStore(sets[i]) || sets[i].BlockedByOtherHardpoint(loadout)) continue;
                bool blocksEarlier = false;
                for (int j = 0; j < i; j++)
                    blocksEarlier |= loadout.mounts[j].MountType != MountType.Empty && sets[j].precludingHardpointSets.Contains((byte)i);
                if (blocksEarlier) continue;

                WeaponChecker.GetAvailableWeaponsNonAlloc(null, sets[i], airbase, hq, false, Options);
                Options.RemoveAll(m => m.Cargo || m.info == null || m.info.nuclear || (AiDeployment.BlockMega.Value && IsMega(m)));

                // A strike aircraft still keeps some missiles to defend itself.
                bool air = airMission || Random.value < 0.25f;
                WeaponMount pick = Best(air) ?? Best(!air) ?? Fitting();
                if (pick != null) loadout.mounts[i] = new Loadout.Mount(pick);
            }
            return new StandardLoadout
            {
                Name = airMission ? "Equalizer air-to-air" : "Equalizer strike",
                loadout = loadout,
                FuelRatio = definition.aircraftParameters.DefaultFuelLevel
            };
        }

        /// <summary>A random one of the options that come close to the best for the job, or null.</summary>
        private static WeaponMount Best(bool air)
        {
            float Value(WeaponMount m) => air ? AirValue(m.info) : SurfaceValue(m.info);
            float best = Options.Count > 0 ? Options.Max(Value) : 0f;
            if (best <= 0.1f) return null;
            List<WeaponMount> good = Options.Where(m => Value(m) >= best * 0.6f).ToList();
            return good[Random.Range(0, good.Count)];
        }

        /// <summary>Equipment worth having on a pylon that offers no weapon, such as a tail hook or a jammer.</summary>
        private static WeaponMount Fitting()
        {
            List<WeaponMount> useful = Options.Where(m => m.tailHook || m.countermeasure || m.radar || m.info.jammer).ToList();
            return useful.Count > 0 ? useful[Random.Range(0, useful.Count)] : null;
        }
    }
}

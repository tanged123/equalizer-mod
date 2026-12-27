using System;
using System.Collections.Generic;
using System.Linq;

namespace EqualizerMod
{
    /// <summary>How freely the ordinary AI may fly a modded aircraft.</summary>
    public enum AiUse
    {
        Common,
        Rare,
        /// <summary>Never launched by an ordinary faction. Players and ace mods are not affected.</summary>
        AceOnly
    }

    /// <summary>
    /// The jobs an aircraft can stand in for. A modded aircraft only ever takes the place of a
    /// stocked aircraft that shares a job with it, so a mission keeps its own balance between
    /// fighters, helicopters, bombers and so on.
    /// </summary>
    [Flags]
    public enum AiJob
    {
        None = 0,
        Prop = 1,
        Light = 2,
        Fighter = 4,
        Attack = 8,
        Bomber = 16,
        AttackHelo = 32,
        UtilityHelo = 64,
        Transport = 128,
        Support = 256,
        Drone = 512,
        /// <summary>Built to find submarines. Vanilla has no such job, so these also have another one, whose place they take.</summary>
        SubmarineHunter = 1024
    }

    /// <summary>
    /// Which aircraft the AI may fly and how one is chosen. Free of Unity types on purpose, so
    /// the choice can be run and checked outside the game.
    /// </summary>
    public static class AiMix
    {
        private static readonly Dictionary<string, AiJob> VanillaJobs = new Dictionary<string, AiJob>(StringComparer.OrdinalIgnoreCase)
        {
            ["COIN"] = AiJob.Prop,
            ["trainer"] = AiJob.Light,
            ["VTOLTrainer1"] = AiJob.Light,
            ["Fighter1"] = AiJob.Fighter,
            ["SmallFighter1"] = AiJob.Fighter,
            ["Multirole1"] = AiJob.Fighter,
            ["CAS1"] = AiJob.Attack,
            ["Darkreach"] = AiJob.Bomber,
            ["FastBomber1"] = AiJob.Bomber,
            ["AttackHelo1"] = AiJob.AttackHelo,
            ["UtilityHelo1"] = AiJob.UtilityHelo,
            ["QuadVTOL1"] = AiJob.Transport,
            ["CargoJet1"] = AiJob.Transport,
            ["EW1"] = AiJob.Support,
            ["UCAV1"] = AiJob.Drone
        };

        private struct Entry
        {
            public AiUse Use;
            public AiJob Jobs;
        }

        private static readonly Dictionary<string, Entry> Known = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Variants their own mods keep hidden. They are not meant to be flown,
        /// so Equalizer gives them no stock and no settings, and the AI never launches them.
        /// </summary>
        public static readonly HashSet<string> HiddenVariants = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "JP_FS20_A", "JP_FS20_AHS", "JP_FS20_CHS", "JP_FQ20_A", "JP_FS20_T", "JP_FS20_NA", "JP_FS20_EX",
            "JP_KR67_NGAD", "JP_KRB67_B", "JP_KR67_U", "JP_KR67_Z", "JP_KR67_EKT",
            "JP_C75V", "JP_C75S", "JP_KC75T"
        };

        private static readonly string[] SuperFighters =
        {
            "ASFX_ShindenII", "CFA44_Nosferatu", "X02S_StrikeWyvern", "XFA27_Scarface", "XFA33B_Fenrir",
            "ADF01_FALKEN", "ADFX02_Morgan", "ADA01B_Adler", "ADF11F_Raven"
        };

        private static readonly string[] SuperBombers = { "baanish_praetor" };

        static AiMix()
        {
            // Superplanes, flying lasers and joke content: left to aces and players.
            Add(AiUse.AceOnly, AiJob.Fighter, SuperFighters);
            Add(AiUse.AceOnly, AiJob.Fighter, "ADF11F_WeaponUAV", "UFO");
            // Not made for an AI launched from a hangar: the Vandal's own AI only flies it when a C-75 drops it, and
            // the Submarine Pack's boats, which count as aircraft, get their AI crews from that mod.
            Add(AiUse.AceOnly, AiJob.None, "qs46", "LVT_Leviathan", "LVT_Borei", "LVT_Ohio", "LVT_Columbia", "LVT_Belgorod");
            // The Ka-50 has flight physics of its own and no autopilot, so only a player can fly it.
            Add(AiUse.AceOnly, AiJob.None, "ka50_blackshark");
            // Neither can the AI handle Project Wingman's Mk.1, a superplane that hovers and drives while its skids are out.
            Add(AiUse.AceOnly, AiJob.None, "PWMK1");
            Add(AiUse.AceOnly, AiJob.Bomber, SuperBombers);
            Add(AiUse.AceOnly, AiJob.Support, "YAL1");
            Add(AiUse.AceOnly, AiJob.Transport, "C31F_Transport");

            Add(AiUse.Common, AiJob.Prop | AiJob.Light, "Aryx_PropAttacker1");
            Add(AiUse.Common, AiJob.Light | AiJob.Fighter, "Aryx_LightFighter1", "JF17_Thunder", "MiG21K", "F4E_Phantom");
            Add(AiUse.Common, AiJob.Light | AiJob.Attack, "SuperBuccaneerS1A_Local");
            Add(AiUse.Common, AiJob.Fighter, "Aryx_F16M_KingViper", "1509_palafighter1", "PALA_KR44_Revenant",
                "F15EX_MTD", "F15C_Eagle", "F16XL", "MiG31B", "RafaleM_AC8", "Su33_FlankerD", "Su57_Felon",
                "JP_FS20_CTOL", "JP_KR67_B", "mig29_Fulcrum", "mig29smt_Fulcrum", "Su35S");
            Add(AiUse.Common, AiJob.Fighter | AiJob.Attack, "JP_KRB67_A", "Su34_Fullback");
            Add(AiUse.Common, AiJob.Attack, "A10E_Thunderbolt", "Su25_Frogfoot");
            Add(AiUse.Common, AiJob.AttackHelo, "Aryx_LightHelicopter1", "OH58D_Kiowa", "AH31_Kukri", "BlueThunder");
            Add(AiUse.Common, AiJob.AttackHelo | AiJob.UtilityHelo, "SAH24_WildVepr", "AH16N_LittleOwl");
            Add(AiUse.Common, AiJob.Bomber, "P5_Mako");
            Add(AiUse.Common, AiJob.Light | AiJob.Drone, "P_MiniDrone1", "ms17poacher");

            Add(AiUse.Rare, AiJob.Fighter, "Aryx_F22E_StrikeRaptor", "Aryx_Interceptor1", "NukeOps_Huntsmen", "P_Trisurface1", "Eroge_J36_Yulong",
                "F35A_Vector2080", "J20_NativeMinimum",
                "JP_KR67_X2");
            Add(AiUse.Rare, AiJob.Fighter | AiJob.Attack, "JP_FS20_E");
            Add(AiUse.Rare, AiJob.Attack, "JP_AC75");
            Add(AiUse.Rare, AiJob.Attack | AiJob.Bomber, "A55BEvictor_Local");
            Add(AiUse.Rare, AiJob.Bomber, "baanish_centurion", "B1B_Lancer", "PB22Trident", "jp_bg280_bomber", "B52J");
            Add(AiUse.Rare, AiJob.Transport, "Aryx_CargoPlane1", "JP_KC75", "jp_superheavy_ground_test", "HeavyLiftTandem1");
            Add(AiUse.Rare, AiJob.Support, "E9_Blackout", "P220Primrose", "EA36_AC8", "JP_EF20_G");
            Add(AiUse.Rare, AiJob.Support | AiJob.SubmarineHunter, "UT_Skua");
            Add(AiUse.Rare, AiJob.UtilityHelo | AiJob.SubmarineHunter, "UT_Angler");
            Add(AiUse.Rare, AiJob.Light | AiJob.Drone, "kestrel");
        }

        private static void Add(AiUse use, AiJob jobs, params string[] keys)
        {
            foreach (string key in keys) Known[key] = new Entry { Use = use, Jobs = jobs };
        }

        /// <summary>
        /// A superplane that an AI pilot can fly from a hangar. Ordinary AI never gets one; a mod whose commanders
        /// have to earn them, by research for example, can ask here which ones there are.
        /// </summary>
        public static bool IsSuperplane(string key)
        {
            return key != null
                && (SuperFighters.Contains(key, StringComparer.OrdinalIgnoreCase)
                    || SuperBombers.Contains(key, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>Raise by one with every entry added to <see cref="ChangedDefaults"/>.</summary>
        public const int DefaultsVersion = 1;

        /// <summary>
        /// Defaults that have changed, by the version that changed them. A settings file keeps the
        /// old value otherwise, because BepInEx saves defaults like any other value.
        /// </summary>
        private static readonly (int Version, string Key, AiUse Old)[] ChangedDefaults =
        {
            (1, "PB22Trident", AiUse.Common)
        };

        /// <summary>Whether a saved value is only the old default, in a file last updated at the given version.</summary>
        public static bool IsOutdatedDefault(string key, AiUse saved, int fileVersion)
        {
            return ChangedDefaults.Any(c => c.Version > fileVersion && c.Old == saved
                && string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The use suggested for an aircraft; one this mod has never heard of is judged by its price.</summary>
        public static AiUse DefaultUse(string key, float value)
        {
            if (Known.TryGetValue(key, out Entry entry)) return entry.Use;
            if (value >= 400f) return AiUse.AceOnly;
            return value >= 150f ? AiUse.Rare : AiUse.Common;
        }

        public static AiJob JobsOf(string key, bool helicopter, float antiAir, float antiSurface, float value)
        {
            if (VanillaJobs.TryGetValue(key, out AiJob job)) return job;
            if (Known.TryGetValue(key, out Entry entry)) return entry.Jobs;
            if (helicopter) return AiJob.AttackHelo;
            if (antiAir >= 0.7f) return AiJob.Fighter;
            if (antiSurface >= 0.5f) return value >= 100f ? AiJob.Bomber : AiJob.Attack;
            return AiJob.None;
        }

        /// <summary>
        /// Highest rank a modded stand-in may have. It rises through the mission, so the strong ones
        /// arrive later. A stand-in may always match the rank of the aircraft it replaces.
        /// </summary>
        public static int RankLimit(int slotRank, float missionMinutes, int startRank, float minutesPerRank)
        {
            if (minutesPerRank <= 0f) return int.MaxValue;
            return Math.Max(slotRank, startRank + (int)(Math.Max(0f, missionMinutes) / minutesPerRank));
        }

        /// <summary>
        /// Chance that a stocked aircraft is swapped for a modded one. With few modded
        /// alternatives the chance drops, so a single one does not crowd out the original.
        /// </summary>
        public static float SwapChance(float moddedShare, int alternatives)
        {
            if (alternatives <= 0) return 0f;
            return Math.Min(moddedShare, alternatives / (alternatives + 1f));
        }

        /// <summary>
        /// Weight of one candidate: less for each already flying or just launched, and less for a
        /// Rare one. Once a Rare squadron has started, its other aircraft follow like Common ones.
        /// </summary>
        public static float Weight(AiUse use, float rareWeight, int alreadyFlying, bool launchedRecently, bool squadronForming)
        {
            if (use == AiUse.AceOnly) return 0f;
            if (use == AiUse.Rare && squadronForming) return rareWeight > 0f ? 1f : 0f;
            float weight = use == AiUse.Rare ? rareWeight : 1f;
            weight /= 1f + 2f * alreadyFlying;
            return launchedRecently ? weight * 0.25f : weight;
        }

        /// <summary>Most Rare aircraft a faction may have in the air: a share of its limit, but always room for one squadron.</summary>
        public static int RareLimit(float aircraftLimit, float maxShare, int squadron)
        {
            return Math.Max(squadron, (int)(aircraftLimit * maxShare));
        }

        /// <summary>Index drawn in proportion to the weights, or -1 when none is above zero. roll is 0..1.</summary>
        public static int Draw(IList<float> weights, float roll)
        {
            float total = weights.Where(w => w > 0f).Sum();
            if (total <= 0f) return -1;
            float target = roll * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                last = i;
                target -= weights[i];
                if (target < 0f) return i;
            }
            return last;
        }
    }
}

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
    /// Which aircraft the AI may fly and how one is chosen. What it knows about single aircraft is in
    /// <see cref="UnitTables"/>. Free of Unity types on purpose, so the choice can be run and checked outside the game.
    /// </summary>
    public static class AiMix
    {
        /// <summary>
        /// Variants that the pack hides. They are not meant to be flown,
        /// so Equalizer gives them no stock and no settings, and the AI never launches them.
        /// </summary>
        public static readonly HashSet<string> HiddenVariants = UnitTables.HiddenAircraft;

        /// <summary>
        /// A superplane that an AI pilot can fly from a hangar. Ordinary AI never gets one; a mod whose commanders
        /// have to earn them, by research for example, can ask here which ones there are.
        /// </summary>
        public static bool IsSuperplane(string key)
        {
            return key != null && UnitTables.EarnedAircraft.Contains(key);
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
            if (UnitTables.Aircraft.TryGetValue(key, out var known)) return known.Use;
            if (value >= 400f) return AiUse.AceOnly;
            return value >= 150f ? AiUse.Rare : AiUse.Common;
        }

        public static AiJob JobsOf(string key, bool helicopter, float antiAir, float antiSurface, float value)
        {
            if (UnitTables.Aircraft.TryGetValue(key, out var known)) return known.Jobs;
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

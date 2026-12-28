using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>One mob type and how many of it a wave contains.</summary>
    [Serializable]
    public struct WaveEntry
    {
        public MobData mob;
        [Min(1)] public int count;
    }

    /// <summary>Content of one wave.</summary>
    [Serializable]
    public class WaveDefinition
    {
        public List<WaveEntry> mobs = new List<WaveEntry>();

        [Tooltip("Mob color for this wave, so old and new waves look different")]
        public Color tint = Color.white;
    }

    /// <summary>
    /// The list of waves of one floor. Referenced from FloorData.
    /// Created in the editor: Create → RunicRealm → Wave Config.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveConfig", menuName = "RunicRealm/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        [Tooltip("Waves in order; element 0 = wave 1. The boss comes after the last one")]
        public WaveDefinition[] waves = Array.Empty<WaveDefinition>();

        [Tooltip("The first mobs of every wave are always the basic type: the first one in the wave's list")]
        [Min(0)] public int firstBasicMobs = 4;

        [Header("Boss (after the last wave)")]
        [Tooltip("The floor's boss. Empty = the floor has no boss")]
        public MobData boss;

        [Tooltip("Mobs that come with the boss (\"boss with a crowd\")")]
        public List<WaveEntry> bossEscort = new List<WaveEntry>();

        [Header("Spawn groups (several mobs at once, each in its own place)")]
        [Tooltip("The first waves of the floor use the small 'early' groups below")]
        [Min(0)] public int earlyWaves = 3;
        [Min(1)] public int earlyGroupSizeMin = 1;
        [Min(1)] public int earlyGroupSizeMax = 3;

        [Tooltip("In every early wave this many first groups are always a single mob")]
        [Min(0)] public int earlySingleGroups = 3;

        [Tooltip("Seconds between groups in the early waves")]
        [Min(0.05f)] public float earlyGroupInterval = 1.5f;

        [Tooltip("Group size after the early waves: random between min and max")]
        [Min(1)] public int groupSizeMin = 3;
        [Min(1)] public int groupSizeMax = 4;

        [Tooltip("After the early waves groups get one mob bigger every N waves (0 = never)")]
        [Min(0)] public int wavesPerExtraGroupMob = 3;

        [Tooltip("Seconds between groups after the early waves (before the per-wave reduction)")]
        [Min(0.05f)] public float groupInterval = 3f;

        [Tooltip("How much shorter the pause between groups gets with every wave, seconds")]
        [Min(0f)] public float groupIntervalPerWave = 0.15f;

        [Tooltip("The pause between groups never gets shorter than this, seconds")]
        [Min(0.05f)] public float groupIntervalMin = 1.5f;

        [Tooltip("Mobs of one group appear about this many degrees apart around the player, if there is room")]
        [Range(0f, 120f)] public float groupSpacingDegrees = 50f;

        [Header("Spawn placement")]
        [Tooltip("Mobs appear just outside the visible screen. Extra distance beyond the screen edge:")]
        [Min(0f)] public float offscreenMargin = 2f;
        [Min(0f)] public float offscreenDepth = 3f;

        [Tooltip("Fallback ring around the player (only used if there is no orthographic Main Camera)")]
        [Min(0f)] public float minSpawnDistance = 12f;
        [Min(0f)] public float maxSpawnDistance = 18f;

        [Tooltip("The area around the player is split into this many sectors; mobs spawn in the emptiest one")]
        [Min(3)] public int sectorCount = 12;

        [Tooltip("If the floor has this many mobs or fewer, spawn in the direction the player is moving")]
        [Min(0)] public int fewMobsThreshold = 2;

        [Tooltip("Random deviation (± degrees) from the player's movement direction")]
        [Range(0f, 90f)] public float headingSpreadDegrees = 25f;

        [Tooltip("Keep spawn points this far away from the barriers")]
        [Min(0f)] public float edgeMargin = 2f;

        [Header("Mobs left behind")]
        [Tooltip("Seconds between checks for mobs that fell behind off screen; they come back from the emptiest side (0 = never)")]
        [Min(0f)] public float regroupInterval = 0.5f;

        [Tooltip("At most this many mobs come back per check")]
        [Min(1)] public int regroupPerCheck = 2;

        [Tooltip("Only when more than this share of the mobs is on the same side of the player")]
        [Range(0f, 1f)] public float regroupSideShare = 0.5f;

        /// <summary>Random group size. Waves count from 1 (the boss escort = last wave + 1), groups of a wave from 0.</summary>
        public int RollGroupSize(int waveNumber, int groupIndex)
        {
            if (waveNumber <= earlyWaves)
                return groupIndex < earlySingleGroups ? 1 : Roll(earlyGroupSizeMin, earlyGroupSizeMax);

            int extra = wavesPerExtraGroupMob > 0 ? (waveNumber - earlyWaves - 1) / wavesPerExtraGroupMob : 0;
            return Roll(groupSizeMin, groupSizeMax) + extra;
        }

        /// <summary>Seconds between groups in the wave (1 = first).</summary>
        public float GroupInterval(int waveNumber)
            => waveNumber <= earlyWaves
                ? earlyGroupInterval
                : Mathf.Max(groupIntervalMin, groupInterval - groupIntervalPerWave * (waveNumber - earlyWaves - 1));

        private static int Roll(int min, int max) => UnityEngine.Random.Range(min, Mathf.Max(min, max) + 1);
    }
}

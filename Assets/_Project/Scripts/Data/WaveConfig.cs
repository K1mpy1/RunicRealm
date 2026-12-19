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

        [Tooltip("Seconds between spawns inside this wave (waves spawn gradually)")]
        [Min(0.05f)] public float spawnInterval = 0.35f;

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

        [Header("Boss (after the last wave)")]
        [Tooltip("The floor's boss. Empty = the floor has no boss")]
        public MobData boss;

        [Tooltip("Mobs that come with the boss (\"boss with a crowd\")")]
        public List<WaveEntry> bossEscort = new List<WaveEntry>();

        [Tooltip("Seconds between escort spawns")]
        [Min(0.05f)] public float bossEscortInterval = 0.4f;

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
    }
}

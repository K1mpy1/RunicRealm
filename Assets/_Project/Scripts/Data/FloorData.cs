using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Floor data: which floor it is (tier), arena size, waves and the artifact type it drops more often.
    /// Created in the editor: Create → RunicRealm → Floor Data.
    /// </summary>
    [CreateAssetMenu(fileName = "FloorData", menuName = "RunicRealm/Floor Data")]
    public class FloorData : ScriptableObject
    {
        [Tooltip("Floor name shown in the UI")]
        public string displayName = "New Floor";

        [Tooltip("Low / Middle / High: decides which classes get their buff here")]
        public FloorTier tier = FloorTier.Middle;

        [Tooltip("Short description of the floor for the preparation screen")]
        [TextArea] public string description;

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Floor", this, displayName);
        public string Summary => Loc.Summary("Floor", this, description);

        [Header("Arena")]
        [Tooltip("Size of the playable area inside the barriers, in units")]
        public Vector2 arenaSize = new Vector2(100f, 100f);

        [Tooltip("Thickness of the barriers along the edges")]
        [Min(0.1f)]
        public float wallThickness = 2f;

        [Header("Waves")]
        [Tooltip("Waves of this floor for a level that has no own waves for it (LevelData). Levels of the campaign have their own")]
        public WaveConfig waveConfig;

        [Tooltip("The first this many waves of this floor get the HP multiplier below (an easier start; 0 = off)")]
        [Min(0)] public int easyWaveCount;

        [Tooltip("HP multiplier of the mobs of those first waves (0.5 = half the HP)")]
        [Range(0.05f, 1f)] public float easyWaveHealthMultiplier = 0.5f;

        /// <summary>Extra HP multiplier of a wave mob by the wave's number on this floor (1-based).</summary>
        public float WaveHealthFactor(int floorWave) => floorWave <= easyWaveCount ? easyWaveHealthMultiplier : 1f;

        [Header("Artifacts")]
        [Tooltip("Artifact type that drops more often on this floor (None = neutral floor)")]
        public ArtifactType bonusArtifactType = ArtifactType.None;
    }
}

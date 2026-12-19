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

        [Header("Arena")]
        [Tooltip("Size of the playable area inside the barriers, in units")]
        public Vector2 arenaSize = new Vector2(100f, 100f);

        [Tooltip("Thickness of the barriers along the edges")]
        [Min(0.1f)]
        public float wallThickness = 2f;

        [Header("Waves")]
        [Tooltip("Waves of this floor")]
        public WaveConfig waveConfig;

        [Header("Artifacts")]
        [Tooltip("Artifact type that drops more often on this floor (None = neutral floor)")]
        public ArtifactType bonusArtifactType = ArtifactType.None;
    }
}

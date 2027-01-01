using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One level of the campaign: the waves and the boss of each of its three floors and how strong its mobs are.
    /// The order of the levels is in CampaignData. Created in the editor: Create → RunicRealm → Level Data.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData", menuName = "RunicRealm/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Tooltip("Permanent id of this level in the save. Must be different on every level; do not change it later")]
        public string id = "level_1";

        [Tooltip("Name shown in the UI")]
        public string displayName = "New Level";

        [Tooltip("What is special about this level, for the level list")]
        [TextArea] public string description;

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Level", this, displayName);
        public string Summary => Loc.Summary("Level", this, description);

        [Header("Waves and boss of each floor (empty = the floor's own waves from FloorData)")]
        public WaveConfig lowWaves;
        public WaveConfig middleWaves;
        public WaveConfig highWaves;

        [Header("Difficulty")]
        [Tooltip("Strength of all mobs and bosses of the level is multiplied by this. HP and damage follow the strength as " +
                 "set in BalanceConfig. Check the number with the menu RunicRealm → Check Two-Floor Rule")]
        [Min(0.1f)] public float mobStrength = 1f;

        [Header("Rewards")]
        [Tooltip("All shards earned on this level are multiplied by this (base amounts are in BalanceConfig)")]
        [Min(0f)] public float shardMultiplier = 1f;

        /// <summary>A base amount of shards from BalanceConfig as it is paid on this level.</summary>
        public int Shards(int baseAmount) => Mathf.RoundToInt(baseAmount * shardMultiplier);

        public WaveConfig WavesOf(FloorTier tier) =>
            tier == FloorTier.High ? highWaves : tier == FloorTier.Low ? lowWaves : middleWaves;
    }
}

using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Global balance numbers (thresholds, growth rates). One asset for the whole game.
    /// Created in the editor: Create → RunicRealm → Balance Config.
    /// </summary>
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "RunicRealm/Balance Config")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Waves")]
        [Tooltip("Fraction of the current wave that must be killed before the next wave starts spawning")]
        [Range(0f, 1f)] public float nextWaveStartThreshold = 0.7f;

        [Tooltip("Fraction of a wave that must be killed for its rune reward to drop")]
        [Range(0f, 1f)] public float rewardThreshold = 0.7f;

        [Tooltip("Fraction of a wave that must be killed for it to count as completed (wave counter, transitions, boss)")]
        [Range(0f, 1f)] public float waveCompleteThreshold = 0.95f;

        [Tooltip("Max fraction of one wave's mobs that may be alive at the same time (the rest spawn as others die)")]
        [Range(0.05f, 1f)] public float maxAliveWaveFraction = 0.5f;

        [Header("Mirror (item that unlocks floor transitions)")]
        [Tooltip("The mirror item appears as soon as this wave starts on the starting floor")]
        [Min(1)] public int mirrorAppearsAtWave = 3;

        [Tooltip("The mirror item appears this far from the character (min..max, units)")]
        [Min(1f)] public float mirrorMinDistance = 20f;
        [Min(1f)] public float mirrorMaxDistance = 25f;

        [Tooltip("The mirror item keeps this distance from the arena barriers")]
        [Min(0f)] public float mirrorEdgeMargin = 3f;

        [Tooltip("Seconds without a key press before the transition happens (2–3)")]
        [Min(0.5f)] public float transitionTimer = 2.5f;

        [Tooltip("How long the swipe from one floor to another takes, seconds (0 = no animation)")]
        [Range(0f, 1.5f)] public float floorSwipeSeconds = 0.45f;

        [Tooltip("Max floor transitions in a row until at least one wave is completed")]
        [Min(0)] public int maxTransitionsWithoutWave = 2;

        [Tooltip("Seconds after arriving on another floor when the character takes no damage and walks through mobs. Only the first transition after a completed wave gives it (0 = off)")]
        [Min(0f)] public float arrivalProtectionSeconds = 1f;

        [Header("Rune drawing (choice of a rune on the stone)")]
        [Tooltip("Largest difference between the drawing and the rune's symbol that still counts (0 = exact, ~0.07 = usual, 0.2+ = another sign). " +
                 "Lower = stricter. The difference of every attempt is written to the Console.")]
        [Range(0.02f, 0.5f)] public float runeDrawMaxDistance = 0.125f;

        [Tooltip("The closest rune must be at least this much closer than the next offered one, otherwise the drawing is unclear and fails")]
        [Range(0f, 0.2f)] public float runeDrawMinMargin = 0.02f;

        [Tooltip("A drawing shorter than this (pixels of the 1920×1080 screen, all lines together) is not checked: it is a click, not a rune")]
        [Min(0f)] public float runeDrawMinLength = 120f;

        [Tooltip("Failed rune: extra charm XP, 0.5 = +50%")]
        [Min(0f)] public float failedDrawXpBonus = 0.5f;

        [Tooltip("Failed rune: how long the extra charm XP lasts, seconds of play")]
        [Min(0f)] public float failedDrawXpSeconds = 15f;

        [Header("Ultra runes (created on the altar)")]
        [Tooltip("A slot for an ultra rune opens after this many waves completed on the whole level (all floors together). The number of lines = the most ultra runes per level")]
        public int[] ultraWaveThresholds = { 10, 20, 25 };

        [Tooltip("The altar appears this far from the character (min..max, units)")]
        [Min(1f)] public float ultraAltarMinDistance = 9f;
        [Min(1f)] public float ultraAltarMaxDistance = 15f;

        [Tooltip("The altar keeps this distance from the arena barriers and obstacles")]
        [Min(0f)] public float ultraAltarClearance = 2f;

        [Tooltip("Seconds until a new altar appears after the drawing failed or an ultra rune was created")]
        [Min(0f)] public float ultraAltarRespawnSeconds = 10f;

        [Header("Mob strength: base × (1 + a)^floorWave × (1 + b)^levelWaves")]
        [Tooltip("a — growth per wave on this floor (should be larger than b)")]
        [Min(0f)] public float mobStrengthPerFloorWave = 0.22f;

        [Tooltip("b — growth per wave completed anywhere on the level")]
        [Min(0f)] public float mobStrengthPerLevelWave = 0.06f;

        [Header("How HP and damage follow the strength above")]
        [Tooltip("All mob HP is multiplied by this")]
        [Min(0.1f)] public float mobHealthMultiplier = 1.25f;

        [Tooltip("Mob HP grows as strength ^ (this × MobData.healthGrowth). Weak mobs have a small healthGrowth, so they keep dying in a few hits; elites and bosses a big one")]
        [Min(0.5f)] public float mobHealthStrengthExponent = 1f;

        [Tooltip("Mob damage grows as strength ^ this. Below 1 = late mobs hurt more, but one touch does not kill a healthy character")]
        [Range(0f, 1.5f)] public float mobDamageStrengthExponent = 0.4f;

        [Header("Crowd teamwork (how well mobs surround the player and cut them off)")]
        [Tooltip("Share of MobData.crowd encircling and lead on the first wave of a floor. 1 = mobs work together at full strength from the start")]
        [Range(0f, 1f)] public float crowdTeamworkAtStart = 0.3f;

        [Tooltip("Floor wave from which the teamwork is full")]
        [Min(1)] public int crowdTeamworkFullAtWave = 6;

        [Header("Bosses")]
        [Tooltip("Seconds after the last wave of a floor is completed before its boss appears")]
        [Min(0f)] public float bossStageDelay = 3f;

        [Tooltip("Bosses that must be killed (on different floors) to win the level")]
        [Min(1)] public int bossesToWin = 2;

        [Header("Melting artifacts into permanent stats after a victory")]
        [Tooltip("Part of the artifact bonuses a character keeps forever when they complete the level for the first time")]
        [Range(0f, 1f)] public float meltFractionFirstClear = 0.2f;

        [Tooltip("The same, if this character has already completed this level")]
        [Range(0f, 1f)] public float meltFractionRepeat = 0.05f;

        [Header("Shards (currency of the shop; each level multiplies them, LevelData.shardMultiplier)")]
        [Tooltip("For every completed wave. Kept after a defeat too")]
        [Min(0)] public int shardsPerWave = 5;

        [Tooltip("For every killed boss. Kept after a defeat too")]
        [Min(0)] public int shardsPerBoss = 30;

        [Tooltip("Once per level, for the first victory on it")]
        [Min(0)] public int shardsFirstWin = 160;

        [Header("Artifact type odds: chance = weight / sum of weights")]
        [Tooltip("Weight every artifact type has")]
        [Min(0f)] public float artifactBaseWeight = 1f;

        [Tooltip("Added to the weight of the floor's bonus artifact type")]
        [Min(0f)] public float artifactFloorBonusWeight = 1f;

        [Tooltip("Added to the weight of the type the player chose as the character's priority")]
        [Min(0f)] public float artifactPriorityWeight = 1.5f;

        /// <summary>
        /// Chance of every artifact type (indexed by (int)ArtifactType) on a floor with the given bonus type
        /// for a character with the given priority.
        /// </summary>
        public float[] ArtifactChances(ArtifactType floorBonus, ArtifactType priority)
        {
            var chances = new float[4];
            float total = 0f;
            for (int i = 0; i < chances.Length; i++)
            {
                float weight = artifactBaseWeight;
                if ((int)floorBonus == i) weight += artifactFloorBonusWeight;
                if ((int)priority == i) weight += artifactPriorityWeight;
                chances[i] = weight;
                total += weight;
            }
            for (int i = 0; i < chances.Length; i++) chances[i] = total > 0f ? chances[i] / total : 0.25f;
            return chances;
        }

        [Header("Player power model (ONLY for the debug overlay and the balance check; the game does not read it)")]
        [Tooltip("g — how much stronger the player gets per wave completed on any floor (runes, charms, artifacts in general)")]
        [Min(0f)] public float playerPowerPerWave = 0.05f;

        [Tooltip("e — extra power from things that only exist on their own floor (unique runes, the character's own runes, artifacts), " +
                 "gained in full after 'floorExclusiveFullAtWave' waves on that floor")]
        [Min(0f)] public float floorExclusiveBonus = 0.6f;

        [Min(1)] public int floorExclusiveFullAtWave = 4;

        [Tooltip("How much stronger the heroes come to the next level of the campaign after a victory (melted artifacts). " +
                 "An estimate: about 15 artifacts per hero and level, 20% of them stays")]
        [Min(0f)] public float permanentPowerPerLevel = 0.06f;

        [Tooltip("Talents (the skill on Space) make the heroes this many times stronger. An estimate: a talent mostly saves HP, a few seconds out of its cooldown")]
        [Min(1f)] public float talentPower = 1.05f;

        [Tooltip("Player power / mob strength needed to clear a wave (0.85 = the player may be up to ~18% weaker than the mobs and still manage)")]
        [Min(0.1f)] public float comfortRatio = 0.85f;

        [Tooltip("The boss fight (after the last wave) counts as this many times stronger than one more normal wave")]
        [Min(1f)] public float bossStrengthMultiplier = 1.3f;

        [Tooltip("Normal waves per floor in the model (the boss comes after them)")]
        [Min(1)] public int modelWavesPerFloor = 10;

        [Tooltip("Index of the starting floor in the cycle Low, Middle, High")]
        [Range(0, 2)] public int modelStartFloorIndex = 1;

        /// <summary>
        /// Mob strength multiplier: (1 + a)^(floorWave - 1) × (1 + b)^levelWaves.
        /// Floor wave 1 is the base strength; levelWaves = waves completed on all floors together.
        /// HP and damage follow it with their own exponents (MobHealthFactor, MobDamageFactor).
        /// </summary>
        public float MobStrength(int floorWave, int levelWaves)
        {
            return BalanceModel.MobStrength(mobStrengthPerFloorWave, mobStrengthPerLevelWave, floorWave, levelWaves);
        }

        /// <summary>HP multiplier of a mob with this strength; growth = MobData.healthGrowth.</summary>
        public float MobHealthFactor(float strength, float growth = 1f) =>
            mobHealthMultiplier * Mathf.Pow(Mathf.Max(0.01f, strength), mobHealthStrengthExponent * growth);

        /// <summary>Damage multiplier of a mob with this strength.</summary>
        public float MobDamageFactor(float strength) => Mathf.Pow(Mathf.Max(0.01f, strength), mobDamageStrengthExponent);

        /// <summary>How well mobs of this floor wave work together, 0..1: grows evenly up to crowdTeamworkFullAtWave.</summary>
        public float CrowdTeamwork(int floorWave) =>
            crowdTeamworkFullAtWave <= 1 ? 1f
                : Mathf.Lerp(crowdTeamworkAtStart, 1f, (floorWave - 1f) / (crowdTeamworkFullAtWave - 1f));

        /// <summary>Copy of the model numbers for BalanceModel / TwoFloorRuleChecker.</summary>
        /// <param name="levelMobStrength">LevelData.mobStrength of the level.</param>
        /// <param name="levelsWon">How many levels of the campaign the heroes have already won.</param>
        public BalanceParams ToParams(float levelMobStrength = 1f, int levelsWon = 0) => new BalanceParams
        {
            levelMobStrength = levelMobStrength,
            permanentPower = talentPower * Mathf.Pow(1f + permanentPowerPerLevel, levelsWon),
            mobGrowthPerFloorWave = mobStrengthPerFloorWave,
            mobGrowthPerLevelWave = mobStrengthPerLevelWave,
            playerGrowthPerWave = playerPowerPerWave,
            floorExclusiveBonus = floorExclusiveBonus,
            floorExclusiveFullAtWave = floorExclusiveFullAtWave,
            comfortRatio = comfortRatio,
            bossStrengthMultiplier = bossStrengthMultiplier,
            wavesPerFloor = modelWavesPerFloor,
            mirrorOpensAfterWaves = mirrorAppearsAtWave - 1,
            startFloorIndex = modelStartFloorIndex,
            // How hard a wave is ≈ HP × damage: the geometric mean of their growth. The full HP exponent (elites) also
            // stands in for the growing number of mobs, which the model does not count
            difficultyExponent = (mobDamageStrengthExponent + mobHealthStrengthExponent) / 2f,
        };
    }
}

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

        [Tooltip("Fraction of a wave that must be killed for it to count as completed (reward drops)")]
        [Range(0f, 1f)] public float waveCompleteThreshold = 0.95f;

        [Tooltip("Max fraction of one wave's mobs that may be alive at the same time (the rest spawn as others die)")]
        [Range(0.05f, 1f)] public float maxAliveWaveFraction = 0.5f;

        [Header("Mirror (item that unlocks floor transitions)")]
        [Tooltip("The mirror item drops after this many completed waves on the starting floor")]
        [Min(1)] public int mirrorOpensAfterWaves = 2;

        [Tooltip("The mirror item appears this far from the character (min..max, units)")]
        [Min(1f)] public float mirrorMinDistance = 20f;
        [Min(1f)] public float mirrorMaxDistance = 25f;

        [Tooltip("The mirror item keeps this distance from the arena barriers")]
        [Min(0f)] public float mirrorEdgeMargin = 3f;

        [Tooltip("Seconds without a key press before the transition happens (2–3)")]
        [Min(0.5f)] public float transitionTimer = 2.5f;

        [Tooltip("Max floor transitions in a row until at least one wave is completed")]
        [Min(0)] public int maxTransitionsWithoutWave = 2;

        [Header("Mob strength: base × (1 + a)^floorWave × (1 + b)^levelWaves")]
        [Tooltip("a — growth per wave on this floor (should be larger than b)")]
        [Min(0f)] public float mobStrengthPerFloorWave = 0.15f;

        [Tooltip("b — growth per wave completed anywhere on the level")]
        [Min(0f)] public float mobStrengthPerLevelWave = 0.05f;
    }
}

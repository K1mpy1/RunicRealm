using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Everything tunable about charms: the XP bar growth, the options chances and the charm list.
    /// Created in the editor: Create → RunicRealm → Charm Config.
    /// </summary>
    [CreateAssetMenu(fileName = "CharmConfig", menuName = "RunicRealm/Charm Config")]
    public class CharmConfig : ScriptableObject
    {
        [Header("XP bar")]
        [Tooltip("Charm XP needed to fill the bar the first time. Target: about half of the XP of wave 1 (a charm every half wave)")]
        [Min(1f)] public float xpForFirstCharm = 7f;

        [Tooltip("Each next fill needs this many times more XP than the previous one (1.18 = +18% per charm). " +
                 "Tuned against XP per wave: mob count and mob strength grow ~1.4× per wave, two charms per wave = 1.18² ≈ 1.4")]
        [Min(1f)] public float xpRequirementGrowth = 1.25f;

        [Header("Choice")]
        [Tooltip("Options shown when the bar is full")]
        [Min(1)] public int choiceCount = 2;

        [Tooltip("Chance that an option is a Rare charm (+1 projectile); checked first, separately for every option")]
        [Range(0f, 1f)] public float rareChance = 0.03f;

        [Tooltip("If not Rare: chance that an option is a Major charm (damage / radius / range); otherwise Minor (cooldown / charm XP / lifesteal)")]
        [Range(0f, 1f)] public float majorChance = 0.7f;

        [Header("Limits")]
        [Tooltip("Cooldowns never drop below this fraction of their base value")]
        [Range(0.05f, 1f)] public float minCooldownMultiplier = 0.3f;

        [Tooltip("Lifesteal charms heal at most this part of max HP per second, all together: 0.04 = 4%. Otherwise late damage makes the character immortal")]
        [Range(0f, 0.5f)] public float lifestealMaxPerSecond = 0.04f;

        [Header("Content")]
        [Tooltip("All charms that can be offered")]
        public List<CharmData> charms = new List<CharmData>();

        /// <summary>
        /// Picks up to choiceCount different charms: each option first rolls Rare (rareChance), then the group
        /// (majorChance), then a random charm of that group. An empty group falls back to the other one, never to Rare.
        /// </summary>
        public List<CharmData> Roll()
        {
            var result = new List<CharmData>();
            for (int i = 0; i < choiceCount; i++)
            {
                CharmGroup group = Random.value < majorChance ? CharmGroup.Major : CharmGroup.Minor;
                CharmData pick = Random.value < rareChance ? PickFromGroup(CharmGroup.Rare, result) : null;
                pick ??= PickFromGroup(group, result) ?? PickFromGroup(Other(group), result);
                if (pick == null) break;
                result.Add(pick);
            }
            return result;
        }

        private CharmData PickFromGroup(CharmGroup group, List<CharmData> exclude)
        {
            var candidates = charms.FindAll(c => c != null && c.group == group && !exclude.Contains(c));
            return candidates.Count == 0 ? null : candidates[Random.Range(0, candidates.Count)];
        }

        private static CharmGroup Other(CharmGroup group) =>
            group == CharmGroup.Major ? CharmGroup.Minor : CharmGroup.Major;
    }
}

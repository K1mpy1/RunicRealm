using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Charms taken so far and their total effect. Every rune asks it to modify its stats
    /// (Apply), so charms affect all runes at once. Charms are shared by the whole level;
    /// for now it sits on the only player and will move to the level object with 3 characters.
    /// </summary>
    public class CharmSystem : MonoBehaviour
    {
        [SerializeField] private CharmConfig config;

        private readonly Dictionary<CharmData, int> counts = new Dictionary<CharmData, int>();

        public CharmConfig Config => config;

        /// <summary>Fired when a charm is taken. Runes refresh their visuals on it.</summary>
        public event Action Changed;

        /// <summary>Charms taken so far with how many times each (for the pause screen).</summary>
        public IEnumerable<KeyValuePair<CharmData, int>> Taken => counts;

        public int GetCount(CharmData charm) => counts.TryGetValue(charm, out int count) ? count : 0;

        public void Add(CharmData charm)
        {
            if (charm == null) return;
            counts[charm] = GetCount(charm) + 1;
            Debug.Log($"[CharmSystem] Took {charm.displayName} (x{counts[charm]})");
            Changed?.Invoke();
        }

        /// <summary>Total bonus of a charm type as a fraction (0.3 = +30%).</summary>
        public float TotalBonus(CharmType type)
        {
            float sum = 0f;
            foreach (KeyValuePair<CharmData, int> entry in counts)
            {
                if (entry.Key.type == type) sum += entry.Key.bonusPerPick * entry.Value;
            }
            return sum;
        }

        /// <summary>Multiplier for charm XP gain.</summary>
        public float XpMultiplier => 1f + TotalBonus(CharmType.CharmXp);

        /// <summary>Multiplier for cooldowns (below 1 = faster), never below the config limit.</summary>
        public float CooldownMultiplier =>
            Mathf.Max(config != null ? config.minCooldownMultiplier : 0.3f, 1f - TotalBonus(CharmType.Cooldown));

        /// <summary>Projectiles added to every rune that has them.</summary>
        public int ExtraProjectiles => Mathf.RoundToInt(TotalBonus(CharmType.Projectiles));

        /// <summary>Lifesteal charms make every hit of every rune heal; a rune with its own lifesteal gets both.</summary>
        public RuneEffects Apply(RuneEffects effects)
        {
            float lifesteal = TotalBonus(CharmType.Lifesteal);
            if (lifesteal <= 0f) return effects;
            effects.lifesteal += lifesteal;
            effects.lifestealMaxPerSecond += config != null ? config.lifestealMaxPerSecond : 0.04f;
            return effects;
        }

        /// <summary>Returns the rune level stats with all charm bonuses applied.</summary>
        public RuneLevelStats Apply(RuneLevelStats stats)
        {
            stats.damage *= 1f + TotalBonus(CharmType.Damage);
            stats.radius *= 1f + TotalBonus(CharmType.Radius);
            stats.blastRadius *= 1f + TotalBonus(CharmType.Radius);
            stats.range *= 1f + TotalBonus(CharmType.Range);
            stats.cooldown = Mathf.Max(0.05f, stats.cooldown * CooldownMultiplier);
            stats.blockCooldown *= CooldownMultiplier;
            // Only for runes that count something: auras have 0 and stay as they are
            if (stats.projectileCount > 0) stats.projectileCount += ExtraProjectiles;
            return stats;
        }
    }
}

using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Base of every rune archetype. RuneSystem spawns the prefab as a child of the ACTIVE character
    /// (runes are shared by all characters, so they move with the active one) and calls Init;
    /// the archetype reads its numbers for the current level from RuneData.
    /// Subclass CooldownRune or AuraRune, not this class directly.
    /// </summary>
    public abstract class RuneBehaviour : MonoBehaviour
    {
        public RuneData Data { get; private set; }
        public int Level { get; private set; }

        /// <summary>The character that currently carries the rune (damage source).</summary>
        protected GameObject Owner { get; private set; }

        private CharmSystem charms;
        private CharacterStats ownerStats;
        private Floor floor;

        /// <summary>Numbers for the current level with all charm bonuses applied. Archetypes read only this.</summary>
        protected RuneLevelStats Stats
        {
            get
            {
                RuneLevelStats stats = Data.GetLevel(Level);
                if (charms != null) stats = charms.Apply(stats);

                if (Owner != null)
                {
                    // The carrier's magic stats (base, class buff, later artifacts) scale every rune
                    if (Owner.TryGetComponent(out CharacterStats character))
                    {
                        stats.damage *= character.Get(StatType.Damage);
                        stats.cooldown = Mathf.Max(0.05f, stats.cooldown * character.Get(StatType.Cooldown));
                        stats.radius *= character.Get(StatType.AreaRadius);
                        stats.range *= character.Get(StatType.Range);
                    }

                    // Debuffs on the carrier (e.g. the Void trail) weaken every rune
                    if (Owner.TryGetComponent(out StatusEffects status)) stats.damage *= status.DamageMultiplier;
                }
                return stats;
            }
        }

        /// <summary>Current numbers with charms applied (for UI).</summary>
        public RuneLevelStats CurrentStats => Stats;

        /// <summary>
        /// Parent for things the rune creates (projectiles, effects): the floor of the carrier,
        /// so they freeze together with that floor. Null if the rune is not on a floor.
        /// </summary>
        protected Transform SpawnRoot
        {
            get
            {
                if (floor == null) floor = GetComponentInParent<Floor>();
                return floor != null ? floor.transform : null;
            }
        }

        public void Init(GameObject owner, RuneData data, int level, CharmSystem charmSystem)
        {
            Data = data;
            Level = level;

            charms = charmSystem;
            if (charms != null) charms.Changed += OnBonusesChanged;
            ChangeOwner(owner);

            OnInit();
        }

        /// <summary>The rune moved to another character.</summary>
        public void SetOwner(GameObject owner)
        {
            ChangeOwner(owner);
            floor = null; // looked up again for the new parent
            OnLevelChanged(); // the new carrier has other stats (e.g. aura radius)
        }

        private void ChangeOwner(GameObject owner)
        {
            if (ownerStats != null) ownerStats.Changed -= OnBonusesChanged;
            Owner = owner;
            ownerStats = owner != null ? owner.GetComponent<CharacterStats>() : null;
            if (ownerStats != null) ownerStats.Changed += OnBonusesChanged;
        }

        private void OnDestroy()
        {
            if (charms != null) charms.Changed -= OnBonusesChanged;
            if (ownerStats != null) ownerStats.Changed -= OnBonusesChanged;
        }

        // Charms and the carrier's stats (artifacts) change the numbers, so archetypes refresh
        // whatever they cache (e.g. the aura circle size)
        private void OnBonusesChanged() => OnLevelChanged();

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.MaxLevel);
            OnLevelChanged();
        }

        /// <summary>What projectileCount counts, for the UI ("снарядов"); null = the archetype does not use it.</summary>
        public virtual string CountLabel => null;

        /// <summary>Text before the cooldown seconds in the UI.</summary>
        public virtual string CooldownLabel => "перезарядка";

        protected virtual void OnInit() { }
        protected virtual void OnLevelChanged() { }
    }
}

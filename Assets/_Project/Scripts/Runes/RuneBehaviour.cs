using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Base of every rune archetype. RuneSystem spawns the prefab as a child of the character
    /// and calls Init; the archetype reads its numbers for the current level from RuneData.
    /// Subclass CooldownRune or AuraRune, not this class directly.
    /// </summary>
    public abstract class RuneBehaviour : MonoBehaviour
    {
        public RuneData Data { get; private set; }
        public int Level { get; private set; }

        /// <summary>The character that owns the rune (damage source).</summary>
        protected GameObject Owner { get; private set; }

        private CharmSystem charms;

        /// <summary>Numbers for the current level with all charm bonuses applied. Archetypes read only this.</summary>
        protected RuneLevelStats Stats
        {
            get
            {
                RuneLevelStats stats = Data.GetLevel(Level);
                return charms != null ? charms.Apply(stats) : stats;
            }
        }

        /// <summary>Current numbers with charms applied (for UI).</summary>
        public RuneLevelStats CurrentStats => Stats;

        public void Init(GameObject owner, RuneData data, int level)
        {
            Owner = owner;
            Data = data;
            Level = level;

            charms = owner.GetComponent<CharmSystem>();
            if (charms != null) charms.Changed += OnCharmsChanged;

            OnInit();
        }

        private void OnDestroy()
        {
            if (charms != null) charms.Changed -= OnCharmsChanged;
        }

        // Charms change the numbers, so archetypes refresh whatever they cache (e.g. the aura circle size)
        private void OnCharmsChanged() => OnLevelChanged();

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.MaxLevel);
            OnLevelChanged();
        }

        protected virtual void OnInit() { }
        protected virtual void OnLevelChanged() { }
    }
}

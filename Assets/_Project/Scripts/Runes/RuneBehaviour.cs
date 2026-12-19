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
        private Floor floor;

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
            Owner = owner;
            Data = data;
            Level = level;

            charms = charmSystem;
            if (charms != null) charms.Changed += OnCharmsChanged;

            OnInit();
        }

        /// <summary>The rune moved to another character.</summary>
        public void SetOwner(GameObject owner)
        {
            Owner = owner;
            floor = null; // looked up again for the new parent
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

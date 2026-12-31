using System.Collections.Generic;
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
                    if (ownerStats != null)
                    {
                        stats.damage *= ownerStats.Get(StatType.Damage);
                        stats.cooldown = Mathf.Max(0.05f, stats.cooldown * ownerStats.Get(StatType.Cooldown));
                        stats.blockCooldown *= ownerStats.Get(StatType.Cooldown);
                        stats.radius *= ownerStats.Get(StatType.AreaRadius);
                        stats.blastRadius *= ownerStats.Get(StatType.AreaRadius);
                        stats.range *= ownerStats.Get(StatType.Range);
                        // Runes of a build also grow from its own stat (HP, speed, resistance)
                        foreach (StatScaling scaling in Data.scaling) stats.damage *= scaling.Factor(ownerStats.Get(scaling.stat));
                    }

                    // Debuffs on the carrier (e.g. the Void trail) weaken every rune
                    if (Owner.TryGetComponent(out StatusEffects status)) stats.damage *= status.DamageMultiplier;
                }
                return stats;
            }
        }

        /// <summary>Current numbers with charms applied (for UI).</summary>
        public RuneLevelStats CurrentStats => Stats;

        /// <summary>One hit with the rune's damage and effects; every archetype hits mobs only with it.</summary>
        protected RuneHit Hit(RuneLevelStats stats) =>
            new RuneHit(stats.damage, charms != null ? charms.Apply(Data.effects) : Data.effects, Owner);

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
            ApplyPassives(); // last: it refreshes the rune, which must be ready by then
        }

        /// <summary>The rune moved to another character.</summary>
        public void SetOwner(GameObject owner)
        {
            ChangeOwner(owner);
            floor = null; // looked up again for the new parent
            OnLevelChanged(); // the new carrier has other stats (e.g. aura radius)
            ApplyPassives();
        }

        /// <summary>Takes the rune away from the character for good, together with its passive bonuses.</summary>
        public void Remove()
        {
            ChangeOwner(null);
            gameObject.SetActive(false); // Destroy itself works at the end of the frame
            Destroy(gameObject);
        }

        private void ChangeOwner(GameObject owner)
        {
            GameObject previous = Owner;
            if (ownerStats != null)
            {
                ownerStats.Changed -= OnBonusesChanged;
                ownerStats.RemoveModifiers(this); // passive bonuses move together with the rune
            }
            Owner = owner;
            ownerStats = owner != null ? owner.GetComponent<CharacterStats>() : null;
            if (ownerStats != null) ownerStats.Changed += OnBonusesChanged;
            OnOwnerChanged(previous, owner);
        }

        /// <summary>Gives the carrier the rune's passive stats: the bonus of one level × the current level.</summary>
        private void ApplyPassives()
        {
            if (ownerStats == null || Data.passivePerLevel.Count == 0) return;
            var bonuses = new List<StatModifier>();
            foreach (StatModifier bonus in Data.passivePerLevel) bonuses.Add(new StatModifier(bonus.stat, bonus.kind, bonus.value * Level));
            ownerStats.SetModifiers(this, bonuses);
        }

        private void OnDestroy()
        {
            if (charms != null) charms.Changed -= OnBonusesChanged;
            if (ownerStats != null) ownerStats.Changed -= OnBonusesChanged;
            OnOwnerChanged(Owner, null);
        }

        // Charms and the carrier's stats (artifacts) change the numbers, so archetypes refresh
        // whatever they cache (e.g. the aura circle size)
        private void OnBonusesChanged() => OnLevelChanged();

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.MaxLevel);
            OnLevelChanged();
            ApplyPassives();
        }

        /// <summary>What projectileCount counts, for the UI ("projectiles"); null = the archetype does not use it.</summary>
        public virtual string CountLabel => null;

        /// <summary>Text before the cooldown seconds in the UI.</summary>
        public virtual string CooldownLabel => Loc.T("cooldown", "перезарядка");

        /// <summary>What the damage number means, for the UI.</summary>
        public virtual string DamageLabel => Loc.T("damage", "урон");

        /// <summary>What lasts effectSeconds, for the UI.</summary>
        public virtual string EffectLabel => Loc.T("lasts", "длится");

        protected virtual void OnInit() { }
        protected virtual void OnLevelChanged() { }

        /// <summary>For archetypes that listen to the carrier. Called before OnInit, on a move and at the end (current = null).</summary>
        protected virtual void OnOwnerChanged(GameObject previous, GameObject current) { }
    }
}

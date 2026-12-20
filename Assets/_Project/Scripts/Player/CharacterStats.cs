using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Final stats of one character: final = (base + Σ flat) × (1 + Σ percent) over all modifiers.
    /// Sources: CharacterData.baseStats, the class buff (if active on this character's floor), the permanent
    /// stats melted on earlier levels (SaveSystem) and whatever is added with SetModifiers (artifacts).
    /// Pushes survival stats into Health and regenerates HP; movement, pickup, runes and XP read Get().
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class CharacterStats : MonoBehaviour
    {
        private static readonly object MeltedSource = new object();

        private Health health;
        private CharacterData data;
        private readonly List<StatModifier> modifiers = new List<StatModifier>();
        private readonly Dictionary<object, List<StatModifier>> extraSources = new Dictionary<object, List<StatModifier>>();

        public CharacterData Data => data;

        /// <summary>Tier of the floor this character stands on (decides the class buff).</summary>
        public FloorTier FloorTier { get; private set; } = FloorTier.Middle;

        public bool ClassBuffActive => data != null && data.ClassBuffActiveOn(FloorTier);

        /// <summary>Artifact type chosen for this character on the preparation screen.</summary>
        public ArtifactType ArtifactPriority { get; set; } = ArtifactType.None;

        /// <summary>Fired when any stat may have changed.</summary>
        public event Action Changed;

        private void Awake() => health = GetComponent<Health>();

        /// <summary>Sets the character and the floor it lives on; refills HP to the new max.</summary>
        public void Initialize(CharacterData characterData, FloorTier tier)
        {
            if (health == null) health = GetComponent<Health>();
            data = characterData;
            FloorTier = tier;
            if (ArtifactPriority == ArtifactType.None && data != null) ArtifactPriority = data.defaultArtifactPriority;
            extraSources[MeltedSource] = SaveSystem.MeltedStats(data);

            Rebuild();
            health.Initialize(Get(StatType.MaxHealth), Get(StatType.DodgeChance), Get(StatType.DamageResistance));
        }

        /// <summary>Adds or replaces a group of modifiers from one source (e.g. an artifact).</summary>
        public void SetModifiers(object source, IEnumerable<StatModifier> sourceModifiers)
        {
            extraSources[source] = new List<StatModifier>(sourceModifiers);
            Rebuild();
            health.SetStats(Get(StatType.MaxHealth), Get(StatType.DodgeChance), Get(StatType.DamageResistance));
        }

        public void RemoveModifiers(object source)
        {
            if (!extraSources.Remove(source)) return;
            Rebuild();
            health.SetStats(Get(StatType.MaxHealth), Get(StatType.DodgeChance), Get(StatType.DamageResistance));
        }

        public float Get(StatType stat)
        {
            float baseValue = data != null ? data.baseStats.Get(stat) : new CharacterBaseStats().Get(stat);
            return StatMath.Final(stat, baseValue, modifiers);
        }

        private void Rebuild()
        {
            modifiers.Clear();
            if (ClassBuffActive) modifiers.AddRange(data.classBuff);
            foreach (List<StatModifier> group in extraSources.Values) modifiers.AddRange(group);
            Changed?.Invoke();
        }

        // Runs on the floor's own time: a frozen floor's character does not regenerate
        private void Update()
        {
            float regen = Get(StatType.HealthRegen);
            if (regen > 0f) health.Heal(regen * Time.deltaTime);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>One rolled artifact: what it is and how strong.</summary>
    public readonly struct ArtifactRoll
    {
        public readonly ArtifactData data;
        public readonly ArtifactRarity rarity;

        public ArtifactRoll(ArtifactData data, ArtifactRarity rarity)
        {
            this.data = data;
            this.rarity = rarity;
        }

        public StatModifier Bonus => data.Bonus(rarity);
    }

    /// <summary>
    /// Everything tunable about artifacts except the type odds (those are in BalanceConfig, shared with the
    /// preparation screen): spawn timing and place, rarities, and the list of artifacts.
    /// Created in the editor: Create → RunicRealm → Artifact Config.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtifactConfig", menuName = "RunicRealm/Artifact Config")]
    public class ArtifactConfig : ScriptableObject
    {
        [Serializable]
        public class RaritySettings
        {
            [Tooltip("Chance = weight / sum of the three weights")]
            [Min(0f)] public float weight = 1f;
            public Color color = Color.white;
        }

        [Header("Spawning (every floor has its own timer, it stands still while the floor is frozen)")]
        [Tooltip("Seconds until the next artifact, random between min and max. Counted from the pickup of the previous one")]
        [Min(0.1f)] public float minInterval = 20f;
        [Min(0.1f)] public float maxInterval = 30f;

        [Tooltip("An artifact never appears closer than this to the character")]
        [Min(0f)] public float minDistanceFromCharacter = 12f;

        [Tooltip("Distance kept from the arena barriers")]
        [Min(0f)] public float edgeMargin = 3f;

        [Tooltip("Free space around the spawn point: no walls or obstacles within this radius")]
        [Min(0.1f)] public float clearRadius = 1f;

        [Header("Rarity")]
        public RaritySettings common = new RaritySettings { weight = 70f, color = new Color(0.85f, 0.88f, 0.92f) };
        public RaritySettings rare = new RaritySettings { weight = 25f, color = new Color(0.35f, 0.65f, 1f) };
        public RaritySettings epic = new RaritySettings { weight = 5f, color = new Color(1f, 0.65f, 0.15f) };

        [Header("Content")]
        [Tooltip("All artifacts that can appear; inside one type all are equally likely")]
        public List<ArtifactData> artifacts = new List<ArtifactData>();

        public RaritySettings Of(ArtifactRarity rarity) =>
            rarity == ArtifactRarity.Epic ? epic : rarity == ArtifactRarity.Rare ? rare : common;

        public float RollInterval() => UnityEngine.Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));

        /// <summary>
        /// Rolls the type (base weight + floor bonus + the character's priority), then an artifact of that type,
        /// then the rarity. A type without artifacts is skipped. Null if the list is empty.
        /// </summary>
        public ArtifactRoll? Roll(BalanceConfig balance, ArtifactType floorBonus, ArtifactType priority)
        {
            float[] chances = balance.ArtifactChances(floorBonus, priority);
            for (int i = 0; i < chances.Length; i++)
            {
                if (!artifacts.Exists(a => a != null && (int)a.type == i)) chances[i] = 0f;
            }

            int type = PickWeighted(chances);
            if (type < 0) return null;

            List<ArtifactData> ofType = artifacts.FindAll(a => a != null && (int)a.type == type);
            ArtifactData data = ofType[UnityEngine.Random.Range(0, ofType.Count)];
            int rarity = PickWeighted(new[] { common.weight, rare.weight, epic.weight });
            return new ArtifactRoll(data, (ArtifactRarity)Mathf.Max(0, rarity));
        }

        /// <summary>Index picked by weight, −1 if all weights are 0.</summary>
        private static int PickWeighted(float[] weights)
        {
            float total = 0f;
            foreach (float weight in weights) total += weight;
            if (total <= 0f) return -1;

            float roll = UnityEngine.Random.value * total;
            int last = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                last = i;
                roll -= weights[i];
                if (roll <= 0f) return i;
            }
            return last;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Artifacts one character has collected on this level (at 100% strength). Personal: the other two
    /// characters get nothing. Feeds the bonuses into CharacterStats; the list is also what will be
    /// melted into permanent stats after the level.
    /// </summary>
    [RequireComponent(typeof(CharacterStats))]
    public class CharacterArtifacts : MonoBehaviour
    {
        private readonly List<ArtifactRoll> collected = new List<ArtifactRoll>();

        public IReadOnlyList<ArtifactRoll> Collected => collected;

        public void Add(ArtifactRoll artifact)
        {
            collected.Add(artifact);
            GetComponent<CharacterStats>().SetModifiers(this, collected.Select(a => a.Bonus));
        }

        /// <summary>Bonuses summed per stat (for UI).</summary>
        public List<StatModifier> Totals() => collected
            .Select(a => a.Bonus)
            .GroupBy(b => (b.stat, b.kind))
            .Select(g => new StatModifier(g.Key.stat, g.Key.kind, g.Sum(b => b.value)))
            .ToList();
    }
}

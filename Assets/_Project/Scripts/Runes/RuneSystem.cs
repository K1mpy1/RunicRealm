using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The character's runes: adds new runes, levels up existing ones, starts with the
    /// character's starting rune. Each rune lives as a child object running its archetype.
    /// Later this becomes shared by all three characters (runes are common for the level).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class RuneSystem : MonoBehaviour
    {
        private readonly List<RuneBehaviour> runes = new List<RuneBehaviour>();

        public IReadOnlyList<RuneBehaviour> Runes => runes;

        /// <summary>Fired when a rune is added or leveled up.</summary>
        public event Action<RuneBehaviour> RuneChanged;

        private void Start()
        {
            CharacterData character = GetComponent<PlayerController>().Data;
            if (character != null && character.startingRune != null) AddOrLevelUp(character.startingRune);
        }

        /// <summary>Current level of a rune, 0 if the character doesn't have it.</summary>
        public int GetLevel(RuneData rune)
        {
            RuneBehaviour owned = Find(rune);
            return owned != null ? owned.Level : 0;
        }

        /// <summary>Can this rune still be offered (not owned yet, or below max level)?</summary>
        public bool CanTake(RuneData rune) => rune != null && GetLevel(rune) < rune.MaxLevel;

        /// <summary>New rune → level 1; owned rune → +1 level. Returns false if already maxed.</summary>
        public bool AddOrLevelUp(RuneData rune)
        {
            if (!CanTake(rune) || rune.behaviourPrefab == null) return false;

            RuneBehaviour owned = Find(rune);
            if (owned != null)
            {
                owned.SetLevel(owned.Level + 1);
            }
            else
            {
                owned = Instantiate(rune.behaviourPrefab, transform);
                owned.name = rune.displayName;
                owned.Init(gameObject, rune, 1);
                runes.Add(owned);
            }

            RuneChanged?.Invoke(owned);
            return true;
        }

        private RuneBehaviour Find(RuneData rune) => runes.Find(r => r.Data == rune);

        // Right-click the component header in Play mode to test higher levels
        [ContextMenu("Debug: Level Up All Runes")]
        private void DebugLevelUpAll()
        {
            foreach (RuneBehaviour rune in runes.ToArray()) AddOrLevelUp(rune.Data);
        }
    }
}

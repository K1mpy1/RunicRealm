using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The level's runes, shared by all three characters. Each rune lives as a child object running
    /// its archetype and is carried by the ACTIVE character: when the floor changes, the runes move
    /// to the new character (the old floor freezes without them).
    /// Lives on the Level object next to CharmSystem.
    /// </summary>
    public class RuneSystem : MonoBehaviour
    {
        private readonly List<RuneBehaviour> runes = new List<RuneBehaviour>();
        private CharmSystem charms;
        private PlayerController carrier;

        public IReadOnlyList<RuneBehaviour> Runes => runes;

        /// <summary>The character the runes are on right now.</summary>
        public PlayerController ActiveCharacter => carrier;

        /// <summary>Fired when a rune is added or leveled up.</summary>
        public event Action<RuneBehaviour> RuneChanged;

        private void Awake()
        {
            charms = GetComponent<CharmSystem>();
        }

        /// <summary>
        /// Called once by FloorManager: sets the first carrier and gives every character's
        /// starting rune (runes are shared; a rune two characters start with is given once).
        /// </summary>
        public void Initialize(IEnumerable<PlayerController> characters, PlayerController active)
        {
            carrier = active;
            foreach (PlayerController character in characters)
            {
                RuneData start = character.Data != null ? character.Data.startingRune : null;
                if (start != null && GetLevel(start) == 0) AddOrLevelUp(start);
            }
        }

        /// <summary>Moves all runes to another character (floor change).</summary>
        public void SetActiveCharacter(PlayerController character)
        {
            carrier = character;
            foreach (RuneBehaviour rune in runes)
            {
                rune.transform.SetParent(character.transform, false);
                rune.SetOwner(character.gameObject);
            }
        }

        /// <summary>Current level of a rune, 0 if the level doesn't have it.</summary>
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
            if (!CanTake(rune) || rune.behaviourPrefab == null || carrier == null) return false;

            RuneBehaviour owned = Find(rune);
            if (owned != null)
            {
                owned.SetLevel(owned.Level + 1);
            }
            else
            {
                owned = Instantiate(rune.behaviourPrefab, carrier.transform);
                owned.name = rune.displayName;
                owned.Init(carrier.gameObject, rune, 1, charms);
                runes.Add(owned);
            }

            RuneChanged?.Invoke(owned);
            BattleFx.Get().Ring(carrier.transform.position, 3f, rune.color, 0.5f);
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

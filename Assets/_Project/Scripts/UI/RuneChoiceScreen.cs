using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// "Choose 1 of 3 runes" screen shown when a wave reward is picked up.
    /// Pauses the whole game (Time.timeScale = 0) while open. The options are rolled by RunePool:
    /// new runes and level-ups of owned runes mixed together.
    /// Pick with the mouse or with keys 1–3.
    /// TODO later: replace the click with drawing the rune's symbol on the stone.
    /// </summary>
    public class RuneChoiceScreen : MonoBehaviour
    {
        /// <summary>The one screen of the scene; the reward pickup finds it here (prefabs can't reference scene objects).</summary>
        public static RuneChoiceScreen Instance { get; private set; }

        [Tooltip("Rules and list of runes that can be offered")]
        [SerializeField] private RunePool pool;

        [Tooltip("The floor this screen belongs to (for floor-unique runes)")]
        [SerializeField] private FloorData floor;

        [Tooltip("Panel that is hidden until a reward is picked up")]
        [SerializeField] private GameObject panel;

        [Tooltip("Cards of the screen; their count is the max number of options")]
        [SerializeField] private RuneChoiceSlot[] slots;

        private RuneSystem runes;
        private readonly List<RuneData> offered = new List<RuneData>();
        private bool isOpen;

        private void Awake()
        {
            Instance = this;
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (isOpen) Time.timeScale = 1f;
        }

        /// <summary>Rolls the options and pauses the game. Returns false if there is nothing to offer.</summary>
        public bool Open(RuneSystem owner)
        {
            if (isOpen || pool == null || owner == null) return false;

            CharacterData character = owner.GetComponent<PlayerController>().Data;
            offered.Clear();
            offered.AddRange(pool.Roll(owner, floor, character));
            if (offered.Count > slots.Length) offered.RemoveRange(slots.Length, offered.Count - slots.Length);

            if (offered.Count == 0)
            {
                Debug.Log("[RuneChoiceScreen] Nothing to offer: every rune of the pool is at max level");
                return false;
            }

            runes = owner;
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < offered.Count) slots[i].Setup(i, offered[i], owner.GetLevel(offered[i]), Pick);
                else slots[i].gameObject.SetActive(false);
            }

            isOpen = true;
            Time.timeScale = 0f; // mobs, projectiles and timers stand still; UI keeps working
            panel.SetActive(true);
            return true;
        }

        private void Update()
        {
            if (!isOpen || Keyboard.current == null) return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame) Pick(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) Pick(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) Pick(2);
        }

        private void Pick(int index)
        {
            if (!isOpen || index < 0 || index >= offered.Count) return;

            RuneData rune = offered[index];
            runes.AddOrLevelUp(rune);
            Debug.Log($"[RuneChoiceScreen] Chosen: {rune.displayName} → level {runes.GetLevel(rune)}");

            isOpen = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }
    }
}

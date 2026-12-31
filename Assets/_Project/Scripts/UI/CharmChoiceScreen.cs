using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// "Choose 1 of 2 charms" screen, opened every time the charm XP bar fills up.
    /// Pauses the game while open. If several bars fill in a row (or a rune screen is open),
    /// the choices wait in a queue and open one after another.
    /// Options come from CharmConfig.Roll (chances are in the config). Pick with the mouse or keys 1–2.
    /// </summary>
    public class CharmChoiceScreen : MonoBehaviour
    {
        [SerializeField] private CharmExperience experience;
        [SerializeField] private CharmSystem charms;

        [Tooltip("Panel that is hidden until a choice opens")]
        [SerializeField] private GameObject panel;

        [Tooltip("Cards of the screen; their count is the max number of options")]
        [SerializeField] private RuneChoiceSlot[] slots;

        private readonly List<CharmData> offered = new List<CharmData>();
        private int pending;
        private bool isOpen;

        private void Awake()
        {
            if (panel == null) return;
            if (panel.TryGetComponent(out Image dim)) dim.color = UiKit.Dim;
            Transform title = panel.transform.Find("Title");
            if (title != null && title.TryGetComponent(out Text heading))
            {
                heading.font = UiKit.TitleFont;
                heading.text = PixelText.Fix(Loc.T("Choose a Charm", "Выбери чар"));
                heading.fontSize = 56;
                heading.color = UiKit.Accent;
            }
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (experience != null) experience.BarFilled += OnBarFilled;
        }

        private void OnDisable()
        {
            if (experience != null) experience.BarFilled -= OnBarFilled;
        }

        private void OnDestroy()
        {
            if (isOpen) Time.timeScale = 1f;
        }

        private void OnBarFilled() => pending++;

        private void Update()
        {
            if (isOpen)
            {
                if (Keyboard.current == null) return;
                if (Keyboard.current.digit1Key.wasPressedThisFrame) Pick(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) Pick(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) Pick(2);
                return;
            }

            // timeScale 0 means another screen (runes, game over) owns the game right now: wait
            if (pending > 0 && Time.timeScale > 0f) Open();
        }

        private void Open()
        {
            offered.Clear();
            offered.AddRange(charms.Config.Roll());
            if (offered.Count > slots.Length) offered.RemoveRange(slots.Length, offered.Count - slots.Length);

            if (offered.Count == 0)
            {
                Debug.LogWarning("[CharmChoiceScreen] CharmConfig has no charms to offer", this);
                pending = 0;
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (i < offered.Count) SetupSlot(i, offered[i]);
                else slots[i].gameObject.SetActive(false);
            }

            isOpen = true;
            Time.timeScale = 0f;
            panel.SetActive(true);
        }

        private void SetupSlot(int index, CharmData charm)
        {
            string sign = charm.type == CharmType.Cooldown ? "−" : "+";
            float total = charms.TotalBonus(charm.type);
            string subtitle = charm.type == CharmType.Projectiles
                ? Loc.T($"+{charm.bonusPerPick:0} projectile   (now +{total:0})", $"+{charm.bonusPerPick:0} снаряд   (сейчас +{total:0})")
                : Loc.T($"{sign}{charm.bonusPerPick * 100f:0}%   (now {sign}{total * 100f:0}%)", $"{sign}{charm.bonusPerPick * 100f:0}%   (сейчас {sign}{total * 100f:0}%)");
            slots[index].Setup(index, charm.Title, subtitle, charm.Summary,
                UiKit.Glyph(charm.type), UiKit.Of(charm.type), Pick);
        }

        /// <summary>A burst of the charm's color around the character.</summary>
        private void ShowTaken(CharmData charm)
        {
            if (!charms.TryGetComponent(out RuneSystem runes) || runes.ActiveCharacter == null) return;
            Vector2 position = runes.ActiveCharacter.transform.position;
            BattleFx.Get().Ring(position, 3f, UiKit.Of(charm.type), 0.5f);
            BattleFx.Get().Sparks(position, UiKit.Of(charm.type), 16, 14f, 0.4f);
        }

        private void Pick(int index)
        {
            if (!isOpen || index < 0 || index >= offered.Count) return;

            CharmData charm = offered[index];
            charms.Add(charm);
            ShowTaken(charm);
            pending--;

            isOpen = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>One card of the rune choice screen: name, new/level info, description and a button.</summary>
    public class RuneChoiceSlot : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text nameText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text descriptionText;

        /// <param name="index">Position of the card (0-based), reported back on click.</param>
        /// <param name="currentLevel">Level the character has now; 0 = the rune is new.</param>
        public void Setup(int index, RuneData rune, int currentLevel, Action<int> onPick)
        {
            string subtitle = currentLevel <= 0
                ? "Новая руна"
                : $"Уровень {currentLevel} → {currentLevel + 1}";
            Setup(index, rune.displayName, subtitle, rune.description, onPick);
        }

        /// <summary>Generic card (also used for charms): any title, subtitle and description.</summary>
        public void Setup(int index, string title, string subtitle, string description, Action<int> onPick)
        {
            nameText.text = $"{index + 1}. {title}";
            levelText.text = subtitle;
            descriptionText.text = description;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPick(index));
            gameObject.SetActive(true);
        }
    }
}

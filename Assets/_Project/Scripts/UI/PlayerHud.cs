using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Shows the player's HP and charm XP as text. Updates only when they change (via events).
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private Text healthText;

        [SerializeField] private CharmExperience charmExperience;
        [SerializeField] private Text xpText;

        private void OnEnable()
        {
            if (player != null) player.Damaged += OnDamaged;
            if (charmExperience != null) charmExperience.Changed += OnXpChanged;
        }

        private void OnDisable()
        {
            if (player != null) player.Damaged -= OnDamaged;
            if (charmExperience != null) charmExperience.Changed -= OnXpChanged;
        }

        // Start, not Awake: by now PlayerController.Awake has already initialized Health
        private void Start()
        {
            RefreshHealth();
            RefreshXp();
        }

        private void OnDamaged(float amount) => RefreshHealth();
        private void OnXpChanged(float total) => RefreshXp();

        private void RefreshHealth()
        {
            if (player == null || healthText == null) return;
            healthText.text = $"HP {Mathf.CeilToInt(player.Current)} / {Mathf.CeilToInt(player.Max)}";
        }

        private void RefreshXp()
        {
            if (charmExperience == null || xpText == null) return;
            xpText.text = $"XP {charmExperience.Current:0}";
        }
    }
}

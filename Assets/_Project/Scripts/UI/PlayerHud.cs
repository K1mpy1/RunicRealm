using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Shows the ACTIVE character's HP as text and the charm XP as a bar. Follows the floor changes
    /// (via FloorManager), so it always shows the character you control. Updates via events.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private Text healthText;

        [SerializeField] private CharmExperience charmExperience;

        [Tooltip("Bar (Image type Filled, horizontal) showing the charm XP bar")]
        [SerializeField] private Image xpFill;

        private Health player;

        private void OnEnable()
        {
            if (floorManager != null) floorManager.ActiveFloorChanged += OnFloorChanged;
            if (charmExperience != null) charmExperience.Changed += OnXpChanged;
        }

        private void OnDisable()
        {
            if (floorManager != null) floorManager.ActiveFloorChanged -= OnFloorChanged;
            if (charmExperience != null) charmExperience.Changed -= OnXpChanged;
            SetPlayer(null);
        }

        // Start, not Awake: by now PlayerController.Awake has already initialized Health.
        // FloorManager may have announced the floor before this Start, so ask it directly as well.
        private void Start()
        {
            if (player == null && floorManager != null && floorManager.ActiveFloor != null)
                SetPlayer(floorManager.ActiveFloor.Character.GetComponent<Health>());
            RefreshXp();
        }

        private void OnFloorChanged(Floor floor) => SetPlayer(floor.Character.GetComponent<Health>());

        private void SetPlayer(Health newPlayer)
        {
            if (player != null) player.Damaged -= OnDamaged;
            player = newPlayer;
            if (player != null) player.Damaged += OnDamaged;
            RefreshHealth();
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
            if (charmExperience == null || xpFill == null) return;
            xpFill.fillAmount = charmExperience.Fraction;
        }
    }
}

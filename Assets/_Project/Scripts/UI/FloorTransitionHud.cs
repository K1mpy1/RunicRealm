using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Mirror UI: transitions left, short messages (mirror appeared / collected, no transitions left, artifact taken),
    /// and the preview screen (light haze over the target floor, its name and the timer bar).
    /// Reads FloorManager every frame (cheap) and uses unscaled time, because the game is paused
    /// during the preview.
    /// </summary>
    public class FloorTransitionHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private BalanceConfig balance;

        [Tooltip("Transitions left, e.g. 'Переходы: 2 / 2' (hidden until the mirror is collected)")]
        [SerializeField] private Text limitText;

        [Tooltip("Short messages above the XP bar")]
        [SerializeField] private Text promptText;

        [Tooltip("Whole preview group: the haze overlay, the label and the timer bar")]
        [SerializeField] private GameObject previewGroup;
        [SerializeField] private Text previewText;
        [SerializeField] private Image timerFill;

        [Tooltip("How long a message stays, seconds")]
        [Min(0f)] [SerializeField] private float toastSeconds = 4f;

        private bool sawMirrorSpawn;
        private bool sawUnlock;
        private string toast;
        private float toastLeft;

        private void Awake()
        {
            // A font with tall lines must not lose a line that is a pixel too high for its box
            foreach (Text text in new[] { limitText, promptText, previewText })
                if (text != null) text.verticalOverflow = VerticalWrapMode.Overflow;

            if (previewGroup != null) previewGroup.SetActive(false);
            if (limitText != null) limitText.gameObject.SetActive(false);
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (floorManager != null) floorManager.TransitionDenied += OnTransitionDenied;
            ArtifactPickup.Collected += OnArtifactCollected;
        }

        private void OnDisable()
        {
            if (floorManager != null) floorManager.TransitionDenied -= OnTransitionDenied;
            ArtifactPickup.Collected -= OnArtifactCollected;
        }

        private void OnTransitionDenied() => ShowToast("Нет переходов: пройдите волну", 2.5f);

        private void OnArtifactCollected(PlayerController player, ArtifactRoll artifact) =>
            ShowToast($"{artifact.data.displayName} ({StatNames.Of(artifact.rarity)}): {artifact.Bonus}", toastSeconds);

        private void ShowToast(string message, float seconds)
        {
            toast = message;
            toastLeft = seconds;
        }

        private void Update()
        {
            if (floorManager == null) return;

            if (floorManager.MirrorSpawned && !sawMirrorSpawn)
            {
                sawMirrorSpawn = true;
                ShowToast("Появилось зеркало! Найдите его", toastSeconds);
            }
            if (floorManager.TravelUnlocked && !sawUnlock)
            {
                sawUnlock = true;
                ShowToast("Зеркало получено! E — переход между этажами", toastSeconds);
            }
            if (toastLeft > 0f) toastLeft -= Time.unscaledDeltaTime;

            RefreshLimit();
            RefreshPrompt();
            RefreshPreview();
        }

        private void RefreshLimit()
        {
            if (limitText == null) return;
            limitText.gameObject.SetActive(floorManager.TravelUnlocked);
            if (floorManager.TravelUnlocked && balance != null)
                limitText.text = floorManager.FreeTravel
                    ? "Этаж пройден: уйти можно бесплатно"
                    : $"Переходы: {floorManager.TransitionsLeft} / {balance.maxTransitionsWithoutWave}";
        }

        private void RefreshPrompt()
        {
            if (promptText == null) return;

            bool show = toastLeft > 0f && !floorManager.IsPreviewing;
            promptText.gameObject.SetActive(show);
            if (show) promptText.text = toast;
        }

        private void RefreshPreview()
        {
            if (previewGroup == null) return;

            bool previewing = floorManager.IsPreviewing;
            previewGroup.SetActive(previewing);
            if (!previewing) return;

            bool cancel = floorManager.PreviewTarget == floorManager.ActiveFloor;
            string floorName = floorManager.PreviewTarget.Data != null ? floorManager.PreviewTarget.Data.displayName : "";
            if (previewText != null)
            {
                previewText.text = cancel
                    ? $"{floorName} (остаться) — переход отменится"
                    : $"Предпросмотр: {floorName}";
                previewText.text += "\nE — следующий этаж";
            }
            if (timerFill != null) timerFill.fillAmount = floorManager.TimerFraction;
        }
    }
}

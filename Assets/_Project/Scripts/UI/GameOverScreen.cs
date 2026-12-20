using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// End screen. Defeat: when ANY of the characters dies, the level is lost. Victory: when LevelProgress
    /// reports enough killed bosses; it also lists the permanent stats every character got. Pauses the game and shows
    /// a panel with two buttons: Restart reloads the level with the same characters,
    /// Preparation goes back to the preparation screen.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        [Tooltip("All characters of the level (one per floor)")]
        [SerializeField] private Health[] players;

        [Tooltip("Panel that is hidden until a character dies")]
        [SerializeField] private GameObject panel;

        [SerializeField] private Button restartButton;

        [Tooltip("Victory: the same panel opens with another title when the level is won")]
        [SerializeField] private LevelProgress levelProgress;

        [Tooltip("Permanent stats the characters get for the victory")]
        [SerializeField] private LevelRewards levelRewards;

        [Tooltip("Title of the panel (\"Поражение\" / \"Победа!\")")]
        [SerializeField] private Text titleText;

        [Tooltip("Optional: button that opens the preparation screen")]
        [SerializeField] private Button setupButton;

        [Tooltip("Scene name of the preparation screen")]
        [SerializeField] private string setupSceneName = "LevelSetup";

        private bool ended;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (setupButton != null) setupButton.onClick.AddListener(OpenSetup);
        }

        private void OnEnable()
        {
            if (levelProgress != null) levelProgress.LevelWon += OnLevelWon;
            foreach (Health player in players)
            {
                if (player != null) player.Died += OnPlayerDied;
            }
        }

        private void OnDisable()
        {
            if (levelProgress != null) levelProgress.LevelWon -= OnLevelWon;
            foreach (Health player in players)
            {
                if (player != null) player.Died -= OnPlayerDied;
            }
        }

        private void OnPlayerDied()
        {
            string who = "";
            foreach (Health player in players)
            {
                if (player != null && player.IsDead && player.TryGetComponent(out PlayerController character) && character.Data != null)
                    who = $"Погиб: {character.Data.displayName}";
            }
            Show("Поражение", who);
        }

        private void OnLevelWon()
        {
            if (ended) return; // already lost in this very frame
            Show("Победа!", $"Боссов убито: {levelProgress.BossesKilled} · Волн пройдено: {levelProgress.TotalWavesCompleted}");
            if (levelRewards != null) ShowRewards();
        }

        /// <summary>Who got what, under the buttons.</summary>
        private void ShowRewards()
        {
            var text = new StringBuilder("Постоянные бонусы из артефактов\n");
            foreach (LevelRewards.Result result in levelRewards.Grant())
            {
                string color = ColorUtility.ToHtmlStringRGB(result.character.color);
                string repeat = result.completedBefore ? ", уровень уже пройден этим героем" : "";
                text.Append($"\n<color=#{color}>{result.character.displayName}</color> " +
                            $"({result.meltFraction * 100f:0.#}%{repeat}): ");
                text.Append(result.gained.Count > 0 ? string.Join(", ", result.gained) : "артефактов не собрано");
                text.Append('\n');
            }

            var go = new GameObject("Rewards Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)go.transform;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -135f); // the panel's center is 0, the buttons end at −105
            rect.sizeDelta = new Vector2(1600f, 380f);

            var label = go.GetComponent<Text>();
            label.font = titleText != null ? titleText.font : UiKit.Font;
            label.alignment = TextAnchor.UpperCenter;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true; // long lists get a smaller font instead of running off the screen
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 30;
            label.text = text.ToString();
        }

        private void Show(string title, string details)
        {
            if (ended) return; // the first result counts: a dead hero's last bullets must not turn defeat into victory
            ended = true;

            Time.timeScale = 0f; // freeze mobs and physics; UI keeps working
            if (titleText != null)
            {
                titleText.verticalOverflow = VerticalWrapMode.Overflow;
                titleText.lineSpacing = 0.8f; // keeps the details above the buttons
                titleText.text = $"{title}\n<size=40>{details}</size>";
            }
            if (panel != null) panel.SetActive(true);
        }

        private void Restart()
        {
            // timeScale is global and survives scene loads, so reset it first
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OpenSetup()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(setupSceneName);
        }
    }
}

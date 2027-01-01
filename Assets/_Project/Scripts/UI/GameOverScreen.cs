using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// End screen. Defeat: when ANY of the characters dies, the level is lost. Victory: when LevelProgress
    /// reports enough killed bosses; it also lists the permanent stats every character got. Both show the earned shards. Pauses the game and shows
    /// a panel with two buttons: Restart reloads the level with the same characters,
    /// Preparation goes back to the preparation screen (after a victory: with the next level of the campaign).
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

        [Tooltip("Title of the panel (defeat or victory)")]
        [SerializeField] private Text titleText;

        [Tooltip("Optional: button that opens the preparation screen")]
        [SerializeField] private Button setupButton;

        [Tooltip("Scene name of the preparation screen")]
        [SerializeField] private string setupSceneName = "LevelSetup";

        private bool ended;
        private LevelData nextLevel; // opened by this victory

        private void Awake()
        {
            if (panel != null)
            {
                if (panel.TryGetComponent(out Image dim)) dim.color = UiKit.Dim;
                panel.SetActive(false);
            }
            if (titleText != null) titleText.font = UiKit.BoldFont;
            if (restartButton != null)
            {
                UiKit.Restyle(restartButton, UiKit.Primary, Loc.T("Restart", "Заново"));
                restartButton.onClick.AddListener(Restart);
            }
            if (setupButton != null)
            {
                UiKit.Restyle(setupButton, UiKit.PanelLight, Loc.T("Preparation", "Подготовка"));
                setupButton.onClick.AddListener(OpenSetup);
            }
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
                    who = Loc.T($"Fallen: {character.Data.Title}", $"Погиб: {character.Data.Title}");
            }
            if (ended) return;
            Show(Loc.T("Defeat", "Поражение"), who, UiKit.Bad);
            if (levelRewards != null) ShowUnderButtons(ShardsText());
        }

        private void OnLevelWon()
        {
            if (ended) return; // already lost in this very frame
            CampaignData campaign = CampaignData.Current;
            nextLevel = campaign != null ? campaign.Next(LevelLoadout.Level) : null;
            if (nextLevel != null && setupButton != null)
                setupButton.GetComponentInChildren<Text>(true).text = Loc.T("Next Level", "Дальше");

            Show(nextLevel != null ? Loc.T("Victory!", "Победа!") : Loc.T("Campaign Complete!", "Кампания пройдена!"), Loc.T($"Bosses killed: {levelProgress.BossesKilled} · Waves completed: {levelProgress.TotalWavesCompleted}", $"Боссов убито: {levelProgress.BossesKilled} · Волн пройдено: {levelProgress.TotalWavesCompleted}"), UiKit.Accent);
            if (levelRewards != null) ShowRewards();
        }

        private string ShardsText()
        {
            string bonus = levelRewards.FirstWinShards > 0
                ? Loc.T($" (first victory: {levelRewards.FirstWinShards})", $" (первая победа: {levelRewards.FirstWinShards})") : "";
            return $"<color={UiKit.Hex(UiKit.Accent)}>{Loc.T("Shards", "Осколки")}: +{levelRewards.ShardsEarned}</color>{bonus}";
        }

        /// <summary>Shards and who got what.</summary>
        private void ShowRewards()
        {
            var results = levelRewards.Grant(); // first: it also pays the shards for the first victory
            var text = new StringBuilder(ShardsText());
            text.Append(Loc.T("\n\nPermanent bonuses from artifacts\n", "\n\nПостоянные бонусы из артефактов\n"));
            foreach (LevelRewards.Result result in results)
            {
                string color = ColorUtility.ToHtmlStringRGB(Color.Lerp(UiKit.Soft(result.character.color), Color.white, 0.2f));
                string repeat = result.completedBefore ? Loc.T(", this hero has completed the level before", ", уровень уже пройден этим героем") : "";
                text.Append($"\n<color=#{color}>{result.character.Title}</color> " +
                            $"({result.meltFraction * 100f:0.#}%{repeat}): ");
                text.Append(result.gained.Count > 0 ? string.Join(", ", result.gained) : Loc.T("no artifacts collected", "артефактов не собрано"));
                text.Append('\n');
            }
            ShowUnderButtons(text.ToString());
        }

        private void ShowUnderButtons(string text)
        {
            var go = new GameObject("Rewards Text", typeof(RectTransform), typeof(PixelText));
            go.transform.SetParent(panel.transform, false);
            var rect = (RectTransform)go.transform;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -135f); // the panel's center is 0, the buttons end at −105
            rect.sizeDelta = new Vector2(1600f, 380f);

            var label = go.GetComponent<Text>();
            label.font = UiKit.Font;
            label.color = UiKit.TextMain;
            label.alignment = TextAnchor.UpperCenter;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true; // long lists get a smaller font instead of running off the screen
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 30;
            label.text = text;
        }

        private void Show(string title, string details, Color color)
        {
            if (ended) return; // the first result counts: a dead hero's last bullets must not turn defeat into victory
            ended = true;

            Time.timeScale = 0f; // freeze mobs and physics; UI keeps working
            if (titleText != null)
            {
                titleText.verticalOverflow = VerticalWrapMode.Overflow;
                titleText.lineSpacing = 0.8f; // keeps the details above the buttons
                titleText.color = color;
                titleText.text = $"{title}\n<size=40><color={UiKit.Hex(UiKit.TextMain)}>{details}</color></size>";
            }
            if (panel != null) panel.SetActive(true);
        }

        private void Restart()
        {
            // timeScale is global and survives scene loads, so reset it first
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>The preparation screen: of the next level after a victory, of the same one otherwise.</summary>
        private void OpenSetup()
        {
            if (nextLevel != null) LevelLoadout.SelectLevel(nextLevel);
            Time.timeScale = 1f;
            SceneManager.LoadScene(setupSceneName);
        }
    }
}

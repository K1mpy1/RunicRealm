using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// End screen. Defeat: when ANY of the characters dies, the level is lost. Victory: when LevelProgress
    /// reports enough killed bosses. Pauses the game and shows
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

        [Tooltip("Title of the panel (\"Поражение\" / \"Победа!\")")]
        [SerializeField] private Text titleText;

        [Tooltip("Optional: button that opens the preparation screen")]
        [SerializeField] private Button setupButton;

        [Tooltip("Scene name of the preparation screen")]
        [SerializeField] private string setupSceneName = "LevelSetup";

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
            if (levelProgress != null && levelProgress.IsWon) return; // already won
            Show("Поражение");
        }

        private void OnLevelWon() => Show("Победа!");

        private void Show(string title)
        {
            Time.timeScale = 0f; // freeze mobs and physics; UI keeps working
            if (titleText != null) titleText.text = title;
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

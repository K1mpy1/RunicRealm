using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Defeat screen: when the player dies, pauses the game and shows a panel with a Restart button.
    /// Restart reloads the current scene.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private Health player;

        [Tooltip("Panel that is hidden until the player dies")]
        [SerializeField] private GameObject panel;

        [SerializeField] private Button restartButton;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
        }

        private void OnEnable()
        {
            if (player != null) player.Died += OnPlayerDied;
        }

        private void OnDisable()
        {
            if (player != null) player.Died -= OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            Time.timeScale = 0f; // freeze mobs and physics; UI keeps working
            if (panel != null) panel.SetActive(true);
        }

        private void Restart()
        {
            // timeScale is global and survives scene loads, so reset it first
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

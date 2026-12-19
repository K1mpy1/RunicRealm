using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Shows the current wave number of the floor ("Волна 3 / 10"). Updates on WaveManager events.
    /// </summary>
    public class WaveHud : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private Text waveText;

        private bool allCompleted;

        private void OnEnable()
        {
            if (waveManager == null) return;
            waveManager.WaveStarted += OnWaveStarted;
            waveManager.AllWavesCompleted += OnAllWavesCompleted;
        }

        private void OnDisable()
        {
            if (waveManager == null) return;
            waveManager.WaveStarted -= OnWaveStarted;
            waveManager.AllWavesCompleted -= OnAllWavesCompleted;
        }

        private void Start() => Refresh();

        private void OnWaveStarted(int number) => Refresh();

        private void OnAllWavesCompleted()
        {
            allCompleted = true;
            Refresh();
        }

        private void Refresh()
        {
            if (waveManager == null || waveText == null) return;
            waveText.text = allCompleted
                ? "Все волны пройдены"
                : $"Волна {Mathf.Max(1, waveManager.CurrentWave)} / {waveManager.WaveCount}";
        }
    }
}

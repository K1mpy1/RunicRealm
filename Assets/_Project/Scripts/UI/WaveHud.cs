using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Shows the floor name and its wave number ("Средний этаж — Волна 3 / 10") for the ACTIVE floor.
    /// Reads the active floor every frame instead of relying on events, so after a floor change
    /// it always shows that floor's own wave counter.
    /// </summary>
    public class WaveHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private Text waveText;

        private string lastText;

        private void Update()
        {
            if (floorManager == null || waveText == null) return;

            Floor floor = floorManager.ActiveFloor;
            if (floor == null || floor.Waves == null) return;

            WaveManager waves = floor.Waves;
            string floorName = floor.Data != null ? floor.Data.displayName : "";
            bool allCompleted = waves.WaveCount > 0 && waves.CompletedWaves >= waves.WaveCount;

            // A floor that has not started its first wave yet is on wave 1
            string text;
            if (waves.IsBossDefeated) text = $"{floorName}: босс повержен";
            else if (waves.Boss != null) text = $"{floorName} — БОСС";
            else if (allCompleted) text = $"{floorName}: все волны пройдены, идёт босс…";
            else text = $"{floorName} — Волна {Mathf.Max(1, waves.CurrentWave)} / {waves.WaveCount}";

            if (text == lastText) return; // avoid rebuilding the UI text every frame
            lastText = text;
            waveText.text = text;
        }
    }
}

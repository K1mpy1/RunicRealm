using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Level-wide progress shared by all floors. For now: total completed waves
    /// (needed for mob strength and, later, ultra-rune thresholds 10/20/25).
    /// Will be absorbed by LevelManager.
    /// </summary>
    public class LevelProgress : MonoBehaviour
    {
        public int TotalWavesCompleted { get; private set; }

        public event Action<int> WavesCompletedChanged;

        public void ReportWaveCompleted()
        {
            TotalWavesCompleted++;
            WavesCompletedChanged?.Invoke(TotalWavesCompleted);
        }
    }
}

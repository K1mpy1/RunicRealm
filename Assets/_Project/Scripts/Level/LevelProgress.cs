using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Level-wide progress shared by all floors: total completed waves (mob strength, later ultra-rune
    /// thresholds 10/20/25) and killed bosses. The level is won the moment bossesToWin bosses are dead.
    /// Will be absorbed by LevelManager.
    /// </summary>
    public class LevelProgress : MonoBehaviour
    {
        [Tooltip("Bosses needed to win (BalanceConfig.bossesToWin)")]
        [SerializeField] private BalanceConfig balance;

        public int TotalWavesCompleted { get; private set; }
        public int BossesKilled { get; private set; }
        public bool IsWon { get; private set; }

        public int BossesToWin => balance != null ? balance.bossesToWin : 2;

        public event Action<int> WavesCompletedChanged;
        public event Action<int> BossKilled;

        /// <summary>Fired once, when the last needed boss dies.</summary>
        public event Action LevelWon;

        public void ReportWaveCompleted()
        {
            TotalWavesCompleted++;
            WavesCompletedChanged?.Invoke(TotalWavesCompleted);
        }

        public void ReportBossKilled()
        {
            BossesKilled++;
            Debug.Log($"[LevelProgress] Boss killed: {BossesKilled} / {BossesToWin}");
            BossKilled?.Invoke(BossesKilled);

            if (!IsWon && BossesKilled >= BossesToWin)
            {
                IsWon = true;
                LevelWon?.Invoke();
            }
        }
    }
}

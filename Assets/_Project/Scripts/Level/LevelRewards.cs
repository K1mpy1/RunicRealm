using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Shards for every completed wave and killed boss (kept after a defeat too) and for the first victory on the level.
    /// Permanent rewards for winning the level: melts every character's artifacts into permanent stats
    /// (BalanceConfig: a bigger part the first time this character completes this level, a smaller one later) and saves.
    /// The saved result also opens the next level of the campaign.
    /// Lives on the Level object.
    /// </summary>
    public class LevelRewards : MonoBehaviour
    {
        /// <summary>What one character got, for the victory screen.</summary>
        public class Result
        {
            public CharacterData character;
            public bool completedBefore;
            public float meltFraction;
            public int artifactCount;
            public List<StatModifier> gained;
        }

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private LevelProgress levelProgress;

        [Tooltip("The level's floors: their characters get the rewards")]
        [SerializeField] private Floor[] floors;

        private List<Result> results;

        /// <summary>Shards earned during this try, already in the save; the bonus for the first victory is included.</summary>
        public int ShardsEarned { get; private set; }

        /// <summary>Part of ShardsEarned paid for winning this level for the first time (0 = it was won before).</summary>
        public int FirstWinShards { get; private set; }

        private void OnEnable()
        {
            if (levelProgress == null) return;
            levelProgress.LevelWon += OnLevelWon;
            levelProgress.WavesCompletedChanged += OnWaveCompleted;
            levelProgress.BossKilled += OnBossKilled;
        }

        private void OnDisable()
        {
            if (levelProgress == null) return;
            levelProgress.LevelWon -= OnLevelWon;
            levelProgress.WavesCompletedChanged -= OnWaveCompleted;
            levelProgress.BossKilled -= OnBossKilled;
        }

        private void OnLevelWon() => Grant();
        private void OnWaveCompleted(int total) => Earn(balance.shardsPerWave);
        private void OnBossKilled(int total) => Earn(balance.shardsPerBoss);

        /// <returns>What was really paid: the base amount with the multiplier of the level.</returns>
        private int Earn(int baseAmount)
        {
            if (LevelLoadout.Level == null) return 0;
            int amount = LevelLoadout.Level.Shards(baseAmount);
            ShardsEarned += amount;
            SaveSystem.AddShards(amount);
            return amount;
        }

        /// <summary>
        /// Gives the rewards once and returns them; later calls return the same list. Safe to call from any
        /// LevelWon listener, whichever of them runs first.
        /// </summary>
        public IReadOnlyList<Result> Grant()
        {
            if (results != null) return results;
            if (levelProgress == null || !levelProgress.IsWon) return new List<Result>();
            // A hero died in the same frame, just before the last boss: the level is lost, nothing to melt
            foreach (Floor floor in floors)
            {
                if (floor != null && floor.Character.GetComponent<Health>().IsDead) return new List<Result>();
            }

            if (LevelLoadout.Level == null) return new List<Result>(); // no campaign asset: the error is already in the log
            string levelId = LevelLoadout.Level.id;
            bool firstWin = !SaveSystem.IsLevelCompleted(levelId); // asked before the results below mark it as completed

            results = new List<Result>();
            foreach (Floor floor in floors)
            {
                PlayerController player = floor != null ? floor.Character : null;
                if (player == null || player.Data == null || !player.TryGetComponent(out CharacterArtifacts artifacts)) continue;

                bool before = SaveSystem.HasCompleted(player.Data, levelId);
                float fraction = before ? balance.meltFractionRepeat : balance.meltFractionFirstClear;
                var gained = new List<StatModifier>();
                foreach (StatModifier bonus in artifacts.Totals())
                    gained.Add(new StatModifier(bonus.stat, bonus.kind, bonus.value * fraction));

                SaveSystem.AddLevelResult(player.Data, levelId, gained);
                results.Add(new Result
                {
                    character = player.Data,
                    completedBefore = before,
                    meltFraction = fraction,
                    artifactCount = artifacts.Collected.Count,
                    gained = gained,
                });
            }
            if (firstWin) FirstWinShards = Earn(balance.shardsFirstWin);
            SaveSystem.Save();
            return results;
        }
    }
}

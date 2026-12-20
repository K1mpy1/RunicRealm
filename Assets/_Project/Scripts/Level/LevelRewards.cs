using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Permanent rewards for winning the level: melts every character's artifacts into permanent stats
    /// (BalanceConfig: a bigger part the first time this character completes this level, a smaller one later) and saves.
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

        [Tooltip("Permanent id of this level in the save. Must be different on every level; do not change it later")]
        [SerializeField] private string levelId = "level_1";

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private LevelProgress levelProgress;

        [Tooltip("The level's floors: their characters get the rewards")]
        [SerializeField] private Floor[] floors;

        private List<Result> results;

        private void OnEnable()
        {
            if (levelProgress != null) levelProgress.LevelWon += OnLevelWon;
        }

        private void OnDisable()
        {
            if (levelProgress != null) levelProgress.LevelWon -= OnLevelWon;
        }

        private void OnLevelWon() => Grant();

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
            SaveSystem.Save();
            return results;
        }
    }
}

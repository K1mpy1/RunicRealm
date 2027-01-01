using System;
using System.Collections.Generic;
using System.Text;

namespace RunicRealm
{
    /// <summary>
    /// Numbers of the balance model, copied out of BalanceConfig so the math below is plain C#
    /// (no Unity types) and can be used by the game, the debug overlay and the editor check alike.
    /// </summary>
    public struct BalanceParams
    {
        public float mobGrowthPerFloorWave;   // a
        public float mobGrowthPerLevelWave;   // b
        public float playerGrowthPerWave;     // g
        public float floorExclusiveBonus;     // e
        public int floorExclusiveFullAtWave;  // K
        public float comfortRatio;            // player power / mob strength needed to clear a wave
        public float bossStrengthMultiplier;
        public int wavesPerFloor;
        public int mirrorOpensAfterWaves;
        public int startFloorIndex;
        public float difficultyExponent;      // mob difficulty = strength ^ this; 0 = 1
        public float levelMobStrength;        // multiplier of the campaign level (LevelData.mobStrength); 0 = 1
        public float permanentPower;          // talents and what the heroes bring from the levels won before; 0 = 1
    }

    /// <summary>
    /// The balance model:
    ///   mob strength  = (1 + a)^(floorWave - 1) × (1 + b)^levelWaves        (floor wave 1 = base strength)
    ///   difficulty    = strength ^ difficultyExponent; the boss (after the last wave) × bossStrengthMultiplier
    ///   player power  = (1 + g)^levelWaves × Π over floors (1 + e)^(min(floorWaves, K) / K)
    /// A level of the campaign multiplies the strength by its own number, and the heroes come to it with permanent power.
    /// The player's side is a deliberate simplification of runes, charms and artifacts: general growth comes from
    /// ANY completed wave, while the "floor exclusive" part (unique floor runes, the character's own runes and
    /// artifacts) only grows on its own floor. It is a model for tuning the numbers, not a game system.
    /// </summary>
    public static class BalanceModel
    {
        public static float MobStrength(float a, float b, int floorWave, int levelWaves)
        {
            return (float)(Math.Pow(1.0 + a, Math.Max(0, floorWave - 1)) * Math.Pow(1.0 + b, Math.Max(0, levelWaves)));
        }

        public static float PlayerPower(in BalanceParams p, IReadOnlyList<int> floorWaves)
        {
            int total = 0;
            double exclusive = 1.0;
            int k = Math.Max(1, p.floorExclusiveFullAtWave);
            for (int i = 0; i < floorWaves.Count; i++)
            {
                int waves = Math.Min(floorWaves[i], p.wavesPerFloor);
                total += waves;
                exclusive *= Math.Pow(1.0 + p.floorExclusiveBonus, Math.Min(waves, k) / (double)k);
            }
            return (float)(Math.Pow(1.0 + p.playerGrowthPerWave, total) * exclusive) * OrOne(p.permanentPower);
        }

        private static float OrOne(float value) => value > 0f ? value : 1f;

        /// <summary>
        /// power / difficulty of the next stage of a floor (≥ comfortRatio means it is clearable).
        /// Stages: waves 1..wavesPerFloor, then the boss (stored as wavesPerFloor + 1 = floor finished).
        /// </summary>
        public static float Ratio(in BalanceParams p, IReadOnlyList<int> floorWaves, int floor)
        {
            int total = 0;
            for (int i = 0; i < floorWaves.Count; i++) total += Math.Min(floorWaves[i], p.wavesPerFloor);

            int nextStage = floorWaves[floor] + 1;
            bool boss = nextStage > p.wavesPerFloor;
            float strength = MobStrength(p.mobGrowthPerFloorWave, p.mobGrowthPerLevelWave,
                boss ? p.wavesPerFloor + 1 : nextStage, total) * OrOne(p.levelMobStrength);
            if (boss) strength *= p.bossStrengthMultiplier;
            return PlayerPower(p, floorWaves) / (float)Math.Pow(strength, OrOne(p.difficultyExponent));
        }

        /// <summary>
        /// How many waves can be cleared in a row on ONE floor (no other floor visited) before the next
        /// wave gets too strong — the "it is time to leave" point the player should feel.
        /// </summary>
        public static int WavesBeforeTooHard(in BalanceParams p, int floorCount, int floor)
        {
            var waves = new int[floorCount];
            while (waves[floor] < p.wavesPerFloor && Ratio(p, waves, floor) >= p.comfortRatio) waves[floor]++;
            return waves[floor];
        }
    }

    /// <summary>
    /// Checks the design rule "clearing 2 floors up to their bosses without ever visiting the third is impossible".
    /// Explores every order in which the player can clear waves (states = waves cleared per floor) and asks
    /// whether the two-boss victory is reachable when one floor is forbidden, and when none is.
    /// </summary>
    public static class TwoFloorRuleChecker
    {
        public struct Scenario
        {
            public string name;
            public int forbiddenFloor;   // -1 = all floors allowed
            public bool victoryReachable;
            public int bestMaxWaves;     // most waves cleared in total on any reachable path
        }

        public static List<Scenario> Check(in BalanceParams p, string[] floorNames)
        {
            var result = new List<Scenario>();
            result.Add(Explore(p, -1, "All three floors", floorNames));
            for (int f = 0; f < floorNames.Length; f++)
                result.Add(Explore(p, f, $"Never visiting {floorNames[f]}", floorNames));
            return result;
        }

        private static Scenario Explore(in BalanceParams p, int forbidden, string name, string[] floorNames)
        {
            int floors = floorNames.Length;
            int last = p.wavesPerFloor + 1; // boss killed
            int n = last + 1;
            int stateCount = 1;
            for (int i = 0; i < floors; i++) stateCount *= n;

            var seen = new bool[stateCount];
            var stack = new Stack<int[]>();
            var start = new int[floors];
            seen[Encode(start, n)] = true;
            stack.Push(start);

            bool victory = false;
            int best = 0;

            while (stack.Count > 0)
            {
                int[] state = stack.Pop();
                int sum = 0, bosses = 0;
                for (int i = 0; i < floors; i++)
                {
                    sum += Math.Min(state[i], p.wavesPerFloor);
                    if (state[i] >= last) bosses++;
                }
                best = Math.Max(best, sum);
                if (bosses >= 2) { victory = true; continue; } // the level ends at the 2nd boss

                for (int f = 0; f < floors; f++)
                {
                    if (state[f] >= last) continue;

                    // The mirror opens after N waves on the start floor, so a forbidden start floor may still
                    // be played that long; any other forbidden floor is never entered
                    int cap = f == forbidden ? (f == p.startFloorIndex ? p.mirrorOpensAfterWaves : 0) : last;
                    if (state[f] >= cap) continue;

                    if (BalanceModel.Ratio(p, state, f) < p.comfortRatio) continue;

                    var next = (int[])state.Clone();
                    next[f]++;
                    int code = Encode(next, n);
                    if (seen[code]) continue;
                    seen[code] = true;
                    stack.Push(next);
                }
            }

            return new Scenario { name = name, forbiddenFloor = forbidden, victoryReachable = victory, bestMaxWaves = best };
        }

        private static int Encode(int[] state, int n)
        {
            int code = 0;
            for (int i = 0; i < state.Length; i++) code = code * n + state[i];
            return code;
        }

        /// <summary>True when the rule holds: all floors can win, and no two-floor path can.</summary>
        public static bool RuleHolds(List<Scenario> scenarios)
        {
            foreach (Scenario s in scenarios)
            {
                if (s.forbiddenFloor < 0 && !s.victoryReachable) return false;
                if (s.forbiddenFloor >= 0 && s.victoryReachable) return false;
            }
            return true;
        }

        // Scenario 0 is "all floors", the rest are one per forbidden floor
        private static int FloorCount(List<Scenario> scenarios) => scenarios.Count - 1;

        public static string Report(in BalanceParams p, List<Scenario> scenarios)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Two-floor rule check (victory = 2 bosses killed):");
            foreach (Scenario s in scenarios)
            {
                bool ok = s.forbiddenFloor < 0 ? s.victoryReachable : !s.victoryReachable;
                sb.AppendLine($"  [{(ok ? "OK" : "FAIL")}] {s.name}: victory {(s.victoryReachable ? "reachable" : "unreachable")}, " +
                              $"max {s.bestMaxWaves} waves cleared");
            }
            sb.AppendLine("Staying on one floor from the start, waves cleared before the next one is too strong: " +
                          $"{BalanceModel.WavesBeforeTooHard(p, FloorCount(scenarios), p.startFloorIndex)} (aim: ~3-5).");
            sb.Append(RuleHolds(scenarios)
                ? "Rule holds: the player has to level on all three floors."
                : "Rule BROKEN: tune a, b, g, e (BalanceConfig) and run the check again.");
            return sb.ToString();
        }
    }
}

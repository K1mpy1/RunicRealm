using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Menu RunicRealm → Check Two-Floor Rule: runs the balance model on the BalanceConfig asset and prints
    /// the result to the Console, plus the mob strength table. Needs no scene and no Play mode, so you can
    /// change a, b, g, e in the BalanceConfig and re-check in a second.
    /// </summary>
    public static class BalanceCheckMenu
    {
        private const string BalancePath = "Assets/_Project/Data/Balance/BalanceConfig.asset";
        private static readonly string[] FloorNames = { "Low", "Middle", "High" };

        [MenuItem("RunicRealm/Check Two-Floor Rule")]
        public static void Check()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            if (balance == null)
            {
                Debug.LogError($"[BalanceCheck] No BalanceConfig at {BalancePath}. Run RunicRealm → Build Sandbox Scene first.");
                return;
            }

            BalanceParams p = balance.ToParams();
            var scenarios = TwoFloorRuleChecker.Check(p, FloorNames);
            string report = TwoFloorRuleChecker.Report(p, scenarios) + "\n\n" + StrengthTable(balance, p);

            if (TwoFloorRuleChecker.RuleHolds(scenarios)) Debug.Log("[BalanceCheck] " + report);
            else Debug.LogWarning("[BalanceCheck] " + report);
        }

        /// <summary>Mob strength by floor wave when the player only stays on that floor (levelWaves = wave - 1).</summary>
        private static string StrengthTable(BalanceConfig balance, BalanceParams p)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Staying on one floor: wave → mob strength × / player power × / ratio (≥ " + p.comfortRatio + " = clearable)");
            var floors = new int[FloorNames.Length];
            for (int wave = 1; wave <= p.wavesPerFloor; wave++)
            {
                floors[p.startFloorIndex] = wave - 1;
                float strength = balance.MobStrength(wave, wave - 1);
                float power = BalanceModel.PlayerPower(p, floors);
                float ratio = BalanceModel.Ratio(p, floors, p.startFloorIndex);
                sb.AppendLine($"  wave {wave,2}: mobs ×{strength,5:0.00}   player ×{power,5:0.00}   ratio {ratio,4:0.00}" +
                              (ratio < p.comfortRatio ? "   ← too strong, leave" : ""));
            }
            return sb.ToString();
        }
    }
}

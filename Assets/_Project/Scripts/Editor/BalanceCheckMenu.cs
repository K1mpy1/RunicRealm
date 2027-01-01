using System.Text;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Menu RunicRealm → Check Two-Floor Rule: runs the balance model on the BalanceConfig asset for every level of the
    /// campaign and prints the result to the Console, plus the mob strength table. Needs no scene and no Play mode, so you
    /// can change a, b, g, e in the BalanceConfig or mobStrength of a level and re-check in a second.
    /// </summary>
    public static class BalanceCheckMenu
    {
        private const string BalancePath = "Assets/_Project/Data/Balance/BalanceConfig.asset";
        private static readonly string[] FloorNames = { "Low", "Middle", "High" };

        // Level strengths tried when looking for the allowed range
        private const float MinStrength = 0.5f, MaxStrength = 2f, StrengthStep = 0.02f;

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
            string campaign = CampaignTable(balance, out bool campaignHolds);
            string report = TwoFloorRuleChecker.Report(p, scenarios) + "\n\n" + campaign + "\n" + StrengthTable(balance, p);

            if (campaignHolds && TwoFloorRuleChecker.RuleHolds(scenarios)) Debug.Log("[BalanceCheck] " + report);
            else Debug.LogWarning("[BalanceCheck] " + report);
        }

        /// <summary>
        /// The rule on every level, and which mobStrength a level may have: weaker mobs could be beaten on two floors,
        /// stronger ones could not be beaten at all.
        /// </summary>
        private static string CampaignTable(BalanceConfig balance, out bool holds)
        {
            holds = true;
            CampaignData campaign = CampaignData.Current;
            if (campaign == null) return "No campaign: run RunicRealm → Build Campaign.\n";

            // The range is the same for every level, only moved by the power the heroes bring
            float exponent = balance.ToParams().difficultyExponent;
            float firstLevelPower = balance.ToParams().permanentPower;
            FindRange(balance, out float low, out float high);

            var text = new StringBuilder("Campaign: level, mob strength, allowed strength\n");
            for (int i = 0; i < campaign.levels.Count; i++)
            {
                LevelData level = campaign.levels[i];
                if (level == null) continue;
                BalanceParams p = balance.ToParams(level.mobStrength, i);
                bool ok = TwoFloorRuleChecker.RuleHolds(TwoFloorRuleChecker.Check(p, FloorNames));
                holds &= ok;
                float shift = Mathf.Pow(p.permanentPower / firstLevelPower, 1f / exponent);
                text.AppendLine($"  [{(ok ? "OK" : "FAIL")}] {i + 1}. {level.displayName}: ×{level.mobStrength:0.00}, allowed {low * shift:0.00} – {high * shift:0.00}, " +
                                $"first wave too strong on one floor: {BalanceModel.WavesBeforeTooHard(p, FloorNames.Length, p.startFloorIndex) + 1}");
            }
            return text.ToString();
        }

        private static void FindRange(BalanceConfig balance, out float low, out float high)
        {
            low = high = 0f;
            for (float strength = MinStrength; strength <= MaxStrength; strength += StrengthStep)
            {
                if (!TwoFloorRuleChecker.RuleHolds(TwoFloorRuleChecker.Check(balance.ToParams(strength), FloorNames))) continue;
                if (low <= 0f) low = strength;
                high = strength;
            }
        }

        /// <summary>Mob strength by floor wave when the player only stays on that floor (levelWaves = wave - 1).</summary>
        private static string StrengthTable(BalanceConfig balance, BalanceParams p)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Level 1, staying on one floor: wave → mob strength × / player power × / ratio (≥ " + p.comfortRatio + " = clearable)");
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

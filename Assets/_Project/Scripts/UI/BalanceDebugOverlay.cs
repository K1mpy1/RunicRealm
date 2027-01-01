using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// Debug overlay for tuning mob strength (F3 shows / hides it, F4 prints the two-floor check to the Console,
    /// F5 kills every mob of the active floor: a quick way to the boss; only in the editor and development builds).
    /// For every floor: its wave, the mob strength multiplier new mobs get right now and for the next wave
    /// (split into the floor part (1+a)^wave and the level part (1+b)^totalWaves), and how the player's
    /// modelled power compares to it. Also shows whether the "2 floors are not enough" rule currently holds.
    /// Drawn with IMGUI (OnGUI), so it needs no UI objects in the scene.
    /// </summary>
    public class BalanceDebugOverlay : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private LevelProgress levelProgress;
        [SerializeField] private BalanceConfig balance;

        [SerializeField] private bool visible;

        private static readonly string[] FloorNames = { "Low", "Middle", "High" };

        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private List<TwoFloorRuleChecker.Scenario> ruleResult;
        private float ruleCheckedAt = -100f;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f3Key.wasPressedThisFrame) visible = !visible;

            if (keyboard.f5Key.wasPressedThisFrame && Debug.isDebugBuild && Time.timeScale > 0f) KillAllMobs();

            if (keyboard.f4Key.wasPressedThisFrame && balance != null)
            {
                BalanceParams p = balance.ToParams(LevelLoadout.MobStrength, LevelLoadout.LevelNumber - 1);
                Debug.Log("[BalanceDebugOverlay] " + TwoFloorRuleChecker.Report(p, TwoFloorRuleChecker.Check(p, FloorNames)));
            }
        }

        // Mob.Active holds only the active floor's mobs; the copy is needed because deaths change the list
        private static void KillAllMobs()
        {
            foreach (Mob mob in new List<Mob>(Mob.Active))
            {
                if (mob != null) mob.Health.TakeDamage(new DamageInfo(float.MaxValue, true, true));
            }
        }

        private void OnGUI()
        {
            if (!visible || floorManager == null || balance == null || floorManager.Floors == null) return;

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true };
                titleStyle = new GUIStyle(labelStyle) { fontStyle = FontStyle.Bold };
            }

            IReadOnlyList<Floor> floors = floorManager.Floors;
            BalanceParams p = balance.ToParams(LevelLoadout.MobStrength, LevelLoadout.LevelNumber - 1);
            int levelWaves = levelProgress != null ? levelProgress.TotalWavesCompleted : 0;

            // Waves completed per floor: the model's state
            var cleared = new int[floors.Count];
            for (int i = 0; i < floors.Count; i++) cleared[i] = floors[i].Waves != null ? floors[i].Waves.CompletedWaves : 0;

            // The rule check is cheap, but there is no need to rerun it every frame
            if (ruleResult == null || Time.unscaledTime - ruleCheckedAt > 1f)
            {
                ruleResult = TwoFloorRuleChecker.Check(p, FloorNames);
                ruleCheckedAt = Time.unscaledTime;
            }

            const float width = 880f;
            const float rowHeight = 26f;
            GUILayout.BeginArea(new Rect(16f, 150f, width, 330f), GUI.skin.box);

            GUILayout.Label("Balance debug  (F3 hide · F4 print rule check · F5 kill all mobs)", titleStyle);
            GUILayout.Label($"Level {LevelLoadout.LevelNumber} (mobs ×{LevelLoadout.MobStrength:0.##})    Waves completed on the level: <b>{levelWaves}</b>    " +
                            $"Player power (model): <b>×{BalanceModel.PlayerPower(p, cleared):0.00}</b>", labelStyle);

            GUILayout.BeginHorizontal();
            Cell("Floor", 130f, titleStyle); Cell("Wave", 80f, titleStyle); Cell("Mobs now", 140f, titleStyle);
            Cell("Next wave", 140f, titleStyle); Cell("floor × level", 170f, titleStyle); Cell("Power / mobs", 190f, titleStyle);
            GUILayout.EndHorizontal();

            for (int i = 0; i < floors.Count; i++)
            {
                Floor floor = floors[i];
                WaveManager waves = floor.Waves;
                if (waves == null) continue;

                int wave = Mathf.Max(1, waves.CurrentWave);
                float now = waves.StrengthOf(wave);
                float next = waves.StrengthOf(wave + 1);
                float floorPart = BalanceModel.MobStrength(balance.mobStrengthPerFloorWave, 0f, wave, 0);
                float levelPart = BalanceModel.MobStrength(0f, balance.mobStrengthPerLevelWave, 1, levelWaves);

                // Ratio for the NEXT wave to clear on this floor: below comfortRatio = too strong, time to leave
                float ratio = BalanceModel.Ratio(p, cleared, i);
                string color = ratio >= p.comfortRatio ? "#7CFC9A" : "#FF7070";
                string marker = floor == floorManager.ActiveFloor ? "► " : "   ";
                string name = floor.Data != null ? floor.Data.Title : FloorNames[Mathf.Min(i, 2)];

                GUILayout.BeginHorizontal(GUILayout.Height(rowHeight));
                Cell(marker + name, 130f, labelStyle);
                Cell($"{wave}/{waves.WaveCount}", 80f, labelStyle);
                Cell($"×{now:0.00}", 140f, labelStyle);
                Cell($"×{next:0.00}", 140f, labelStyle);
                Cell($"{floorPart:0.00} × {levelPart:0.00}", 170f, labelStyle);
                Cell($"<color={color}>{ratio:0.00}  {(ratio >= p.comfortRatio ? "ok" : "too strong")}</color>", 190f, labelStyle);
                GUILayout.EndHorizontal();
            }

            bool holds = TwoFloorRuleChecker.RuleHolds(ruleResult);
            GUILayout.Label($"Two-floor rule (config numbers): <color={(holds ? "#7CFC9A" : "#FF7070")}>" +
                            $"{(holds ? "holds" : "BROKEN")}</color>   Waves before too hard on one floor: " +
                            $"<b>{BalanceModel.WavesBeforeTooHard(p, floors.Count, p.startFloorIndex)}</b>", labelStyle);

            GUILayout.EndArea();
        }

        private static void Cell(string text, float width, GUIStyle style) => GUILayout.Label(text, style, GUILayout.Width(width));
    }
}

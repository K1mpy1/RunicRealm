using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Top center: the floor name with its wave, and a row of marks: one per wave and a bigger one for the boss.
    /// Filled = completed, gold = going on now. Shows the floor being looked at, so during the mirror preview
    /// the player sees how far the target floor is.
    /// Builds its UI in code; put it on the HUD canvas.
    /// </summary>
    public class WaveHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;

        private const float MarkWidth = 26f, MarkHeight = 6f, MarkGap = 6f, BossSize = 18f;

        private static readonly Color Empty = HudRoot.BarBack;

        private readonly List<Image> marks = new List<Image>();
        private RectTransform row;
        private Image bossMark;
        private Text title;
        private string lastText;

        private void Awake()
        {
            HudRoot.RemoveOld(transform, "Wave Text");
            RectTransform root = HudRoot.Get(transform);

            UiKit.Place(UiKit.PanelBox("Plaque", root, UiKit.Panel, UiKit.Outline), UiKit.Top, 0f, 14f, 560f, 98f);
            title = HudRoot.Label("Floor And Wave", root, 26, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true);
            UiKit.Place(title, UiKit.Top, 0f, -12f, 540f, 36f);
            row = UiKit.Place(UiKit.Group("Wave Marks", root), UiKit.Top, 0f, -50f, 0f, BossSize);
            bossMark = UiKit.Image("Boss", row, UiKit.Octagon, Empty);
            BuildMarks(0);
        }

        private void Update()
        {
            Floor floor = floorManager != null ? floorManager.ViewedFloor : null;
            if (floor == null || floor.Waves == null || floor.Data == null) return;

            WaveManager waves = floor.Waves;
            if (marks.Count != waves.WaveCount) BuildMarks(waves.WaveCount);

            Color color = UiKit.Of(floor.Data.tier);
            for (int i = 0; i < marks.Count; i++)
                marks[i].color = i < waves.CompletedWaves ? color : i < waves.CurrentWave ? UiKit.Accent : Empty;
            bossMark.color = waves.IsBossDefeated ? color : waves.Boss != null ? UiKit.Accent : Empty;

            string text = $"<color={UiKit.Hex(color)}>{floor.Data.Title}</color>  ·  {Stage(waves)}";
            if (text == lastText) return; // avoid rebuilding the UI text every frame
            lastText = text;
            title.text = text;
        }

        private static string Stage(WaveManager waves)
        {
            if (waves.IsBossDefeated) return Loc.T("boss defeated", "босс повержен");
            if (waves.Boss != null) return Loc.T("boss", "босс");
            if (waves.WaveCount > 0 && waves.CompletedWaves >= waves.WaveCount) return Loc.T("the boss is coming…", "идёт босс…");
            return Loc.T($"wave {Mathf.Max(1, waves.CurrentWave)}", $"волна {Mathf.Max(1, waves.CurrentWave)}"); // a floor that has not started yet is on wave 1
        }

        private void BuildMarks(int count)
        {
            foreach (Image mark in marks) Destroy(mark.gameObject);
            marks.Clear();

            const float step = MarkWidth + MarkGap;
            float width = count * step + BossSize;
            for (int i = 0; i < count; i++)
            {
                Image mark = UiKit.Image("Wave", row, null, Empty);
                marks.Add(UiKit.Place(mark, UiKit.Center, -width / 2f + i * step + MarkWidth / 2f, 0f, MarkWidth, MarkHeight));
            }
            UiKit.Place(bossMark, UiKit.Center, (width - BossSize) / 2f, 0f, BossSize, BossSize);
        }
    }
}

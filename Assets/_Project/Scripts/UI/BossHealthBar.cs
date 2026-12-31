using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// HP bar of the boss of the floor being shown, under the wave marks; hidden while there is no boss.
    /// Marks on the bar show where the next attack phases start.
    /// Builds its UI in code; put it on the HUD canvas.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private Color fillColor = new Color(0.85f, 0.2f, 0.25f);

        private const float Width = 720f, Height = 14f, DistanceFromTop = 160f;

        private GameObject root;
        private Image fill;
        private Text nameText;
        private Mob shownBoss;
        private readonly List<GameObject> phaseMarks = new List<GameObject>();

        private void Awake()
        {
            Image bar = HudRoot.Bar("Boss Bar", HudRoot.Get(transform), UiKit.Soft(fillColor), out fill);
            UiKit.Place(bar, UiKit.Top, 0f, -DistanceFromTop, Width, Height);
            root = bar.gameObject;

            nameText = HudRoot.Label("Name", root.transform, 26, new Color(0.86f, 0.7f, 0.65f), TextAnchor.MiddleCenter, bold: true);
            UiKit.Place(nameText, UiKit.Top, 0f, 38f, Width, 34f);
            root.SetActive(false);
        }

        private void Update()
        {
            Floor floor = floorManager != null ? floorManager.ViewedFloor : null;
            Mob boss = floor != null && floor.Waves != null ? floor.Waves.Boss : null;

            bool show = boss != null && !boss.Health.IsDead;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;

            if (boss != shownBoss) SetBoss(boss);
            HudRoot.SetFill(fill, boss.Health.Current / boss.Health.Max);
        }

        /// <summary>Another boss: its name and new phase marks on the bar.</summary>
        private void SetBoss(Mob boss)
        {
            shownBoss = boss;
            nameText.text = boss.Data.Title;
            foreach (GameObject mark in phaseMarks) Destroy(mark);
            phaseMarks.Clear();

            var phases = boss.GetComponent<BossPhases>();
            if (phases == null || phases.Phases == null) return;

            for (int i = 1; i < phases.Phases.Count; i++)
            {
                Image mark = UiKit.Image("Phase Mark", root.transform, null, UiKit.TextMain);
                RectTransform rect = mark.rectTransform;
                rect.anchorMin = new Vector2(phases.Phases[i].startsAtHealth, 0f);
                rect.anchorMax = new Vector2(phases.Phases[i].startsAtHealth, 1f);
                rect.sizeDelta = new Vector2(3f, 6f); // a little higher than the bar
                rect.anchoredPosition = Vector2.zero;
                phaseMarks.Add(mark.gameObject);
            }
        }
    }
}

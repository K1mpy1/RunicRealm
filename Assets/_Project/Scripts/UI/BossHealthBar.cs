using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Big HP bar of the boss of the ACTIVE floor, at the top of the screen; hidden while there is no boss.
    /// Builds its own UI in code; put it on the HUD canvas.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;

        [SerializeField] private Vector2 size = new Vector2(900f, 30f);
        [SerializeField] private float topOffset = 150f;
        [SerializeField] private Color fillColor = new Color(0.85f, 0.2f, 0.25f);

        private GameObject root;
        private Image fill;
        private Text nameText;

        private void Awake()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            root = new GameObject("Boss Bar", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -topOffset);
            rootRect.sizeDelta = size;

            var back = new GameObject("Back", typeof(RectTransform), typeof(Image));
            back.transform.SetParent(root.transform, false);
            Stretch((RectTransform)back.transform);
            back.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            back.GetComponent<Image>().raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(root.transform, false);
            var fillRect = (RectTransform)fillGo.transform;
            Stretch(fillRect);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fill = fillGo.GetComponent<Image>();
            fill.color = fillColor;
            fill.raycastTarget = false;

            var textGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(root.transform, false);
            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0.5f, 0f);
            textRect.anchoredPosition = new Vector2(0f, 4f);
            textRect.sizeDelta = new Vector2(0f, 44f);
            nameText = textGo.GetComponent<Text>();
            nameText.font = font;
            nameText.fontSize = 34;
            nameText.alignment = TextAnchor.LowerCenter;
            nameText.color = new Color(1f, 0.8f, 0.75f);
            nameText.raycastTarget = false;

            root.SetActive(false);
        }

        private void Update()
        {
            Floor floor = floorManager != null ? floorManager.ActiveFloor : null;
            Mob boss = floor != null && floor.Waves != null ? floor.Waves.Boss : null;

            bool show = boss != null && !boss.Health.IsDead;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;

            // Scale the fill from the left edge (no sprite needed, unlike Image.Type.Filled)
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(boss.Health.Current / boss.Health.Max), 1f);
            fill.rectTransform.offsetMax = Vector2.zero;
            nameText.text = boss.Data.displayName;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

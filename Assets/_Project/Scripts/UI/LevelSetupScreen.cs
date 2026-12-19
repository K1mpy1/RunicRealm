using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Preparation screen before a level (its own scene). One row per floor (High, Middle, Low):
    /// - the character standing there (◄ ► cycle through the unlocked characters; picking one that stands
    ///   on another floor swaps the two), with class, whether the class buff works here and special runes;
    /// - the character's artifact priority (4 buttons);
    /// - the chance of every artifact type on that floor with this priority.
    /// "Start" stores the choice in LevelLoadout and loads the level scene.
    /// Builds its UI in code; put it on a Canvas (CanvasScaler 1920×1080).
    /// </summary>
    public class LevelSetupScreen : MonoBehaviour
    {
        [Tooltip("Which characters exist and are unlocked")]
        [SerializeField] private CharacterRoster roster;

        [Tooltip("The level's floors (any order: each is placed by its tier)")]
        [SerializeField] private FloorData[] floors;

        [Tooltip("Artifact odds (base / floor bonus / priority weights)")]
        [SerializeField] private BalanceConfig balance;

        [Tooltip("Scene of the level to load on Start")]
        [SerializeField] private string levelSceneName = "Sandbox";

        private static readonly ArtifactType[] ArtifactTypes =
            { ArtifactType.Agility, ArtifactType.Survival, ArtifactType.Magic, ArtifactType.Efficiency };

        private class Row
        {
            public FloorData floor;
            public Text characterName, classText, buffText, runesText;
            public Button[] priorityButtons;
            public Text[] chanceTexts;
        }

        private readonly FloorData[] byTier = new FloorData[LevelLoadout.FloorCount];
        private readonly CharacterData[] assigned = new CharacterData[LevelLoadout.FloorCount];
        private readonly Dictionary<CharacterData, ArtifactType> priorities = new Dictionary<CharacterData, ArtifactType>();
        private readonly List<Row> rows = new List<Row>();
        private List<CharacterData> available = new List<CharacterData>();

        private Font font;
        private Button startButton;
        private Text statusText;

        private void Start()
        {
            Time.timeScale = 1f; // could be 0 when coming back from a defeat
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (roster == null || floors == null || balance == null)
            {
                Debug.LogError("LevelSetupScreen: roster, floors or BalanceConfig is not assigned", this);
                return;
            }

            foreach (FloorData floor in floors)
            {
                if (floor != null) byTier[(int)floor.tier] = floor;
            }
            available = roster.Unlocked();

            AssignDefaults();
            BuildUi();
            Refresh();
        }

        // ---------- Choice logic ----------

        private void AssignDefaults()
        {
            foreach (CharacterData character in available) priorities[character] = character.defaultArtifactPriority;

            // Coming back from the level: keep the previous choice
            if (LevelLoadout.IsSet)
            {
                for (int tier = 0; tier < assigned.Length; tier++)
                {
                    CharacterData character = LevelLoadout.Characters[tier];
                    if (character == null || !available.Contains(character)) continue;
                    assigned[tier] = character;
                    if (LevelLoadout.Priorities[tier] != ArtifactType.None) priorities[character] = LevelLoadout.Priorities[tier];
                }
            }

            // Otherwise every class goes to the floor it is buffed on, the rest fill the gaps
            PlaceByClass(CharacterClass.Upper, FloorTier.High);
            PlaceByClass(CharacterClass.Lower, FloorTier.Low);
            PlaceByClass(CharacterClass.General, FloorTier.Middle);
            for (int tier = 0; tier < assigned.Length; tier++)
            {
                if (assigned[tier] != null) continue;
                foreach (CharacterData character in available)
                {
                    if (TierOf(character) >= 0) continue;
                    assigned[tier] = character;
                    break;
                }
            }
        }

        private void PlaceByClass(CharacterClass cls, FloorTier tier)
        {
            if (assigned[(int)tier] != null) return;
            foreach (CharacterData character in available)
            {
                if (character.characterClass != cls || TierOf(character) >= 0) continue;
                assigned[(int)tier] = character;
                return;
            }
        }

        /// <summary>Floor tier the character stands on, −1 if none.</summary>
        private int TierOf(CharacterData character) => System.Array.IndexOf(assigned, character);

        /// <summary>Next / previous character for a floor; one standing elsewhere swaps places with the current one.</summary>
        private void Cycle(int tier, int step)
        {
            if (available.Count == 0) return;

            int index = available.IndexOf(assigned[tier]);
            int next = ((index < 0 ? 0 : index + step) % available.Count + available.Count) % available.Count;
            CharacterData chosen = available[next];

            int otherTier = TierOf(chosen);
            if (otherTier >= 0 && otherTier != tier) assigned[otherTier] = assigned[tier];
            assigned[tier] = chosen;
            Refresh();
        }

        private void SetPriority(int tier, ArtifactType type)
        {
            if (assigned[tier] == null) return;
            priorities[assigned[tier]] = type;
            Refresh();
        }

        private ArtifactType PriorityOf(CharacterData character) =>
            character != null && priorities.TryGetValue(character, out ArtifactType type) ? type : ArtifactType.None;

        private bool IsComplete()
        {
            for (int tier = 0; tier < assigned.Length; tier++)
            {
                if (byTier[tier] == null) continue; // the level has no such floor
                if (assigned[tier] == null) return false;
            }
            return true;
        }

        private void StartLevel()
        {
            if (!IsComplete()) return;

            var chosenPriorities = new ArtifactType[LevelLoadout.FloorCount];
            for (int tier = 0; tier < chosenPriorities.Length; tier++) chosenPriorities[tier] = PriorityOf(assigned[tier]);
            LevelLoadout.Set(assigned, chosenPriorities);
            SceneManager.LoadScene(levelSceneName);
        }

        // ---------- UI ----------

        private void Refresh()
        {
            foreach (Row row in rows)
            {
                int tier = (int)row.floor.tier;
                CharacterData character = assigned[tier];
                ArtifactType priority = PriorityOf(character);

                row.characterName.text = character != null ? character.displayName : "— нет —";
                row.characterName.color = character != null ? character.color : Color.white;
                row.classText.text = character != null ? $"Класс: {StatNames.Of(character.characterClass)}" : "";

                if (character == null) row.buffText.text = "";
                else if (character.ClassBuffActiveOn(row.floor.tier))
                    row.buffText.text = $"<color=#7CFC9A>Баф класса здесь: {Describe(character.classBuff)}</color>";
                else
                    row.buffText.text = "<color=#999999>Баф класса на этом этаже не действует</color>";

                row.runesText.text = character != null ? $"Особые руны: {RuneNames(character)}" : "";

                for (int i = 0; i < ArtifactTypes.Length; i++)
                {
                    bool selected = priority == ArtifactTypes[i];
                    row.priorityButtons[i].GetComponent<Image>().color =
                        selected ? new Color(0.85f, 0.65f, 0.25f) : new Color(0.25f, 0.27f, 0.33f);
                }

                float[] chances = balance.ArtifactChances(row.floor.bonusArtifactType, priority);
                float best = Mathf.Max(chances);
                for (int i = 0; i < ArtifactTypes.Length; i++)
                {
                    string value = $"{chances[i] * 100f:0}%";
                    row.chanceTexts[i].text = Mathf.Approximately(chances[i], best) ? $"<b><color=#FFD75E>{value}</color></b>" : value;
                }
            }

            bool complete = IsComplete();
            startButton.interactable = complete;
            statusText.text = complete ? "" : "Поставь персонажа на каждый этаж";
        }

        private static string Describe(List<StatModifier> buff)
        {
            if (buff == null || buff.Count == 0) return "нет";
            var sb = new StringBuilder();
            for (int i = 0; i < buff.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(buff[i]);
            }
            return sb.ToString();
        }

        private static string RuneNames(CharacterData character)
        {
            if (character.specialRunes == null || character.specialRunes.Count == 0) return "нет";
            var names = new List<string>();
            foreach (RuneData rune in character.specialRunes)
            {
                if (rune != null) names.Add(rune.displayName);
            }
            return names.Count > 0 ? string.Join(", ", names) : "нет";
        }

        private void BuildUi()
        {
            var background = CreateImage("Background", transform, new Color(0.09f, 0.09f, 0.12f));
            Stretch(background.rectTransform);

            Text title = CreateText("Title", transform, 64, TextAnchor.MiddleCenter, "Подготовка к уровню");
            Place(title.rectTransform, new Vector2(0f, -30f), new Vector2(1600f, 90f));

            // Column headers
            const float headerY = -130f;
            Place(CreateText("H Floor", transform, 30, TextAnchor.MiddleLeft, "Этаж").rectTransform, new Vector2(-910f, headerY), new Vector2(300f, 50f), left: true);
            Place(CreateText("H Character", transform, 30, TextAnchor.MiddleLeft, "Персонаж").rectTransform, new Vector2(-580f, headerY), new Vector2(640f, 50f), left: true);
            Place(CreateText("H Priority", transform, 30, TextAnchor.MiddleLeft, "Приоритет артефактов").rectTransform, new Vector2(100f, headerY), new Vector2(400f, 50f), left: true);
            Place(CreateText("H Chances", transform, 30, TextAnchor.MiddleLeft, "Шанс артефакта на этаже").rectTransform, new Vector2(510f, headerY), new Vector2(420f, 50f), left: true);

            // Rows: High on top, Low at the bottom
            float y = -190f;
            for (int tier = LevelLoadout.FloorCount - 1; tier >= 0; tier--)
            {
                if (byTier[tier] == null) continue;
                rows.Add(CreateRow(byTier[tier], y));
                y -= 240f;
            }

            startButton = CreateButton("Start Button", transform, "Начать уровень", 44, new Color(0.3f, 0.55f, 0.35f));
            var startRect = startButton.GetComponent<RectTransform>();
            startRect.anchorMin = startRect.anchorMax = startRect.pivot = new Vector2(0.5f, 0f);
            startRect.anchoredPosition = new Vector2(0f, 40f);
            startRect.sizeDelta = new Vector2(480f, 100f);
            startButton.onClick.AddListener(StartLevel);

            statusText = CreateText("Status", transform, 30, TextAnchor.MiddleCenter, "");
            statusText.color = new Color(1f, 0.6f, 0.5f);
            statusText.rectTransform.anchorMin = statusText.rectTransform.anchorMax = statusText.rectTransform.pivot = new Vector2(0.5f, 0f);
            statusText.rectTransform.anchoredPosition = new Vector2(0f, 150f);
            statusText.rectTransform.sizeDelta = new Vector2(1000f, 50f);
        }

        private Row CreateRow(FloorData floor, float y)
        {
            int tier = (int)floor.tier;
            var row = new Row { floor = floor };

            var panel = CreateImage($"Row {floor.displayName}", transform, new Color(1f, 1f, 1f, 0.05f));
            Place(panel.rectTransform, new Vector2(0f, y), new Vector2(1860f, 220f));
            Transform p = panel.transform;

            // Floor
            Text floorName = CreateText("Floor Name", p, 38, TextAnchor.UpperLeft, $"<b>{floor.displayName}</b>");
            PlaceIn(floorName.rectTransform, 20f, -15f, 310f, 50f);
            string bonus = floor.bonusArtifactType != ArtifactType.None
                ? $"Чаще артефакты: {StatNames.Of(floor.bonusArtifactType)}" : "Нейтральный этаж";
            Text floorInfo = CreateText("Floor Info", p, 24, TextAnchor.UpperLeft,
                (string.IsNullOrEmpty(floor.description) ? "" : floor.description + "\n") + bonus);
            PlaceIn(floorInfo.rectTransform, 20f, -70f, 310f, 150f);

            // Character: ◄ name ►, then class, buff, runes
            Button prev = CreateButton("Prev", p, "◄", 40, new Color(0.25f, 0.27f, 0.33f));
            PlaceIn(prev.GetComponent<RectTransform>(), 350f, -15f, 70f, 60f);
            prev.onClick.AddListener(() => Cycle(tier, -1));

            row.characterName = CreateText("Character", p, 38, TextAnchor.MiddleCenter, "");
            PlaceIn(row.characterName.rectTransform, 425f, -15f, 450f, 60f);

            Button next = CreateButton("Next", p, "►", 40, new Color(0.25f, 0.27f, 0.33f));
            PlaceIn(next.GetComponent<RectTransform>(), 880f, -15f, 70f, 60f);
            next.onClick.AddListener(() => Cycle(tier, 1));

            row.classText = CreateText("Class", p, 26, TextAnchor.UpperLeft, "");
            PlaceIn(row.classText.rectTransform, 350f, -85f, 640f, 36f);
            row.buffText = CreateText("Buff", p, 24, TextAnchor.UpperLeft, "");
            PlaceIn(row.buffText.rectTransform, 350f, -122f, 640f, 60f);
            row.runesText = CreateText("Runes", p, 24, TextAnchor.UpperLeft, "");
            PlaceIn(row.runesText.rectTransform, 350f, -178f, 640f, 36f);

            // Artifact priority (2 × 2 buttons) and chances
            row.priorityButtons = new Button[ArtifactTypes.Length];
            row.chanceTexts = new Text[ArtifactTypes.Length];
            for (int i = 0; i < ArtifactTypes.Length; i++)
            {
                ArtifactType type = ArtifactTypes[i];
                Button button = CreateButton($"Priority {type}", p, StatNames.Of(type), 26, Color.gray);
                PlaceIn(button.GetComponent<RectTransform>(), 1030f + (i % 2) * 195f, -20f - (i / 2) * 75f, 185f, 62f);
                button.onClick.AddListener(() => SetPriority(tier, type));
                row.priorityButtons[i] = button;

                Text chance = CreateText($"Chance {type}", p, 26, TextAnchor.MiddleLeft, "");
                PlaceIn(chance.rectTransform, 1440f, -12f - i * 48f, 85f, 46f);
                row.chanceTexts[i] = chance;

                Text label = CreateText($"Chance Label {type}", p, 26, TextAnchor.MiddleLeft, StatNames.Of(type));
                PlaceIn(label.rectTransform, 1530f, -12f - i * 48f, 320f, 46f);
            }
            return row;
        }

        // ---------- UI helpers ----------

        private Text CreateText(string objectName, Transform parent, int size, TextAnchor alignment, string value)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static Image CreateImage(string objectName, Transform parent, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Button CreateButton(string objectName, Transform parent, string label, int size, Color color)
        {
            Image image = CreateImage(objectName, parent, color);
            var button = image.gameObject.AddComponent<Button>();
            Text text = CreateText("Text", image.transform, size, TextAnchor.MiddleCenter, label);
            Stretch(text.rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Anchored to the top center of the screen; 'left' puts the pivot on the left edge.</summary>
        private static void Place(RectTransform rect, Vector2 position, Vector2 size, bool left = false)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(left ? 0f : 0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Inside a row: position from the row's top-left corner.</summary>
        private static void PlaceIn(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}

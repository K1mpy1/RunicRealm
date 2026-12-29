using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Preparation screen before a level (its own scene).
    /// - Top: a tile for every character of the game (locked ones too) with the floor they stand on.
    /// - Below: a card per floor (Low, Middle, High) with its character, their runes and the artifact priority.
    /// One floor card is active: a click on a tile puts that character there; one who stands on another floor swaps
    /// places with the current one. The "i" buttons open details of a character or a floor.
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

        [Tooltip("Scene opened by the Menu button")]
        [SerializeField] private string menuSceneName = "MainMenu";

        private const float RowWidth = 1782f, TileGap = 14f, TileHeight = 178f, CardWidth = 570f, CardHeight = 646f, RuneSize = 50f;

        private class Tile
        {
            public CharacterData character;
            public Image back, outline, marker;
            public Text markerText;
        }

        private class Card
        {
            public FloorData floor;
            public Image outline, portrait, glyph;
            public Text hint, characterName, characterInfo, buffText;
            public Button details;
            public RectTransform runes;
            public ArtifactWheel wheel;
        }

        private readonly FloorData[] byTier = new FloorData[LevelLoadout.FloorCount];
        private readonly CharacterData[] assigned = new CharacterData[LevelLoadout.FloorCount];
        private readonly Dictionary<CharacterData, ArtifactType> priorities = new Dictionary<CharacterData, ArtifactType>();
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly List<Card> cards = new List<Card>();
        private List<CharacterData> available = new List<CharacterData>();
        private int activeTier;

        private Button startButton;
        private Text statusText;
        private UiPopup popup;

        private void Start()
        {
            Time.timeScale = 1f; // could be 0 when coming back from a defeat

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
            SaveSystem.Unlock(roster.UnlockedForGood()); // the starting characters go into the save too

            AssignDefaults();
            activeTier = System.Array.FindIndex(byTier, floor => floor != null);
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

        private void SelectFloor(int tier)
        {
            activeTier = tier;
            Refresh();
        }

        /// <summary>Puts the character on the active floor; one standing elsewhere swaps places with the current one.</summary>
        private void Pick(CharacterData character)
        {
            if (!available.Contains(character) || activeTier < 0) return;
            int otherTier = TierOf(character);
            if (otherTier >= 0 && otherTier != activeTier) assigned[otherTier] = assigned[activeTier];
            assigned[activeTier] = character;
            Refresh();
        }

        private void SetPriority(int tier, ArtifactType type)
        {
            if (assigned[tier] == null) return;
            priorities[assigned[tier]] = type;
            activeTier = tier;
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

        // ---------- Refresh ----------

        private void Refresh()
        {
            foreach (Tile tile in tiles) RefreshTile(tile);
            foreach (Card card in cards) RefreshCard(card);

            bool complete = IsComplete();
            startButton.interactable = complete;
            statusText.text = complete ? "" : "Поставь персонажа на каждый этаж";
        }

        private void RefreshTile(Tile tile)
        {
            int tier = TierOf(tile.character);
            bool standing = tier >= 0;
            Color floorColor = standing ? UiKit.Of((FloorTier)tier) : UiKit.Outline;
            tile.back.color = standing ? Color.Lerp(UiKit.PanelLight, floorColor, 0.22f) : UiKit.PanelLight;
            tile.outline.color = floorColor;
            tile.marker.color = standing ? VfxSprites.WithAlpha(floorColor, 0.9f) : Color.clear;
            tile.markerText.text = standing ? byTier[tier].displayName : "";
        }

        private void RefreshCard(Card card)
        {
            FloorTier tier = card.floor.tier;
            CharacterData character = assigned[(int)tier];
            ArtifactType priority = PriorityOf(character);
            Color floorColor = UiKit.Of(tier);

            bool active = (int)tier == activeTier;
            card.outline.color = active ? floorColor : Color.Lerp(UiKit.Outline, floorColor, 0.25f);
            card.hint.text = active ? "выбери героя сверху" : "";

            card.portrait.color = character != null ? character.color : UiKit.Outline;
            card.glyph.sprite = character != null ? UiKit.Glyph(character) : UiKit.Glyph("lock");
            card.characterName.text = character != null ? character.displayName : "— нет —";
            card.characterInfo.text = character != null ? $"{ShortClass(character)} · {RuneTexts.Of(character.build)}" : "";
            bool buffed = character != null && character.ClassBuffActiveOn(tier);
            card.buffText.text = character == null ? "" : buffed ? "Баф класса действует" : "Баф класса не действует";
            card.buffText.color = buffed ? UiKit.Good : UiKit.TextMuted;
            card.details.interactable = character != null;
            ShowRunes(card.runes, character);
            card.wheel.Show(priority, balance.ArtifactChances(card.floor.bonusArtifactType, priority));
        }

        /// <summary>The starting rune and the character's own ones: badges with names.</summary>
        private static void ShowRunes(RectTransform row, CharacterData character)
        {
            UiKit.Clear(row);
            if (character == null) return;

            var runes = new List<RuneData>();
            if (character.startingRune != null) runes.Add(character.startingRune);
            foreach (RuneData rune in character.specialRunes)
            {
                if (rune != null && !runes.Contains(rune)) runes.Add(rune);
            }

            float step = row.sizeDelta.x / Mathf.Max(1, runes.Count);
            for (int i = 0; i < runes.Count; i++)
            {
                float x = (i - (runes.Count - 1) / 2f) * step;
                UiKit.Place(UiKit.Medallion("Rune", row, UiKit.Glyph(runes[i]), runes[i].color, RuneSize), UiKit.Top, x, 0f, RuneSize, RuneSize);
                string kind = runes[i] == character.startingRune ? "стартовая" : "особая";
                Text label = UiKit.Label("Rune Name", row,
                    $"{runes[i].displayName}\n<size=15><color={UiKit.Hex(UiKit.TextMuted)}>{kind}</color></size>", 18, UiKit.TextMain, TextAnchor.UpperCenter);
                label.lineSpacing = 0.8f;
                UiKit.Place(label, UiKit.Top, x, -RuneSize - 4f, step, 40f);
            }
        }

        private static string ShortClass(CharacterData character) => character.characterClass.ToString();

        // ---------- UI ----------

        private void BuildUi()
        {
            UiBackdrop.Create(transform, 1300f, 0.1f);

            UiKit.Place(UiKit.Button("Back", transform, "Меню", 28, UiKit.PanelLight, () => SceneManager.LoadScene(menuSceneName), "left"),
                UiKit.TopLeft, 69f, -18f, 210f, 60f);
            UiKit.Place(UiKit.Label("Title", transform, "Подготовка к уровню", 46, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -12f, 1100f, 70f);

            BuildTiles();

            // One card per floor: Low, Middle, High from left to right
            for (int tier = 0; tier < LevelLoadout.FloorCount; tier++)
            {
                if (byTier[tier] != null) cards.Add(CreateCard(byTier[tier], (tier - 1) * (RowWidth - CardWidth) / 2f));
            }

            startButton = UiKit.Button("Start Button", transform, "Начать уровень", 38, UiKit.Primary, StartLevel, "play");
            UiKit.Place(startButton, UiKit.Bottom, 0f, 22f, 520f, 82f);

            statusText = UiKit.Label("Status", transform, "", 26, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleLeft);
            UiKit.Place(statusText, UiKit.Bottom, 580f, 34f, 560f, 60f);

            popup = UiPopup.Create(transform); // last: above everything
        }

        private void BuildTiles()
        {
            var characters = new List<CharacterData>();
            foreach (CharacterRoster.Entry entry in roster.characters)
            {
                if (entry?.character != null && !characters.Contains(entry.character)) characters.Add(entry.character);
            }

            // All of them in one row, whatever their number is
            float step = Mathf.Min(300f, (RowWidth + TileGap) / Mathf.Max(1, characters.Count));
            for (int i = 0; i < characters.Count; i++)
                CreateTile(characters[i], (i - (characters.Count - 1) / 2f) * step, step - TileGap);
        }

        private void CreateTile(CharacterData character, float x, float width)
        {
            bool open = available.Contains(character);
            Button button = UiKit.Button("Tile " + character.name, transform, null, 20, UiKit.PanelLight, () => Pick(character));
            UiKit.Place(button, UiKit.Top, x, -94f, width, TileHeight);
            button.interactable = open;
            Transform p = button.transform;

            Image portrait = UiKit.Image("Portrait", p, UiKit.Octagon, open ? character.color : UiKit.Outline);
            UiKit.Place(portrait, UiKit.Top, 0f, -10f, 72f, 72f);
            UiKit.Place(UiKit.Image("Glyph", portrait.transform, open ? UiKit.Glyph(character) : UiKit.Glyph("lock"), UiKit.GlyphDark),
                UiKit.Center, 0f, 0f, 42f, 42f);
            UiKit.Place(UiKit.Label("Name", p, open ? character.displayName : "???", 21, UiKit.TextMain, bold: true), UiKit.Top, 0f, -84f, width - 12f, 30f);
            UiKit.Place(UiKit.Label("Info", p, open ? $"{ShortClass(character)} · {RuneTexts.Of(character.build)}" : "ещё не открыт", 17, UiKit.TextMuted),
                UiKit.Top, 0f, -114f, width - 12f, 24f);
            if (!open) return;

            UiKit.Place(UiKit.Button("Info Button", p, null, 22, UiKit.PanelLight, () => ShowCharacter(character), "info"),
                UiKit.TopRight, -8f, -8f, 38f, 38f);
            Image marker = UiKit.Place(UiKit.Image("Floor", p, UiKit.Box, Color.clear), UiKit.Bottom, 0f, 6f, width - 24f, 28f);
            tiles.Add(new Tile
            {
                character = character,
                back = button.GetComponent<Image>(),
                outline = p.Find("Outline").GetComponent<Image>(),
                marker = marker,
                markerText = UiKit.Stretch(UiKit.Label("Floor Name", marker.transform, "", 17, UiKit.Background, bold: true)),
            });
        }

        private Card CreateCard(FloorData floor, float x)
        {
            int tier = (int)floor.tier;
            Color color = UiKit.Of(floor.tier);
            var card = new Card { floor = floor };

            Image panel = UiKit.PanelBox($"Card {floor.tier}", transform, UiKit.Panel, UiKit.Outline, raycast: true);
            UiKit.Place(panel, UiKit.Top, x, -286f, CardWidth, CardHeight);
            Transform p = panel.transform;
            card.outline = p.Find("Outline").GetComponent<Image>();
            // The whole card is clickable; its buttons and the wheel take their own clicks first
            var select = panel.gameObject.AddComponent<Button>();
            select.transition = Selectable.Transition.None;
            select.onClick.AddListener(() => SelectFloor(tier));

            // Floor: name and the button with its details
            UiKit.Place(UiKit.Label("Floor Name", p, floor.displayName, 30, color, TextAnchor.MiddleLeft, bold: true),
                UiKit.TopLeft, 26f, -12f, 250f, 46f);
            card.hint = UiKit.Label("Hint", p, "", 18, UiKit.Accent, TextAnchor.MiddleRight);
            UiKit.Place(card.hint, UiKit.TopRight, -82f, -14f, 230f, 44f);
            UiKit.Place(UiKit.Image("Floor Line", p, null, new Color(color.r, color.g, color.b, 0.6f)), UiKit.TopLeft, 26f, -60f, 90f, 4f);
            UiKit.Place(UiKit.Button("Floor Info", p, null, 26, UiKit.PanelLight, () => ShowFloor(floor), "info"),
                UiKit.TopRight, -20f, -14f, 46f, 46f);

            // Character: portrait on the left, name, class and build, class buff on the right
            UiKit.Place(UiKit.Image("Portrait Ring", p, UiKit.OctagonOutline, new Color(color.r, color.g, color.b, 0.8f)), UiKit.TopLeft, 26f, -78f, 116f, 116f);
            card.portrait = UiKit.Place(UiKit.Image("Portrait", p, UiKit.Octagon, Color.white), UiKit.TopLeft, 35f, -87f, 98f, 98f);
            card.glyph = UiKit.Image("Glyph", card.portrait.transform, UiKit.Glyph("general"), UiKit.GlyphDark);
            UiKit.Place(card.glyph, UiKit.Center, 0f, 0f, 56f, 56f);
            card.characterName = UiKit.Label("Character", p, "", 29, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true);
            UiKit.Place(card.characterName, UiKit.TopLeft, 160f, -78f, 330f, 42f);
            card.characterInfo = UiKit.Label("Class And Build", p, "", 21, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(card.characterInfo, UiKit.TopLeft, 160f, -120f, 390f, 30f);
            card.buffText = UiKit.Label("Buff", p, "", 20, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(card.buffText, UiKit.TopLeft, 160f, -152f, 390f, 30f);
            card.details = UiKit.Button("Character Info", p, null, 26, UiKit.PanelLight, () => ShowCharacter(assigned[tier]), "info");
            UiKit.Place(card.details, UiKit.TopRight, -20f, -78f, 46f, 46f);

            card.runes = UiKit.Place(UiKit.Group("Runes", p), UiKit.Top, 0f, -208f, CardWidth - 50f, RuneSize + 44f);

            // Artifact priority
            UiKit.Place(UiKit.Image("Divider", p, null, UiKit.Outline), UiKit.Top, 0f, -310f, CardWidth - 60f, 2f);
            UiKit.Place(UiKit.Label("Priority Title", p, "Приоритет артефактов", 20, UiKit.TextMuted), UiKit.Top, 0f, -316f, 500f, 28f);
            card.wheel = ArtifactWheel.Create(p, 288f, type => SetPriority(tier, type));
            UiKit.Place(card.wheel, UiKit.Top, 0f, -348f, 288f, 288f);
            return card;
        }

        private void ShowFloor(FloorData floor)
        {
            ArtifactType priority = PriorityOf(assigned[(int)floor.tier]);
            popup.Show(floor.displayName, UiKit.Of(floor.tier),
                flow => InfoPages.Floor(flow, floor, balance.ArtifactChances(floor.bonusArtifactType, priority), priority));
        }

        private void ShowCharacter(CharacterData character)
        {
            if (character == null) return;
            int tier = TierOf(character);
            popup.Show(character.displayName, character.color,
                flow => InfoPages.Character(flow, character, tier >= 0 ? (FloorTier?)tier : null));
        }
    }
}

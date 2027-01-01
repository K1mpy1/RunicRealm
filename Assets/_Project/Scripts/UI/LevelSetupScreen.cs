using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Preparation screen before a level (its own scene).
    /// - Top: a tile for every character of the game (locked ones too): portrait, name, stripe in the color of their floor.
    /// - Below: a card per floor (Low, Middle, High) with its character, talent, rune badges and the artifact priority.
    /// One floor card is active: a click on a tile puts that character there; one who stands on another floor swaps
    /// places with the current one. Everything else about a character or a floor is behind the "i" buttons.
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

        [Tooltip("Scene with the lobby, opened by the Lobby button")]
        [SerializeField] private string menuSceneName = "MainMenu";

        private const float RowWidth = 1782f, TileGap = 14f, TileHeight = 168f, CardWidth = 570f, CardHeight = 540f, RuneSize = 48f;

        private class Tile
        {
            public CharacterData character;
            public Image back, outline, rim, marker;
        }

        private class Card
        {
            public FloorData floor;
            public Image back, outline, portrait, rim, glyph;
            public Text characterName, buffText, talentName;
            public Button talent;
            public Image talentGlyph;
            public RectTransform runes;
            public ArtifactPicker artifacts;
        }

        private readonly FloorData[] byTier = new FloorData[LevelLoadout.FloorCount];
        private readonly CharacterData[] assigned = new CharacterData[LevelLoadout.FloorCount];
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
            // Coming back from the level: keep the previous choice
            if (LevelLoadout.IsSet)
            {
                for (int tier = 0; tier < assigned.Length; tier++)
                {
                    CharacterData character = LevelLoadout.Characters[tier];
                    if (character == null || !available.Contains(character)) continue;
                    assigned[tier] = character;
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
            SaveSystem.ChoosePriority(assigned[tier], type); // the same setting as in the lobby
            activeTier = tier;
            Refresh();
        }

        private ArtifactType PriorityOf(CharacterData character) =>
            character != null ? SaveSystem.PriorityOf(character) : ArtifactType.None;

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

        private void BackToLobby()
        {
            MainMenuScreen.OpenLobby = true;
            SceneManager.LoadScene(menuSceneName);
        }

        // ---------- Refresh ----------

        private void Refresh()
        {
            foreach (Tile tile in tiles) RefreshTile(tile);
            foreach (Card card in cards) RefreshCard(card);

            bool complete = IsComplete();
            startButton.interactable = complete;
            statusText.text = complete ? "" : Loc.T("Put a character on every floor", "Поставь персонажа на каждый этаж");
        }

        private void RefreshTile(Tile tile)
        {
            int tier = TierOf(tile.character);
            bool standing = tier >= 0, onActive = standing && tier == activeTier;
            Color floorColor = standing ? UiKit.Of((FloorTier)tier) : UiKit.Outline;
            tile.back.color = standing ? Color.Lerp(UiKit.PanelLight, floorColor, onActive ? 0.3f : 0.12f) : UiKit.PanelLight;
            tile.outline.color = floorColor;
            tile.marker.color = standing ? floorColor : Color.clear;
            tile.rim.color = RimColor(tile.character, activeTier);
        }

        private void RefreshCard(Card card)
        {
            FloorTier tier = card.floor.tier;
            CharacterData character = assigned[(int)tier];
            ArtifactType priority = PriorityOf(character);
            Color floorColor = UiKit.Of(tier);

            bool active = (int)tier == activeTier;
            card.outline.color = active ? floorColor : UiKit.Outline;
            card.back.color = active ? Color.Lerp(UiKit.Panel, floorColor, 0.1f) : UiKit.Panel;

            UiKit.Portrait(card.portrait, card.glyph, character);
            card.rim.color = RimColor(character, (int)tier);
            card.characterName.text = character != null ? character.Title : Loc.T("— none —", "— нет —");
            bool buffed = character != null && character.ClassBuffActiveOn(tier);
            card.buffText.text = character == null ? "" : buffed ? Loc.T("Class buff is active", "Баф класса действует") : Loc.T("No class buff", "Без бафа класса");
            card.buffText.color = buffed ? UiKit.Accent : UiKit.TextMuted;
            ShowRunes(card.runes, character);

            TalentData talent = TalentRoster.Of(character);
            card.talent.gameObject.SetActive(talent != null);
            card.talentName.text = talent != null ? talent.Title : "";
            if (talent != null)
            {
                card.talentGlyph.sprite = UiKit.Glyph(talent);
                card.talentGlyph.color = UiKit.Soft(talent.color);
            }
            card.artifacts.Show(priority, balance.ArtifactChances(card.floor.bonusArtifactType, priority));
        }

        /// <summary>Gold rim = the class buff works on this floor (the battle HUD shows it the same way).</summary>
        private static Color RimColor(CharacterData character, int tier) =>
            character != null && tier >= 0 && character.ClassBuffActiveOn((FloorTier)tier) ? UiKit.Accent : Color.clear;

        /// <summary>Badges of the starting rune and the character's own ones; names and texts are in the character's details.</summary>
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

            const float step = RuneSize + 18f;
            for (int i = 0; i < runes.Count; i++)
            {
                UiKit.Place(UiKit.Medallion("Rune", row, UiKit.Glyph(runes[i]), runes[i].color, RuneSize),
                    UiKit.Center, (i - (runes.Count - 1) / 2f) * step, 0f, RuneSize, RuneSize);
            }
        }

        // ---------- UI ----------

        private void BuildUi()
        {
            UiBackdrop.Create(transform, 1300f, 0.1f);

            UiKit.Place(UiKit.Button("Back", transform, Loc.T("Lobby", "Лобби"), 28, UiKit.PanelLight, BackToLobby, "left"),
                UiKit.TopLeft, 69f, -26f, 210f, 60f);
            LevelData level = LevelLoadout.Level;
            string levelName = level != null ? $"{LevelLoadout.LevelNumber}. {level.Title}" : "";
            UiKit.Place(UiKit.Label("Title", transform, levelName, 44, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -8f, 1100f, 60f);
            UiKit.Place(UiKit.Label("Hint", transform, Loc.T("Choose a floor, then a hero for it", "Выбери этаж, затем героя для него"), 22, UiKit.TextMuted),
                UiKit.Top, 0f, -68f, 1100f, 32f);

            BuildTiles();

            // One card per floor: Low, Middle, High from left to right
            for (int tier = 0; tier < LevelLoadout.FloorCount; tier++)
            {
                if (byTier[tier] != null) cards.Add(CreateCard(byTier[tier], (tier - 1) * (RowWidth - CardWidth) / 2f));
            }

            startButton = UiKit.Button("Start Button", transform, Loc.T("Start Level", "Начать уровень"), 38, UiKit.Primary, StartLevel, "play");
            UiKit.Place(startButton, UiKit.Bottom, 0f, 44f, 520f, 86f);

            statusText = UiKit.Label("Status", transform, "", 26, UiKit.Bad, TextAnchor.MiddleLeft);
            UiKit.Place(statusText, UiKit.Bottom, 580f, 57f, 560f, 60f);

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

        /// <summary>Portrait and name; the stripe at the bottom has the color of the floor the character stands on.</summary>
        private void CreateTile(CharacterData character, float x, float width)
        {
            bool open = available.Contains(character);
            Button button = UiKit.HeroTile(transform, character, open, width, TileHeight, () => Pick(character), out Image portrait);
            UiKit.Place(button, UiKit.Top, x, -112f, width, TileHeight);
            button.interactable = open;
            Transform p = button.transform;

            if (!open) return;

            UiKit.Place(UiKit.Button("Info Button", p, null, 22, UiKit.PanelLight, () => ShowCharacter(character), "info"),
                UiKit.TopRight, -8f, -8f, 38f, 38f);
            tiles.Add(new Tile
            {
                character = character,
                back = button.GetComponent<Image>(),
                outline = p.Find("Outline").GetComponent<Image>(),
                rim = UiKit.Stretch(UiKit.Image("Rim", portrait.transform, UiKit.OctagonOutline, Color.clear), -7f),
                marker = UiKit.Place(UiKit.Image("Floor", p, null, Color.clear), UiKit.Bottom, 0f, 0f, width, 6f),
            });
        }

        private Card CreateCard(FloorData floor, float x)
        {
            int tier = (int)floor.tier;
            var card = new Card { floor = floor };

            card.back = UiKit.PanelBox($"Card {floor.tier}", transform, UiKit.Panel, UiKit.Outline, raycast: true);
            UiKit.Place(card.back, UiKit.Top, x, -308f, CardWidth, CardHeight);
            Transform p = card.back.transform;
            card.outline = p.Find("Outline").GetComponent<Image>();
            // The whole card is clickable; its buttons take their own clicks first
            var select = card.back.gameObject.AddComponent<Button>();
            select.transition = Selectable.Transition.None;
            select.onClick.AddListener(() => SelectFloor(tier));

            // Floor: name and the button with its details
            UiKit.Place(UiKit.Label("Floor Name", p, floor.Title, 30, UiKit.Of(floor.tier), TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -14f, CardWidth - 160f, 46f);
            UiKit.Place(UiKit.Button("Floor Info", p, null, 24, UiKit.PanelLight, () => ShowFloor(floor), "info"),
                UiKit.TopRight, -18f, -16f, 42f, 42f);

            // Character: portrait, name, class buff and runes, one under another
            card.portrait = UiKit.Place(UiKit.Image("Portrait", p, UiKit.Octagon, Color.white), UiKit.Top, 0f, -80f, 124f, 124f);
            card.rim = UiKit.Stretch(UiKit.Image("Rim", card.portrait.transform, UiKit.OctagonOutline, Color.clear), -9f);
            card.glyph = UiKit.Place(UiKit.Image("Glyph", card.portrait.transform, null, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 70f, 70f);
            // Talent: to the right of the portrait, a click opens the choice
            Button talent = UiKit.Button("Talent", p, null, 24, UiKit.PanelLight, () => ChooseTalent(tier));
            UiKit.Place(talent, UiKit.Top, 172f, -96f, 76f, 76f);
            card.talent = talent;
            card.talentGlyph = UiKit.Place(UiKit.Image("Sign", talent.transform, null, Color.white), UiKit.Center, 0f, 0f, 46f, 46f);
            card.talentName = UiKit.Place(UiKit.Label("Talent Name", p, "", 19, UiKit.TextMuted), UiKit.Top, 172f, -178f, 210f, 28f);
            card.characterName = UiKit.Label("Character", p, "", 30, UiKit.TextMain, bold: true);
            UiKit.Place(card.characterName, UiKit.Top, 0f, -218f, CardWidth - 40f, 42f);
            card.buffText = UiKit.Label("Buff", p, "", 20, UiKit.TextMuted);
            UiKit.Place(card.buffText, UiKit.Top, 0f, -260f, CardWidth - 40f, 28f);
            card.runes = UiKit.Place(UiKit.Group("Runes", p), UiKit.Top, 0f, -304f, CardWidth - 50f, RuneSize);

            // Artifact priority
            card.artifacts = ArtifactPicker.Create(p, CardWidth - 60f, 126f, type => SetPriority(tier, type));
            UiKit.Place(card.artifacts, UiKit.Bottom, 0f, 26f, CardWidth - 60f, 126f);
            return card;
        }

        private void ShowFloor(FloorData floor)
        {
            ArtifactType priority = PriorityOf(assigned[(int)floor.tier]);
            popup.Show(floor.Title, UiKit.Of(floor.tier),
                flow => InfoPages.Floor(flow, floor, balance.ArtifactChances(floor.bonusArtifactType, priority), priority));
        }

        /// <summary>The choice is written to the save at once and stays with the character on the next levels.</summary>
        private void ChooseTalent(int tier)
        {
            CharacterData character = assigned[tier];
            if (character == null) return;
            activeTier = tier;
            Refresh();
            InfoPages.ChooseTalent(popup, character, Refresh);
        }

        private void ShowCharacter(CharacterData character)
        {
            if (character == null) return;
            int tier = TierOf(character);
            popup.Show(character.Title, character.color,
                flow => InfoPages.Character(flow, character, tier >= 0 ? (FloorTier?)tier : null));
        }
    }
}

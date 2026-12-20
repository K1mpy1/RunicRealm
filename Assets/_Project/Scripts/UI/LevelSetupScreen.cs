using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Preparation screen before a level (its own scene). One card per floor (Low, Middle, High):
    /// - the character standing there (◄ ► cycle through the unlocked characters; picking one that stands
    ///   on another floor swaps the two) and whether the class buff works here;
    /// - the character's artifact priority: a wheel with the drop chance of every type (ArtifactWheel).
    /// Details are in pop-up windows: the "i" button tells about the floor, "Подробнее" about the character.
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

        private class Card
        {
            public FloorData floor;
            public Image portrait, glyph;
            public Text characterName, buffText;
            public Button details;
            public ArtifactWheel wheel;
        }

        private readonly FloorData[] byTier = new FloorData[LevelLoadout.FloorCount];
        private readonly CharacterData[] assigned = new CharacterData[LevelLoadout.FloorCount];
        private readonly Dictionary<CharacterData, ArtifactType> priorities = new Dictionary<CharacterData, ArtifactType>();
        private readonly List<Card> cards = new List<Card>();
        private List<CharacterData> available = new List<CharacterData>();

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
            SaveSystem.Unlock(available); // the starting characters go into the save too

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
            foreach (Card card in cards)
            {
                FloorTier tier = card.floor.tier;
                CharacterData character = assigned[(int)tier];
                ArtifactType priority = PriorityOf(character);

                card.portrait.color = character != null ? character.color : UiKit.Outline;
                card.glyph.sprite = UiKit.Glyph(character != null ? UiKit.GlyphOf(character.characterClass) : "lock");
                card.characterName.text = character != null ? character.displayName : "— нет —";
                bool buffed = character != null && character.ClassBuffActiveOn(tier);
                card.buffText.text = character == null ? "" : buffed ? "Баф класса действует" : "Баф класса не действует";
                card.buffText.color = buffed ? UiKit.Good : UiKit.TextMuted;
                card.details.interactable = character != null;
                card.wheel.Show(priority, balance.ArtifactChances(card.floor.bonusArtifactType, priority));
            }

            bool complete = IsComplete();
            startButton.interactable = complete;
            statusText.text = complete ? "" : "Поставь персонажа на каждый этаж";
        }

        private void BuildUi()
        {
            UiBackdrop.Create(transform, 1300f, 0.1f);

            UiKit.Place(UiKit.Button("Back", transform, "Меню", 28, UiKit.PanelLight, () => SceneManager.LoadScene(menuSceneName), "left"),
                UiKit.TopLeft, 50f, -32f, 210f, 66f);
            UiKit.Place(UiKit.Label("Title", transform, "Подготовка к уровню", 52, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -26f, 1100f, 78f);

            // One card per floor: Low, Middle, High from left to right
            const float cardWidth = 570f, step = 606f;
            for (int tier = 0; tier < LevelLoadout.FloorCount; tier++)
            {
                if (byTier[tier] != null) cards.Add(CreateCard(byTier[tier], (tier - 1) * step, cardWidth));
            }

            startButton = UiKit.Button("Start Button", transform, "Начать уровень", 40, UiKit.Primary, StartLevel, "play");
            UiKit.Place(startButton, UiKit.Bottom, 0f, 30f, 520f, 92f);

            statusText = UiKit.Label("Status", transform, "", 26, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleLeft);
            UiKit.Place(statusText, UiKit.Bottom, 580f, 46f, 560f, 60f);

            popup = UiPopup.Create(transform); // last: above everything
        }

        private Card CreateCard(FloorData floor, float x, float width)
        {
            int tier = (int)floor.tier;
            Color color = UiKit.Of(floor.tier);
            var card = new Card { floor = floor };

            Image panel = UiKit.PanelBox($"Card {floor.tier}", transform, UiKit.Panel, Color.Lerp(UiKit.Outline, color, 0.35f));
            UiKit.Place(panel, UiKit.Top, x, -122f, width, 810f);
            Transform p = panel.transform;

            // Floor: name and the button with its details
            UiKit.Place(UiKit.Label("Floor Name", p, floor.displayName, 34, color, TextAnchor.MiddleLeft, bold: true),
                UiKit.TopLeft, 30f, -20f, 420f, 52f);
            UiKit.Place(UiKit.Image("Floor Line", p, null, new Color(color.r, color.g, color.b, 0.6f)), UiKit.TopLeft, 30f, -76f, 90f, 4f);
            UiKit.Place(UiKit.Button("Floor Info", p, null, 28, UiKit.PanelLight, () => ShowFloor(floor), "info"),
                UiKit.TopRight, -24f, -20f, 52f, 52f);

            // Character: ◄ portrait ►, name, class buff, details
            UiKit.Place(UiKit.Button("Prev", p, null, 34, UiKit.PanelLight, () => Cycle(tier, -1), "left"), UiKit.Top, -180f, -134f, 64f, 64f);
            UiKit.Place(UiKit.Button("Next", p, null, 34, UiKit.PanelLight, () => Cycle(tier, 1), "right"), UiKit.Top, 180f, -134f, 64f, 64f);
            UiKit.Place(UiKit.Image("Portrait Ring", p, UiKit.OctagonOutline, new Color(color.r, color.g, color.b, 0.8f)), UiKit.Top, 0f, -88f, 156f, 156f);
            card.portrait = UiKit.Place(UiKit.Image("Portrait", p, UiKit.Octagon, Color.white), UiKit.Top, 0f, -100f, 132f, 132f);
            card.glyph = UiKit.Image("Glyph", card.portrait.transform, UiKit.Glyph("general"), UiKit.GlyphDark);
            UiKit.Place(card.glyph, UiKit.Center, 0f, 0f, 72f, 72f);
            card.characterName = UiKit.Label("Character", p, "", 32, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true);
            UiKit.Place(card.characterName, UiKit.Top, 0f, -252f, 500f, 44f);
            card.buffText = UiKit.Place(UiKit.Label("Buff", p, "", 21, UiKit.TextMuted), UiKit.Top, 0f, -296f, 500f, 30f);
            card.details = UiKit.Button("Character Info", p, "Подробнее", 22, UiKit.PanelLight, () => ShowCharacter(tier));
            UiKit.Place(card.details, UiKit.Top, 0f, -336f, 220f, 46f);

            // Artifact priority
            UiKit.Place(UiKit.Image("Divider", p, null, UiKit.Outline), UiKit.Top, 0f, -402f, width - 60f, 2f);
            UiKit.Place(UiKit.Label("Priority Title", p, "Приоритет артефактов", 22, UiKit.TextMuted), UiKit.Top, 0f, -412f, 500f, 32f);
            card.wheel = ArtifactWheel.Create(p, 336f, type => SetPriority(tier, type));
            UiKit.Place(card.wheel, UiKit.Top, 0f, -458f, 336f, 336f);
            return card;
        }

        private void ShowFloor(FloorData floor)
        {
            ArtifactType priority = PriorityOf(assigned[(int)floor.tier]);
            popup.Show(floor.displayName, UiKit.Of(floor.tier),
                flow => InfoPages.Floor(flow, floor, balance.ArtifactChances(floor.bonusArtifactType, priority), priority));
        }

        private void ShowCharacter(int tier)
        {
            CharacterData character = assigned[tier];
            if (character != null)
                popup.Show(character.displayName, character.color, flow => InfoPages.Character(flow, character, (FloorTier)tier));
        }
    }
}

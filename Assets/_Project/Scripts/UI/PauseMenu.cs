using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Pause: Esc or the corner button freezes the game and shows the runes and charms taken so far
    /// and the active character's artifacts, with what they give. "Resume" (or Esc again) continues,
    /// "To Lobby" leaves the level (asks once more, because the progress of the level is lost).
    /// Does nothing while another screen already owns the game (rune/charm choice, defeat):
    /// those freeze time themselves, so timeScale 0 means "busy".
    /// Fills the panel with its UI in code.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private RuneSystem runes;
        [SerializeField] private CharmSystem charms;

        [Tooltip("Full-screen panel that is hidden until the game is paused")]
        [SerializeField] private GameObject panel;

        [SerializeField] private Button pauseButton;

        [Tooltip("Scene with the lobby, opened by the To Lobby button")]
        [SerializeField] private string menuSceneName = "MainMenu";

        private const float ListWidth = 840f, ListHeight = 740f, Padding = 34f;

        private RectTransform runesList, charmsList;
        private Text menuLabel;
        private UltraRuneSystem ultraRunes;
        private bool isPaused;
        private bool leaveAsked;

        private void Awake()
        {
            if (panel != null)
            {
                BuildPanel();
                panel.SetActive(false);
            }
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(Pause);
                BuildPauseButton();
            }
            if (runes != null) ultraRunes = runes.GetComponent<UltraRuneSystem>(); // on the same Level object
            LoadoutStrip.Create(transform, runes, charms);
        }

        private void OnDestroy()
        {
            if (isPaused) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (isPaused) Resume();
            else Pause();
        }

        /// <summary>A small octagon with two strokes in the corner.</summary>
        private void BuildPauseButton()
        {
            var back = pauseButton.GetComponent<Image>();
            const float size = 56f;
            back.sprite = SpriteFactory.AtSize(UiKit.Octagon, Mathf.RoundToInt(size / PixelImage.PixelUnits)); // the image of the scene is not a PixelImage
            back.type = Image.Type.Simple;
            back.color = VfxSprites.WithAlpha(UiKit.PanelLight, 1f);
            UiKit.Place(pauseButton, UiKit.TopRight, -28f, -24f, size, size);

            UiKit.Clear(pauseButton.transform); // the text label of the scene
            UiKit.Stretch(UiKit.Image("Rim", pauseButton.transform, UiKit.OctagonOutline, UiKit.Outline));
            foreach (float x in new[] { -6f, 6f })
                UiKit.Place(UiKit.Image("Stroke", pauseButton.transform, null, UiKit.TextMain), UiKit.Center, x, 0f, 4f, 20f);
        }

        private void BuildPanel()
        {
            Transform root = panel.transform;
            UiKit.Clear(root); // whatever an older scene still has there
            panel.GetComponent<Image>().color = VfxSprites.WithAlpha(UiKit.Background, 0.97f);

            UiKit.Place(UiKit.Label("Title", root, Loc.T("Paused", "Пауза"), 60, UiKit.Accent, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -34f, 800f, 80f);
            runesList = CreateList("Runes", -(ListWidth + 40f) / 2f);
            charmsList = CreateList("Charms", (ListWidth + 40f) / 2f);

            UiKit.Place(UiKit.Button("Resume", root, Loc.T("Resume", "Продолжить"), 34, UiKit.Primary, Resume, "play"), UiKit.Bottom, -260f, 50f, 480f, 88f);
            Button menu = UiKit.Button("To Lobby", root, Loc.T("To Lobby", "В лобби"), 34, UiKit.PanelLight, LeaveToLobby, "left");
            UiKit.Place(menu, UiKit.Bottom, 260f, 50f, 480f, 88f);
            menuLabel = menu.GetComponentInChildren<Text>();
        }

        private RectTransform CreateList(string listName, float x)
        {
            Image box = UiKit.PanelBox(listName, panel.transform, UiKit.Panel, UiKit.Outline);
            UiKit.Place(box, UiKit.Top, x, -136f, ListWidth, ListHeight);
            return UiKit.Scroll(box.transform, Padding);
        }

        private void Pause()
        {
            if (isPaused || Time.timeScale <= 0f) return;

            isPaused = true;
            Time.timeScale = 0f;
            AskToLeave(false);
            panel.SetActive(true);
            ShowRunes();
            ShowCharms();
        }

        private void Resume()
        {
            if (!isPaused) return;

            isPaused = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void LeaveToLobby()
        {
            if (!leaveAsked)
            {
                AskToLeave(true);
                return;
            }
            isPaused = false;
            Time.timeScale = 1f; // global, it would stay 0 in the menu
            MainMenuScreen.OpenLobby = true;
            SceneManager.LoadScene(menuSceneName);
        }

        private void AskToLeave(bool asked)
        {
            leaveAsked = asked;
            menuLabel.text = asked ? Loc.T("Leave for sure?\n<size=20>The progress of the level will be lost</size>", "Точно выйти?\n<size=20>Прогресс уровня пропадёт</size>") : Loc.T("To Lobby", "В лобби");
        }

        // ---------- Lists ----------

        private void ShowRunes()
        {
            var flow = new UiFlow(runesList, ListWidth - Padding * 2f);
            flow.Heading(Loc.T("Runes", "Руны"));
            if (runes == null || runes.Runes.Count == 0) flow.Paragraph(Loc.T("Nothing yet", "Пока нет"), UiKit.TextMuted);
            else
            {
                foreach (RuneBehaviour rune in runes.Runes)
                {
                    string level = rune.Data is UltraRuneData ? Loc.T("ultra rune", "ультраруна") : rune.Level >= rune.Data.MaxLevel ? Loc.T("max level", "макс. уровень") : Loc.T($"level {rune.Level}", $"уровень {rune.Level}");
                    // Numbers right now, with charms and the character's stats already applied
                    flow.Entry(UiKit.Glyph(rune.Data), rune.Data.color, rune.Data.Title, level,
                        $"{rune.Data.Summary}\n<color={UiKit.Hex(UiKit.TextMuted)}>{RuneTexts.Stats(rune.Data, rune.CurrentStats)}</color>");
                }
            }
            ShowUltraRunes(flow);
        }

        /// <summary>Slots of the level and the recipes the player already knows, with the runes collected so far.</summary>
        private void ShowUltraRunes(UiFlow flow)
        {
            if (ultraRunes == null || !ultraRunes.enabled) return;
            flow.Heading(Loc.T($"Ultra Runes · {ultraRunes.Created} of {ultraRunes.MaxSlots} created", $"Ультраруны · создано {ultraRunes.Created} из {ultraRunes.MaxSlots}"));
            int next = ultraRunes.NextSlotWaves;
            if (ultraRunes.OpenSlots > ultraRunes.Created)
                flow.Paragraph(Loc.T("There is a free place: complete a recipe and an altar will appear on the floor.", "Место свободно: собери рецепт, и на этаже появится алтарь."), UiKit.Good);
            else if (next > 0)
                flow.Paragraph(Loc.T($"The next place opens after {next} waves on all floors, completed: {ultraRunes.WavesCompleted}.", $"Следующее место откроется после {next} волн на всех этажах, пройдено {ultraRunes.WavesCompleted}."), UiKit.TextMuted);

            foreach (UltraRuneData ultra in ultraRunes.All)
            {
                if (SaveSystem.IsDiscovered(ultra) && runes.GetLevel(ultra) == 0)
                    flow.Entry(UiKit.Glyph(ultra), ultra.color, ultra.Title, Loc.T("recipe", "рецепт"), RuneTexts.Recipe(ultra, runes));
            }
        }

        private void ShowCharms()
        {
            var flow = new UiFlow(charmsList, ListWidth - Padding * 2f);
            flow.Heading(Loc.T("Charms", "Чары"));
            bool any = false;
            if (charms != null)
            {
                foreach (var taken in charms.Taken)
                {
                    any = true;
                    CharmType type = taken.Key.type;
                    flow.Entry(UiKit.Glyph(type), UiKit.Of(type), taken.Key.Title, $"×{taken.Value}", DescribeCharm(type));
                }
            }
            if (!any) flow.Paragraph(Loc.T("Nothing yet", "Пока нет"), UiKit.TextMuted);
            ShowArtifacts(flow);
        }

        /// <summary>Artifacts belong to one character, so only the active one's are listed (summed per stat).</summary>
        private void ShowArtifacts(UiFlow flow)
        {
            PlayerController character = runes != null ? runes.ActiveCharacter : null;
            if (character == null || !character.TryGetComponent(out CharacterArtifacts artifacts)) return;

            string owner = character.Data != null ? character.Data.Title : "";
            flow.Heading(Loc.T($"Artifacts · {owner}, collected: {artifacts.Collected.Count}", $"Артефакты · {owner}, собрано: {artifacts.Collected.Count}"));
            if (artifacts.Collected.Count == 0) flow.Paragraph(Loc.T("Nothing yet", "Пока нет"), UiKit.TextMuted);
            foreach (StatModifier bonus in artifacts.Totals()) flow.Paragraph(bonus.ToString());
        }

        /// <summary>What all taken charms of this type give in total.</summary>
        private string DescribeCharm(CharmType type)
        {
            float bonus = charms.TotalBonus(type);
            switch (type)
            {
                case CharmType.Damage: return Loc.T($"Damage of all runes +{bonus * 100f:0}%", $"Урон всех рун +{bonus * 100f:0}%");
                case CharmType.Radius: return Loc.T($"Radius of all runes +{bonus * 100f:0}%", $"Радиус всех рун +{bonus * 100f:0}%");
                case CharmType.Range: return Loc.T($"Range of all runes +{bonus * 100f:0}%", $"Дальность всех рун +{bonus * 100f:0}%");
                case CharmType.Cooldown: return Loc.T($"Cooldown of all runes −{(1f - charms.CooldownMultiplier) * 100f:0}%", $"Перезарядка всех рун −{(1f - charms.CooldownMultiplier) * 100f:0}%");
                case CharmType.CharmXp: return Loc.T($"Charm XP +{bonus * 100f:0}%", $"Опыт чар +{bonus * 100f:0}%");
                case CharmType.Projectiles: return Loc.T($"Projectiles, bolts and satellites of runes +{bonus:0}", $"Снаряды, молнии и спутники рун +{bonus:0}");
                case CharmType.Lifesteal: return Loc.T($"Healing from rune damage +{bonus * 100f:0.#}%", $"Лечение от урона рун +{bonus * 100f:0.#}%");
                default: return string.Empty;
            }
        }
    }
}

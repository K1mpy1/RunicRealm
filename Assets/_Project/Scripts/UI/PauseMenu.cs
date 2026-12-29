using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Pause: Esc or the corner button freezes the game and shows the runes and charms taken so far
    /// and the active character's artifacts, with what they give. "Resume" (or Esc again) continues,
    /// "Main menu" leaves the level (asks once more, because the progress of the level is lost).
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

        [Tooltip("Scene opened by the Main menu button")]
        [SerializeField] private string menuSceneName = "MainMenu";

        private const float ListWidth = 840f, ListHeight = 740f, Padding = 34f;

        private RectTransform runesList, charmsList;
        private Text menuLabel;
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
            back.sprite = UiKit.Octagon;
            back.type = Image.Type.Simple;
            back.color = VfxSprites.WithAlpha(UiKit.Background, 0.75f);
            UiKit.Place(pauseButton, UiKit.TopRight, -28f, -24f, 56f, 56f);

            UiKit.Clear(pauseButton.transform); // the text label of the scene
            UiKit.Stretch(UiKit.Image("Rim", pauseButton.transform, UiKit.OctagonOutline, UiKit.Outline));
            foreach (float x in new[] { -6f, 6f })
                UiKit.Place(UiKit.Image("Stroke", pauseButton.transform, null, UiKit.TextMain), UiKit.Center, x, 0f, 5f, 20f);
        }

        private void BuildPanel()
        {
            Transform root = panel.transform;
            UiKit.Clear(root); // whatever an older scene still has there
            panel.GetComponent<Image>().color = VfxSprites.WithAlpha(UiKit.Background, 0.97f);

            UiKit.Place(UiKit.Label("Title", root, "Пауза", 60, UiKit.Accent, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -34f, 800f, 80f);
            runesList = CreateList("Runes", -(ListWidth + 40f) / 2f);
            charmsList = CreateList("Charms", (ListWidth + 40f) / 2f);

            UiKit.Place(UiKit.Button("Resume", root, "Продолжить", 34, UiKit.Primary, Resume, "play"), UiKit.Bottom, -260f, 50f, 480f, 88f);
            Button menu = UiKit.Button("Main Menu", root, "Главное меню", 34, UiKit.PanelLight, LeaveToMenu, "left");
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

        private void LeaveToMenu()
        {
            if (!leaveAsked)
            {
                AskToLeave(true);
                return;
            }
            isPaused = false;
            Time.timeScale = 1f; // global, it would stay 0 in the menu
            SceneManager.LoadScene(menuSceneName);
        }

        private void AskToLeave(bool asked)
        {
            leaveAsked = asked;
            menuLabel.text = asked ? "Точно выйти?\n<size=20>Прогресс уровня пропадёт</size>" : "Главное меню";
        }

        // ---------- Lists ----------

        private void ShowRunes()
        {
            var flow = new UiFlow(runesList, ListWidth - Padding * 2f);
            flow.Heading("Руны");
            if (runes == null || runes.Runes.Count == 0)
            {
                flow.Paragraph("Пока нет", UiKit.TextMuted);
                return;
            }

            foreach (RuneBehaviour rune in runes.Runes)
            {
                string level = rune.Level >= rune.Data.MaxLevel ? "макс. уровень" : $"уровень {rune.Level}";
                // Numbers right now, with charms and the character's stats already applied
                flow.Entry(UiKit.Glyph(rune.Data), rune.Data.color, rune.Data.displayName, level,
                    $"{rune.Data.description}\n<color={UiKit.Hex(UiKit.TextMuted)}>{RuneTexts.Stats(rune.Data, rune.CurrentStats)}</color>");
            }
        }

        private void ShowCharms()
        {
            var flow = new UiFlow(charmsList, ListWidth - Padding * 2f);
            flow.Heading("Чары");
            bool any = false;
            if (charms != null)
            {
                foreach (var taken in charms.Taken)
                {
                    any = true;
                    CharmType type = taken.Key.type;
                    flow.Entry(UiKit.Glyph(type), UiKit.Of(type), taken.Key.displayName, $"×{taken.Value}", DescribeCharm(type));
                }
            }
            if (!any) flow.Paragraph("Пока нет", UiKit.TextMuted);
            ShowArtifacts(flow);
        }

        /// <summary>Artifacts belong to one character, so only the active one's are listed (summed per stat).</summary>
        private void ShowArtifacts(UiFlow flow)
        {
            PlayerController character = runes != null ? runes.ActiveCharacter : null;
            if (character == null || !character.TryGetComponent(out CharacterArtifacts artifacts)) return;

            string owner = character.Data != null ? character.Data.displayName : "";
            flow.Heading($"Артефакты · {owner}, собрано: {artifacts.Collected.Count}");
            if (artifacts.Collected.Count == 0) flow.Paragraph("Пока нет", UiKit.TextMuted);
            foreach (StatModifier bonus in artifacts.Totals()) flow.Paragraph(bonus.ToString());
        }

        /// <summary>What all taken charms of this type give in total.</summary>
        private string DescribeCharm(CharmType type)
        {
            float bonus = charms.TotalBonus(type);
            switch (type)
            {
                case CharmType.Damage: return $"Урон всех рун +{bonus * 100f:0}%";
                case CharmType.Radius: return $"Радиус всех рун +{bonus * 100f:0}%";
                case CharmType.Range: return $"Дальность всех рун +{bonus * 100f:0}%";
                case CharmType.Cooldown: return $"Перезарядка всех рун −{(1f - charms.CooldownMultiplier) * 100f:0}%";
                case CharmType.CharmXp: return $"Опыт чар +{bonus * 100f:0}%";
                case CharmType.Projectiles: return $"Снаряды, молнии и спутники рун +{bonus:0}";
                case CharmType.Lifesteal: return $"Лечение от урона рун +{bonus * 100f:0.#}%";
                default: return string.Empty;
            }
        }
    }
}

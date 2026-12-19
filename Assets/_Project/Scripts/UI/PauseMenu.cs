using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Pause: Esc or the corner button freezes the game and shows the runes and charms taken so far,
    /// with what they give. "Resume" (or Esc again) continues.
    /// Does nothing while another screen already owns the game (rune/charm choice, defeat):
    /// those freeze time themselves, so timeScale 0 means "busy".
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private RuneSystem runes;
        [SerializeField] private CharmSystem charms;

        [Tooltip("Panel that is hidden until the game is paused")]
        [SerializeField] private GameObject panel;

        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Text runesText;
        [SerializeField] private Text charmsText;

        private readonly StringBuilder builder = new StringBuilder();
        private bool isPaused;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (pauseButton != null) pauseButton.onClick.AddListener(Pause);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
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

        private void Pause()
        {
            if (isPaused || Time.timeScale <= 0f) return;

            isPaused = true;
            Time.timeScale = 0f;
            Refresh();
            panel.SetActive(true);
        }

        private void Resume()
        {
            if (!isPaused) return;

            isPaused = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void Refresh()
        {
            runesText.text = BuildRunes();
            charmsText.text = BuildCharms();
        }

        private string BuildRunes()
        {
            builder.Clear();
            builder.AppendLine("<b>Руны</b>\n");

            if (runes == null || runes.Runes.Count == 0) return builder.Append("Пока нет").ToString();

            foreach (RuneBehaviour rune in runes.Runes)
            {
                string level = rune.Level >= rune.Data.MaxLevel ? "макс. уровень" : $"уровень {rune.Level}";
                builder.AppendLine($"<b>{rune.Data.displayName}</b>  ({level})");
                if (!string.IsNullOrEmpty(rune.Data.description)) builder.AppendLine(rune.Data.description);
                builder.AppendLine(DescribeStats(rune));
                builder.AppendLine();
            }
            return builder.ToString();
        }

        /// <summary>Numbers of the rune right now, with charms already applied.</summary>
        private static string DescribeStats(RuneBehaviour rune)
        {
            RuneLevelStats s = rune.CurrentStats;
            var parts = new System.Collections.Generic.List<string>();

            if (s.damage > 0f) parts.Add($"урон {s.damage:0.#}");
            if (s.cooldown > 0f)
                parts.Add(rune.Data.Mode == RuneMode.Aura ? $"тик {s.cooldown:0.##} с" : $"перезарядка {s.cooldown:0.##} с");
            if (s.radius > 0f) parts.Add($"радиус {s.radius:0.#}");
            if (s.range > 0f) parts.Add($"дальность {s.range:0.#}");
            if (s.projectileCount > 1) parts.Add($"целей/снарядов {s.projectileCount}");

            return string.Join(", ", parts);
        }

        private string BuildCharms()
        {
            builder.Clear();
            builder.AppendLine("<b>Чары</b>\n");

            bool any = false;
            if (charms != null)
            {
                foreach (var entry in charms.Taken)
                {
                    any = true;
                    CharmData charm = entry.Key;
                    builder.AppendLine($"<b>{charm.displayName}</b> ×{entry.Value}");
                    builder.AppendLine(DescribeCharm(charm.type));
                    builder.AppendLine();
                }
            }
            if (!any) builder.Append("Пока нет");
            return builder.ToString();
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
                default: return string.Empty;
            }
        }
    }
}

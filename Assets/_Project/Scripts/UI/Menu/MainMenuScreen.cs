using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// First screen of the game: Play (opens the preparation screen), Characters and Bestiary.
    /// Characters and Bestiary are pages with a list on the left and details on the right.
    /// Builds its UI in code; put it on a Canvas (CanvasScaler 1920×1080).
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private CharacterRoster roster;

        [Tooltip("Floors whose mobs are shown in the bestiary, in tab order")]
        [SerializeField] private FloorData[] floors;

        [SerializeField] private BalanceConfig balance;

        [Tooltip("Runes shown in the bestiary")]
        [SerializeField] private RunePool runePool;

        [SerializeField] private string gameTitle = "Runic Realm";

        [Tooltip("Scene opened by Play (the preparation screen)")]
        [SerializeField] private string playSceneName = "LevelSetup";

        private const float ListWidth = 520f, PageHeight = 800f, DetailsWidth = 1080f, RowHeight = 92f, Gap = 40f;

        private RectTransform home, page, tabs, list, details;
        private Text pageTitle, detailsTitle, detailsSubtitle;
        private Image portrait, portraitGlyph;
        private readonly List<Image> listRows = new List<Image>();

        private void Start()
        {
            Time.timeScale = 1f;
            if (roster == null || floors == null || balance == null)
            {
                Debug.LogError("MainMenuScreen: roster, floors or BalanceConfig is not assigned", this);
                return;
            }

            UiBackdrop.Create(transform, 1000f, 0.2f);
            BuildHome();
            BuildPage();
            ShowHome();
        }

        private void Update()
        {
            if (page != null && page.gameObject.activeSelf && Keyboard.current != null
                && Keyboard.current.escapeKey.wasPressedThisFrame) ShowHome();
        }

        // ---------- Home ----------

        private void BuildHome()
        {
            home = UiKit.Stretch(UiKit.Group("Home", transform));

            Text title = UiKit.Label("Title", home, gameTitle.ToUpper(), 96, UiKit.Accent, TextAnchor.MiddleCenter, bold: true);
            UiKit.Place(title, UiKit.Center, 0f, 270f, 1500f, 120f);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(0f, -5f);

            UiKit.Place(UiKit.Image("Line Left", home, null, UiKit.Outline), UiKit.Center, -170f, 185f, 240f, 2f);
            UiKit.Place(UiKit.Image("Line Right", home, null, UiKit.Outline), UiKit.Center, 170f, 185f, 240f, 2f);
            UiKit.Place(UiKit.Image("Line Rune", home, UiKit.Glyph("efficiency"), UiKit.Accent), UiKit.Center, 0f, 185f, 40f, 40f);

            UiKit.Place(UiKit.Button("Play", home, Loc.T("Play", "Играть"), 44, UiKit.Primary, () => SceneManager.LoadScene(playSceneName), "play"),
                UiKit.Center, 0f, 60f, 500f, 108f);
            UiKit.Place(UiKit.Button("Characters", home, Loc.T("Characters", "Персонажи"), 36, UiKit.PanelLight, ShowCharacters, "heroes"),
                UiKit.Center, 0f, -72f, 500f, 92f);
            UiKit.Place(UiKit.Button("Bestiary", home, Loc.T("Bestiary", "Бестиарий"), 36, UiKit.PanelLight, () => ShowBestiary(0), "beasts"),
                UiKit.Center, 0f, -188f, 500f, 92f);

            // The name of the language is always written in that language
            UiKit.Place(UiKit.Button("Language", home, Loc.T("Language: English", "Язык: русский"), 26, UiKit.PanelLight, SwitchLanguage),
                UiKit.Center, 0f, -296f, 340f, 66f);
        }

        private static void SwitchLanguage()
        {
            Loc.Set(Loc.Current == Language.English ? Language.Russian : Language.English);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // the menu builds its texts once
        }

        private void ShowHome()
        {
            home.gameObject.SetActive(true);
            page.gameObject.SetActive(false);
        }

        // ---------- Page: list + details ----------

        private void BuildPage()
        {
            page = UiKit.Stretch(UiKit.Group("Page", transform));
            UiKit.Place(UiKit.Button("Back", page, Loc.T("Back", "Назад"), 28, UiKit.PanelLight, ShowHome, "left"), UiKit.TopLeft, 60f, -40f, 220f, 70f);
            pageTitle = UiKit.Label("Page Title", page, "", 54, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true);
            UiKit.Place(pageTitle, UiKit.Top, 0f, -36f, 900f, 78f);
            tabs = UiKit.Place(UiKit.Group("Tabs", page), UiKit.Top, 0f, -128f, 1640f, 64f);

            Image listPanel = UiKit.PanelBox("List", page, UiKit.Panel, UiKit.Outline);
            UiKit.Place(listPanel, UiKit.Bottom, -(DetailsWidth + Gap) / 2f, 50f, ListWidth, PageHeight);
            list = UiKit.Scroll(listPanel.transform, 20f);

            Image detailsPanel = UiKit.PanelBox("Details", page, UiKit.Panel, UiKit.Outline);
            UiKit.Place(detailsPanel, UiKit.Bottom, (ListWidth + Gap) / 2f, 50f, DetailsWidth, PageHeight);
            portrait = UiKit.Image("Portrait", detailsPanel.transform, UiKit.Octagon, Color.white);
            UiKit.Place(portrait, UiKit.TopLeft, 44f, -36f, 120f, 120f);
            portraitGlyph = UiKit.Image("Glyph", portrait.transform, UiKit.Glyph("general"), UiKit.GlyphDark);
            UiKit.Place(portraitGlyph, UiKit.Center, 0f, 0f, 66f, 66f);
            detailsTitle = UiKit.Label("Name", detailsPanel.transform, "", 44, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true);
            UiKit.Place(detailsTitle, UiKit.TopLeft, 196f, -40f, DetailsWidth - 240f, 64f);
            detailsSubtitle = UiKit.Label("Subtitle", detailsPanel.transform, "", 26, UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(detailsSubtitle, UiKit.TopLeft, 196f, -104f, DetailsWidth - 240f, 40f);

            RectTransform body = UiKit.Stretch(UiKit.Group("Body", detailsPanel.transform));
            body.offsetMin = new Vector2(44f, 30f);
            body.offsetMax = new Vector2(-44f, -180f);
            details = UiKit.Scroll(body, 0f);
        }

        private void OpenPage(string title)
        {
            home.gameObject.SetActive(false);
            page.gameObject.SetActive(true);
            pageTitle.text = title;
            UiKit.Clear(tabs);
            UiKit.Clear(list);
            list.anchoredPosition = Vector2.zero;
            listRows.Clear();
        }

        /// <summary>One line of the list: a colored octagon with an optional glyph, a name and a small caption.</summary>
        private void AddRow(string title, string caption, Color color, float iconSize, Sprite glyph, Action onClick)
        {
            int index = listRows.Count;
            Button row = UiKit.Button("Row " + title, list, null, 28, UiKit.PanelLight, () => { Highlight(index); onClick(); });
            UiKit.Place(row, UiKit.Top, 0f, -6f - index * RowHeight, ListWidth - 56f, RowHeight - 12f);
            listRows.Add(row.GetComponent<Image>());

            const float iconColumn = 88f;
            Image icon = UiKit.Image("Icon", row.transform, UiKit.Octagon, UiKit.Soft(color));
            UiKit.Place(icon, UiKit.Left, (iconColumn - iconSize) / 2f, 0f, iconSize, iconSize);
            if (glyph != null)
                UiKit.Place(UiKit.Image("Glyph", icon.transform, glyph, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 34f, 34f);

            UiKit.Place(UiKit.Label("Name", row.transform, title, 25, UiKit.TextMain, TextAnchor.MiddleLeft),
                UiKit.TopLeft, iconColumn, -8f, ListWidth - 160f, 36f);
            UiKit.Place(UiKit.Label("Caption", row.transform, caption, 19, UiKit.TextMuted, TextAnchor.MiddleLeft),
                UiKit.TopLeft, iconColumn, -44f, ListWidth - 160f, 26f);
            list.sizeDelta = new Vector2(0f, listRows.Count * RowHeight + 6f);
        }

        private void Highlight(int index)
        {
            for (int i = 0; i < listRows.Count; i++) listRows[i].color = i == index ? UiKit.Primary : UiKit.PanelLight;
        }

        /// <param name="picture">Drawn picture; null = the glyph on an octagon.</param>
        private UiFlow ShowDetails(string title, string subtitle, Color color, Sprite glyph, Sprite picture = null)
        {
            detailsTitle.text = title;
            detailsSubtitle.text = subtitle;
            portrait.sprite = picture != null ? picture : UiKit.Octagon;
            portrait.preserveAspect = true;
            portrait.color = picture != null ? Color.white : UiKit.Soft(color);
            portraitGlyph.enabled = glyph != null && picture == null;
            if (glyph != null) portraitGlyph.sprite = glyph;
            return new UiFlow(details, DetailsWidth - 88f);
        }

        // ---------- Characters ----------

        private void ShowCharacters()
        {
            OpenPage(Loc.T("Characters", "Персонажи"));
            List<CharacterData> unlocked = roster.Unlocked();
            Action first = null;
            foreach (CharacterRoster.Entry entry in roster.characters)
            {
                CharacterData character = entry.character;
                if (character == null) continue;

                bool open = unlocked.Contains(character);
                Action show = () => ShowCharacter(character, open);
                AddRow(open ? character.Title : "???", open ? StatNames.Of(character.characterClass) : Loc.T("Not unlocked yet", "Ещё не открыт"),
                    open ? character.color : UiKit.Outline, 58f, open ? UiKit.Glyph(character) : UiKit.Glyph("lock"), show);
                first ??= show;
            }
            Highlight(0);
            first?.Invoke();
        }

        private void ShowCharacter(CharacterData character, bool open)
        {
            if (!open)
            {
                ShowDetails("???", Loc.T("This character is not unlocked yet", "Этот персонаж ещё не открыт"), UiKit.Outline, UiKit.Glyph("lock"));
                return;
            }
            UiFlow flow = ShowDetails(character.Title, StatNames.Of(character.characterClass), character.color,
                UiKit.Glyph(character), character.portrait != null ? character.portrait : character.sprite);
            InfoPages.Character(flow, character, null);
        }

        // ---------- Bestiary ----------

        /// <summary>Tabs of the bestiary: one per floor with its mobs, then the runes and the ultra runes.</summary>
        private void OpenBestiary(int tabIndex)
        {
            OpenPage(Loc.T("Bestiary", "Бестиарий"));
            for (int i = 0; i < floors.Length; i++)
            {
                int index = i;
                AddTab(i, tabIndex, floors[i].Title, UiKit.Of(floors[i].tier), () => ShowBestiary(index));
            }
            AddTab(floors.Length, tabIndex, Loc.T("Runes", "Руны"), UiKit.Accent, ShowRunes);
            AddTab(floors.Length + 1, tabIndex, Loc.T("Ultra Runes", "Ультраруны"), UltraAltar.Color, ShowUltraRunes);
        }

        private void AddTab(int index, int selected, string title, Color color, UnityEngine.Events.UnityAction onClick)
        {
            const float tabWidth = 320f, step = 340f;
            Button tab = UiKit.Button("Tab " + title, tabs, title, 26,
                index == selected ? Color.Lerp(color, Color.black, 0.5f) : UiKit.PanelLight, onClick);
            UiKit.Place(tab, UiKit.Center, (index - (floors.Length + 1) / 2f) * step, 0f, tabWidth, 60f);
        }

        private void ShowRunes()
        {
            OpenBestiary(floors.Length);
            if (runePool == null)
            {
                Debug.LogError("MainMenuScreen: Rune Pool is not assigned, the bestiary has no runes to show", this);
                return;
            }

            // Common runes first, then the ones of the floors and of the characters
            RuneData first = null;
            foreach (RuneCategory category in Enum.GetValues(typeof(RuneCategory)))
            {
                foreach (RuneData rune in runePool.runes)
                {
                    if (rune == null || rune.category != category) continue;
                    string owners = category == RuneCategory.CharacterSpecial ? RuneTexts.Owners(rune, roster) : "";
                    string caption = owners.Length > 0 ? Loc.T($"Special · {owners}", $"Особая · {owners}")
                        : category == RuneCategory.FloorUnique && rune.floor != null ? rune.floor.Title : RuneTexts.Of(category);
                    AddRow(rune.Title, $"{caption} · {RuneTexts.Of(rune.build)}", rune.color, 58f,
                        UiKit.Glyph(rune), () => ShowRune(rune));
                    if (first == null) first = rune;
                }
            }
            if (first == null) return;
            Highlight(0);
            ShowRune(first);
        }

        private void ShowRune(RuneData rune) =>
            RuneTexts.Page(ShowDetails(rune.Title, RuneTexts.Of(rune.category), rune.color, UiKit.Glyph(rune)), rune, roster);

        /// <summary>Ultra runes: a recipe opens after the player has created the rune once.</summary>
        private void ShowUltraRunes()
        {
            OpenBestiary(floors.Length + 1);
            if (runePool == null || runePool.ultraRunes.Count == 0) return;

            Action first = null;
            foreach (UltraRuneData ultra in runePool.ultraRunes)
            {
                if (ultra == null) continue;
                bool open = SaveSystem.IsDiscovered(ultra);
                Action show = () => ShowUltraRune(ultra, open);
                AddRow(open ? ultra.Title : "???", open ? RuneTexts.Of(ultra.build) : Loc.T("Not created yet", "Ещё не создана"),
                    open ? ultra.color : UiKit.Outline, 58f, open ? UiKit.Glyph(ultra) : UiKit.Glyph("lock"), show);
                first ??= show;
            }
            Highlight(0);
            first?.Invoke();
        }

        private void ShowUltraRune(UltraRuneData ultra, bool open)
        {
            if (open)
            {
                RuneTexts.Page(ShowDetails(ultra.Title, Loc.T("Ultra Rune", "Ультраруна"), ultra.color, UiKit.Glyph(ultra)), ultra, roster);
                return;
            }
            UiFlow flow = ShowDetails("???", Loc.T("This ultra rune has not been created yet", "Эта ультраруна ещё не создана"), UiKit.Outline, UiKit.Glyph("lock"));
            flow.Paragraph(Loc.T("Collect the right runes and an altar will appear on the floor. Draw the symbol on it, and the recipe is yours forever.", "Собери подходящие руны: на этаже появится алтарь. Начерти на нём символ, и рецепт откроется навсегда."));
            string waves = string.Join(", ", balance.ultraWaveThresholds);
            flow.Paragraph(Loc.T($"Places for ultra runes open during a level after {waves} completed waves.", $"Места для ультрарун открываются на уровне после {waves} пройденных волн."), UiKit.TextMuted);
        }

        private void ShowBestiary(int floorIndex)
        {
            OpenBestiary(floorIndex);
            FloorData floor = floors[floorIndex];
            List<MobData> mobs = InfoPages.MobsOf(floor);
            foreach (MobData mob in mobs)
            {
                bool boss = mob == floor.waveConfig.boss;
                // Bigger mobs have bigger icons, but even the biggest one fits into the row
                float icon = Mathf.Lerp(22f, 62f, Mathf.InverseLerp(0.5f, 3.2f, mob.size));
                AddRow(mob.Title, boss ? Loc.T("Boss", "Босс") : SizeName(mob.size), mob.color, icon, null, () => ShowMob(mob, boss));
            }
            if (mobs.Count == 0) return;
            Highlight(0);
            ShowMob(mobs[0], mobs[0] == floor.waveConfig.boss);
        }

        private void ShowMob(MobData mob, bool boss)
        {
            UiFlow flow = ShowDetails(mob.Title, (boss ? Loc.T("Boss · ", "Босс · ") : "") + Loc.T("Size: ", "Размер: ") + SizeName(mob.size).ToLower(), mob.color, null, mob.sprite);
            InfoPages.Mob(flow, mob, balance);
        }

        /// <summary>The size scale from the design doc (the same steps as in the tooltip of MobData.size).</summary>
        private static string SizeName(float size)
        {
            if (size < 0.65f) return Loc.T("Tiny", "Крохотный");
            if (size < 0.9f) return Loc.T("Small", "Маленький");
            if (size < 1.2f) return Loc.T("Medium", "Средний");
            if (size < 1.65f) return Loc.T("Large", "Большой");
            if (size < 2.2f) return Loc.T("Huge", "Огромный");
            return size < 2.85f ? Loc.T("Hefty", "Здоровый") : Loc.T("Giant", "Великан");
        }
    }
}

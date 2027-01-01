using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Tab of the lobby where a hero is set up. Top: a tile per character. Left: the chosen hero with the talent and the
    /// artifact priority (both are written to the save at once). Right: stats, runes and permanent bonuses.
    /// A hero that is not bought yet can be looked at, but not set up.
    /// </summary>
    public class HeroesPage : MonoBehaviour
    {
        private const float RowWidth = 1782f, TileGap = 14f, TileHeight = 168f, PanelHeight = 700f, LeftWidth = 600f, Gap = 20f, Padding = 34f;

        private CharacterRoster roster;
        private BalanceConfig balance;
        private UiPopup popup;
        private UnityAction onShop;
        private RectTransform tiles, settings, details;
        private CharacterRoster.Entry selected;

        /// <param name="onShop">Opens the shop, for a hero that is not bought yet.</param>
        public static HeroesPage Create(Transform parent, CharacterRoster roster, BalanceConfig balance, UiPopup popup, UnityAction onShop)
        {
            RectTransform root = UiKit.Stretch(UiKit.Group("Heroes", parent));
            var page = root.gameObject.AddComponent<HeroesPage>();
            page.roster = roster;
            page.balance = balance;
            page.popup = popup;
            page.onShop = onShop;
            page.tiles = UiKit.Place(UiKit.Group("Tiles", root), UiKit.Top, 0f, -136f, RowWidth, TileHeight);

            Image left = UiKit.PanelBox("Hero", root, UiKit.Panel, UiKit.Outline);
            UiKit.Place(left, UiKit.Top, -(RowWidth - LeftWidth) / 2f, -328f, LeftWidth, PanelHeight);
            page.settings = UiKit.Stretch(UiKit.Group("Settings", left.transform));

            float rightWidth = RowWidth - LeftWidth - Gap;
            Image right = UiKit.PanelBox("Details", root, UiKit.Panel, UiKit.Outline);
            UiKit.Place(right, UiKit.Top, (RowWidth - rightWidth) / 2f, -328f, rightWidth, PanelHeight);
            page.details = UiKit.Scroll(right.transform, Padding);
            return page;
        }

        /// <summary>Shows everything again: what is bought and chosen is read from the save.</summary>
        public void Refresh()
        {
            List<CharacterRoster.Entry> heroes = roster.characters.FindAll(e => e != null && e.character != null);
            if (heroes.Count == 0) return;
            selected ??= heroes[0];

            List<CharacterData> open = roster.Unlocked();
            UiKit.Clear(tiles);
            float step = Mathf.Min(300f, (RowWidth + TileGap) / heroes.Count);
            for (int i = 0; i < heroes.Count; i++)
            {
                CharacterRoster.Entry entry = heroes[i];
                bool current = entry == selected;
                Button tile = UiKit.HeroTile(tiles, entry.character, open.Contains(entry.character), step - TileGap, TileHeight, () => Select(entry), out _);
                UiKit.Place(tile, UiKit.Top, (i - (heroes.Count - 1) / 2f) * step, 0f, step - TileGap, TileHeight);
                tile.GetComponent<Image>().color = current ? UiKit.Primary : UiKit.PanelLight;
                tile.transform.Find("Outline").GetComponent<Image>().color = current ? UiKit.Accent : UiKit.Outline;
            }

            ShowSettings(open.Contains(selected.character));
            InfoPages.Character(new UiFlow(details, RowWidth - LeftWidth - Gap - Padding * 2f), selected.character, null, withTalent: false);
        }

        private void Select(CharacterRoster.Entry entry)
        {
            selected = entry;
            Refresh();
        }

        private void ShowSettings(bool open)
        {
            CharacterData hero = selected.character;
            const float width = LeftWidth - Padding * 2f;
            UiKit.Clear(settings);

            Image portrait = UiKit.Place(UiKit.Image("Portrait", settings, UiKit.Octagon, Color.white), UiKit.TopLeft, Padding, -30f, 140f, 140f);
            Image glyph = UiKit.Place(UiKit.Image("Glyph", portrait.transform, null, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 78f, 78f);
            UiKit.Portrait(portrait, glyph, hero);
            const float textX = Padding + 164f, textWidth = LeftWidth - textX - Padding;
            UiKit.Place(UiKit.Label("Name", settings, hero.Title, 34, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true), UiKit.TopLeft, textX, -40f, textWidth, 50f);
            UiKit.Place(UiKit.Label("Class", settings, StatNames.Of(hero.characterClass), 22, UiKit.TextMuted, TextAnchor.MiddleLeft), UiKit.TopLeft, textX, -92f, textWidth, 32f);
            UiKit.Place(UiKit.Label("Build", settings, $"{Loc.T("Build", "Билд")}: {RuneTexts.Of(hero.build)}", 22, UiKit.TextMuted, TextAnchor.MiddleLeft),
                UiKit.TopLeft, textX, -124f, textWidth, 32f);

            if (!open)
            {
                UiKit.Place(UiKit.Label("Locked", settings, Loc.T("This hero is not bought yet.", "Этот герой ещё не куплен."), 26, UiKit.TextMain),
                    UiKit.Top, 0f, -290f, width, 60f);
                UiKit.Place(UiKit.Button("To Shop", settings, Loc.T($"In the shop for {selected.price}", $"В магазине за {selected.price}"), 28, UiKit.Primary, onShop, "shard"),
                    UiKit.Top, 0f, -370f, width, 86f);
                return;
            }

            ShowTalent(hero, width);

            ArtifactType priority = SaveSystem.PriorityOf(hero);
            ArtifactPicker picker = ArtifactPicker.Create(settings, width, 130f, type =>
            {
                SaveSystem.ChoosePriority(hero, type);
                Refresh();
            });
            UiKit.Place(picker, UiKit.Top, 0f, -422f, width, 130f);
            picker.Show(priority, balance.ArtifactChances(ArtifactType.None, priority));
            UiKit.Place(UiKit.Label("Artifact Hint", settings, Loc.T("The chosen type drops more often",
                "Выбранный тип выпадает чаще"), 20, UiKit.TextMuted), UiKit.Top, 0f, -566f, width, 30f);

            CampaignData campaign = CampaignData.Current;
            if (campaign == null) return;
            int won = campaign.levels.FindAll(l => l != null && SaveSystem.HasCompleted(hero, l.id)).Count;
            UiKit.Place(UiKit.Label("Levels Won", settings, Loc.T($"Levels won with this hero: {won} of {campaign.levels.Count}",
                $"Уровней пройдено этим героем: {won} из {campaign.levels.Count}"), 22, won > 0 ? UiKit.Good : UiKit.TextMuted), UiKit.Bottom, 0f, 30f, width, 36f);
        }

        /// <summary>A button with the chosen talent; a click opens the choice.</summary>
        private void ShowTalent(CharacterData hero, float width)
        {
            TalentData talent = TalentRoster.Of(hero);
            if (talent == null) return;

            const float height = 150f, badge = 88f, textX = badge + 48f;
            UiKit.Place(UiKit.Label("Talent Title", settings, Loc.T("Talent (Space)", "Талант (пробел)"), 21, UiKit.TextMuted), UiKit.Top, 0f, -198f, width, 32f);
            Button button = UiKit.Button("Talent", settings, null, 24, UiKit.PanelLight, () => InfoPages.ChooseTalent(popup, hero, Refresh));
            UiKit.Place(button, UiKit.Top, 0f, -236f, width, height);
            UiKit.Place(UiKit.Medallion("Badge", button.transform, UiKit.Glyph(talent), talent.color, badge), UiKit.Left, 24f, 0f, badge, badge);
            UiKit.Place(UiKit.Label("Text", button.transform,
                    $"<size=28>{talent.Title}</size>\n<color={UiKit.Hex(UiKit.Accent)}>{TalentTexts.Stats(talent)}</color>\n<color={UiKit.Hex(UiKit.TextMuted)}>{TalentTexts.Cooldown(talent)}</color>",
                    19, UiKit.TextMain, TextAnchor.MiddleLeft), UiKit.Left, textX, 0f, width - textX - 56f, height - 20f);
            UiKit.Place(UiKit.Image("Arrow", button.transform, UiKit.Glyph("right"), UiKit.Accent), new Vector2(1f, 0.5f), -22f, 0f, 34f, 34f);
        }
    }
}

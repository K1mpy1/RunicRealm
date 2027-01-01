using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Tab of the lobby where heroes and talents are bought for shards: two tabs, a card for everything that is not
    /// open from the start. Prices of heroes are in CharacterRoster, of talents in TalentData.
    /// A purchase takes two clicks, because shards are not given back.
    /// </summary>
    public class ShopPage : MonoBehaviour
    {
        private const float RowWidth = 1780f, MaxCardWidth = 420f, CardHeight = 690f, Gap = 20f, RuneSize = 48f;

        private CharacterRoster roster;
        private RectTransform tabs, cards;
        private UnityAction onBought;
        private UiPopup popup;
        private bool showTalents;
        private ScriptableObject asked; // the button of this item waits for the second click

        public static ShopPage Create(Transform parent, CharacterRoster roster, UiPopup popup, UnityAction onBought)
        {
            RectTransform root = UiKit.Stretch(UiKit.Group("Shop", parent));
            var shop = root.gameObject.AddComponent<ShopPage>();
            shop.roster = roster;
            shop.popup = popup;
            shop.onBought = onBought;
            UiKit.Place(UiKit.Label("Hint", root, Loc.T("Shards are earned for completed waves, killed bosses and the first victory on a level",
                "Осколки дают за пройденные волны, убитых боссов и первую победу на уровне"), 24, UiKit.TextMuted), UiKit.Bottom, 0f, 36f, 1400f, 40f);
            shop.tabs = UiKit.Place(UiKit.Group("Tabs", root), UiKit.Top, 0f, -138f, 0f, 64f);
            shop.cards = UiKit.Stretch(UiKit.Group("Cards", root));
            return shop;
        }

        public void Open() => ShowTab(talents: false);

        private void ShowTab(bool talents)
        {
            showTalents = talents;
            asked = null;
            Refresh();
        }

        private void Refresh()
        {
            UiKit.Tabs(tabs, showTalents ? 1 : 0, 270f,
                ("Heroes", Loc.T("Heroes", "Герои"), null, () => ShowTab(false)),
                ("Talents", Loc.T("Talents", "Таланты"), null, () => ShowTab(true)));

            UiKit.Clear(cards);
            if (showTalents)
                Row(TalentRoster.Current.talents.FindAll(t => t != null && !t.unlockedAtStart), TalentCard);
            else
                Row(roster.characters.FindAll(e => e != null && e.character != null && !e.unlockedAtStart), HeroCard);
        }

        private static void Row<T>(List<T> goods, Action<T, float, float> card)
        {
            float step = Mathf.Min(MaxCardWidth + Gap, (RowWidth + Gap) / Mathf.Max(1, goods.Count));
            for (int i = 0; i < goods.Count; i++) card(goods[i], (i - (goods.Count - 1) / 2f) * step, step - Gap);
        }

        private void HeroCard(CharacterRoster.Entry entry, float x, float width)
        {
            CharacterData character = entry.character;
            Transform p = Card(character, x, width, character.Title, $"{StatNames.Of(character.characterClass)} · {RuneTexts.Of(character.build)}", character.Summary);
            UiKit.Place(UiKit.Button("Info", p, null, 24, UiKit.PanelLight, () => ShowDetails(character), "info"), UiKit.TopRight, -18f, -18f, 42f, 42f);
            Image portrait = UiKit.Place(UiKit.Image("Portrait", p, UiKit.Octagon, Color.white), UiKit.Top, 0f, -36f, 130f, 130f);
            Image glyph = UiKit.Place(UiKit.Image("Glyph", portrait.transform, null, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 74f, 74f);
            UiKit.Portrait(portrait, glyph, character);

            List<RuneData> runes = character.specialRunes.FindAll(r => r != null);
            for (int i = 0; i < runes.Count; i++)
                UiKit.Place(UiKit.Medallion("Rune", p, UiKit.Glyph(runes[i]), runes[i].color, RuneSize),
                    UiKit.Top, (i - (runes.Count - 1) / 2f) * (RuneSize + 18f), -276f, RuneSize, RuneSize);

            BuyButton(p, width, character, entry.price, SaveSystem.IsUnlocked(character), () => SaveSystem.TryBuy(character, entry.price));
        }

        private void TalentCard(TalentData talent, float x, float width)
        {
            Transform p = Card(talent, x, width, talent.Title, TalentTexts.Cooldown(talent), talent.Summary);
            UiKit.Place(UiKit.Medallion("Sign", p, UiKit.Glyph(talent), talent.color, 124f), UiKit.Top, 0f, -40f, 124f, 124f);
            UiKit.Place(UiKit.Label("Stats", p, TalentTexts.Stats(talent), 23, UiKit.Accent), UiKit.Top, 0f, -268f, width - 50f, 64f);
            BuyButton(p, width, talent, talent.price, SaveSystem.IsUnlocked(talent), () => SaveSystem.TryBuy(talent, talent.price));
        }

        /// <summary>The common part of the cards: a panel with a name, a small line under it and a description.</summary>
        private Transform Card(ScriptableObject item, float x, float width, string title, string subtitle, string description)
        {
            Image card = UiKit.PanelBox("Card " + item.name, cards, UiKit.Panel, UiKit.Outline);
            UiKit.Place(card, UiKit.Center, x, -40f, width, CardHeight);
            Transform p = card.transform;
            float textWidth = width - 50f;
            UiKit.Place(UiKit.Label("Name", p, title, 30, UiKit.TextMain, bold: true), UiKit.Top, 0f, -180f, textWidth, 44f);
            UiKit.Place(UiKit.Label("Subtitle", p, subtitle, 22, UiKit.TextMuted), UiKit.Top, 0f, -226f, textWidth, 32f);
            UiKit.Place(UiKit.Label("Description", p, description, 23, UiKit.TextMain, TextAnchor.UpperCenter), UiKit.Top, 0f, -352f, textWidth, 210f);
            return p;
        }

        private void BuyButton(Transform p, float width, ScriptableObject item, int price, bool owned, Func<bool> buy)
        {
            width -= 50f;
            if (owned)
            {
                UiKit.Place(UiKit.Label("Owned", p, Loc.T("Unlocked", "Открыто"), 28, UiKit.Good), UiKit.Bottom, 0f, 34f, width, 80f);
                return;
            }

            int missing = price - SaveSystem.Shards;
            string label = missing > 0 ? Loc.T($"{price}  ·  {missing} short", $"{price}  ·  не хватает {missing}")
                : asked == item ? Loc.T($"Spend {price}?", $"Потратить {price}?")
                : Loc.T($"Buy for {price}", $"Купить за {price}");
            Button button = UiKit.Button("Buy " + item.name, p, label, 26, asked == item ? UiKit.Primary : UiKit.PanelLight, () =>
            {
                if (asked != item) asked = item; // the first click only asks
                else
                {
                    if (buy()) onBought();
                    asked = null;
                }
                Refresh();
            });
            UiKit.Place(button, UiKit.Bottom, 0f, 34f, width, 80f);
            button.interactable = missing <= 0;
        }

        private void ShowDetails(CharacterData character) =>
            popup.Show(character.Title, character.color, flow => InfoPages.Character(flow, character, null));
    }
}

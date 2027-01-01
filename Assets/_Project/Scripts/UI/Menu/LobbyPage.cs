using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RunicRealm
{
    public enum LobbyTab { Levels, Heroes, Shop }

    /// <summary>
    /// The lobby: the place between battles. Three tabs: the levels of the campaign (CampaignPage), the heroes and
    /// their settings (HeroesPage) and the shop (ShopPage). The number of shards is always in the corner.
    /// Created by MainMenuScreen.
    /// </summary>
    public class LobbyPage : MonoBehaviour
    {
        private RectTransform tabs, levels;
        private HeroesPage heroes;
        private ShopPage shop;
        private Text shards;
        private UiPopup popup;

        public bool IsPopupOpen => popup.IsOpen;

        public static LobbyPage Create(Transform parent, CharacterRoster roster, BalanceConfig balance, UnityAction onBack, Action<LevelData> onLevel)
        {
            RectTransform root = UiKit.Stretch(UiKit.Group("Lobby", parent));
            var lobby = root.gameObject.AddComponent<LobbyPage>();
            UiKit.Place(UiKit.Button("Back", root, Loc.T("Menu", "Меню"), 28, UiKit.PanelLight, onBack, "left"), UiKit.TopLeft, 69f, -36f, 220f, 70f);
            lobby.tabs = UiKit.Place(UiKit.Group("Tabs", root), UiKit.Top, 0f, -36f, 0f, 70f);
            UiKit.Place(UiKit.Image("Shard", root, UiKit.GemShape, UiKit.Gem), UiKit.TopRight, -69f, -50f, 42f, 42f);
            lobby.shards = UiKit.Place(UiKit.Label("Shards", root, "", 36, UiKit.TextMain, TextAnchor.MiddleRight), UiKit.TopRight, -125f, -41f, 300f, 60f);
            lobby.shards.font = UiKit.BoldFont;

            lobby.popup = UiPopup.Create(root);
            lobby.levels = CampaignPage.Create(root, balance, onLevel);
            lobby.heroes = HeroesPage.Create(root, roster, balance, lobby.popup, () => lobby.Open(LobbyTab.Shop));
            lobby.shop = ShopPage.Create(root, roster, lobby.popup, lobby.ShowShards);
            lobby.popup.transform.SetAsLastSibling(); // above everything
            return lobby;
        }

        public void Open(LobbyTab tab)
        {
            gameObject.SetActive(true);
            popup.Close();
            UiKit.Tabs(tabs, (int)tab, 300f,
                ("Tab Levels", Loc.T("Levels", "Уровни"), "play", () => Open(LobbyTab.Levels)),
                ("Tab Heroes", Loc.T("Heroes", "Герои"), "heroes", () => Open(LobbyTab.Heroes)),
                ("Tab Shop", Loc.T("Shop", "Магазин"), "shard", () => Open(LobbyTab.Shop)));
            ShowShards();

            levels.gameObject.SetActive(tab == LobbyTab.Levels);
            heroes.gameObject.SetActive(tab == LobbyTab.Heroes);
            shop.gameObject.SetActive(tab == LobbyTab.Shop);
            if (tab == LobbyTab.Heroes) heroes.Refresh(); // a hero or a talent may have been bought
            if (tab == LobbyTab.Shop) shop.Open();
        }

        public void Close()
        {
            popup.Close();
            gameObject.SetActive(false);
        }

        private void ShowShards() => shards.text = SaveSystem.Shards.ToString();
    }
}

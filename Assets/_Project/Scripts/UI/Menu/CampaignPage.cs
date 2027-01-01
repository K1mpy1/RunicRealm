using System;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Tab of the lobby with the map of the campaign: a path with a stone per level, under each stone its card.
    /// The path is gold up to the last open level. Completed levels can be replayed, the next one is highlighted, the rest are locked.
    /// </summary>
    public static class CampaignPage
    {
        private const float RowWidth = 1782f, MaxCardWidth = 340f, CardHeight = 540f, Gap = 20f;
        private const float StoneSize = 108f, PathY = -210f, CardY = -296f;

        /// <param name="onChosen">Called with the level the player clicked; only open levels can be clicked.</param>
        public static RectTransform Create(Transform parent, BalanceConfig balance, Action<LevelData> onChosen)
        {
            RectTransform page = UiKit.Stretch(UiKit.Group("Campaign", parent));
            CampaignData campaign = CampaignData.Current;
            if (campaign == null) return page;

            int count = campaign.levels.Count;
            float step = Mathf.Min(MaxCardWidth + Gap, (RowWidth + Gap) / Mathf.Max(1, count)), width = step - Gap;

            // The path first: the stones lie on it
            for (int i = 1; i < count; i++)
            {
                bool reached = campaign.IsOpen(campaign.levels[i]);
                UiKit.Place(UiKit.Image("Path", page, null, reached ? UiKit.Outline : UiKit.PipEmpty), UiKit.Top,
                    (i - count / 2f) * step, PathY + 3f, step, 6f);
            }

            bool nextFound = false;
            for (int i = 0; i < count; i++)
            {
                LevelData level = campaign.levels[i];
                if (level == null) continue;
                bool open = campaign.IsOpen(level), completed = CampaignData.IsCompleted(level);
                bool next = open && !completed && !nextFound; // the first one not completed yet
                nextFound |= next;
                float x = (i - (count - 1) / 2f) * step;
                Stone(page, i + 1, open, completed, next, x);
                Card(page, level, i + 1, open, completed, next, x, width, onChosen);
                if (completed) continue;
                int bonus = level.Shards(balance.shardsFirstWin);
                UiKit.Place(UiKit.Label("Bonus", page, Loc.T($"First victory: {bonus} shards", $"Первая победа: {bonus} осколков"), 22, UiKit.TextMuted),
                    UiKit.Top, x, CardY - CardHeight - 14f, width, 36f);
            }
            return page;
        }

        /// <summary>A stone on the path with the number of the level, or with a lock.</summary>
        private static void Stone(Transform page, int number, bool open, bool completed, bool next, float x)
        {
            Color color = next ? UiKit.Accent : completed ? UiKit.Good : open ? UiKit.Outline : UiKit.PipEmpty;
            if (next)
                UiKit.Place(UiKit.Image("Glow", page, UiKit.Glow, VfxSprites.WithAlpha(color, 0.45f)), UiKit.Top, x, PathY + StoneSize, StoneSize * 2f, StoneSize * 2f);
            Image stone = UiKit.Image("Stone", page, UiKit.Octagon, Color.Lerp(UiKit.Soft(color), UiKit.Background, 0.6f));
            UiKit.Place(stone, UiKit.Top, x, PathY + StoneSize / 2f, StoneSize, StoneSize);
            UiKit.Stretch(UiKit.Image("Rim", stone.transform, UiKit.OctagonOutline, color), -5f);

            if (open)
                UiKit.Stretch(UiKit.Label("Number", stone.transform, number.ToString(), 60, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true));
            else
                UiKit.Place(UiKit.Image("Lock", stone.transform, UiKit.Glyph("lock"), UiKit.TextMuted), UiKit.Center, 0f, 0f, 56f, 56f);
        }

        private static void Card(Transform page, LevelData level, int number, bool open, bool completed, bool next, float x, float width,
            Action<LevelData> onChosen)
        {
            Button card = UiKit.Button("Level " + number, page, null, 28, next ? UiKit.Primary : UiKit.Panel, () => onChosen(level));
            UiKit.Place(card, UiKit.Top, x, CardY, width, CardHeight);
            card.interactable = open;
            ColorBlock colors = card.colors;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 1f); // opaque: the text of a locked level stays readable
            card.colors = colors;
            card.transform.Find("Outline").GetComponent<Image>().color = next ? UiKit.Accent : open ? UiKit.Outline : UiKit.PipEmpty;

            Transform p = card.transform;
            float textWidth = width - 48f;
            UiKit.Place(UiKit.Label("Name", p, level.Title, 30, open ? UiKit.TextMain : UiKit.TextMuted, TextAnchor.MiddleCenter, bold: true),
                UiKit.Top, 0f, -34f, textWidth, 88f);
            UiKit.Place(UiKit.Label("Description", p, level.Summary, 23, UiKit.TextMuted, TextAnchor.UpperCenter),
                UiKit.Top, 0f, -150f, textWidth, 230f);

            string status = completed ? Loc.T("Completed", "Пройден")
                : open ? Loc.T("Play", "Играть")
                : Loc.T($"Win level {number - 1} first", $"Сначала победи на уровне {number - 1}");
            UiKit.Place(UiKit.Label("Status", p, status, 24, completed ? UiKit.Good : open ? UiKit.Accent : UiKit.TextMuted),
                UiKit.Bottom, 0f, 30f, textWidth, 64f);
        }
    }
}

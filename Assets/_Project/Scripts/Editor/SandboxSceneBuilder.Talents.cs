using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>The talents (skills on Space): their assets and the list of them in Resources/Talents.</summary>
    public static partial class SandboxSceneBuilder
    {
        private const string TalentsFolder = Root + "/Data/Talents";
        private const string TalentRosterPath = Root + "/Resources/Talents.asset";

        /// <summary>Creates the talents and their list. Existing assets stay as they are (safe to run twice).</summary>
        [MenuItem("RunicRealm/Build Talents")]
        public static void BuildTalents()
        {
            EnsureFolder(TalentsFolder);

            TalentData dash = EnsureTalent("Dash", "Рывок", "Бросок вперёд сквозь мобов. Пока он длится, герою ничего не вредит.", new Color(0.4f, 1f, 0.88f),
                new[] { Line(-0.65f, 0.6f, -0.05f, 0f), Line(-0.05f, 0f, -0.65f, -0.6f), Line(0.05f, 0.6f, 0.65f, 0f), Line(0.65f, 0f, 0.05f, -0.6f) },
                6f, 0, t => { t.unlockedAtStart = true; t.dashDistance = 5f; t.dashSeconds = 0.18f; t.ghostSeconds = 0.25f; });

            TalentData wave = EnsureTalent("Shockwave", "Ударная волна", "Отбрасывает всех, кто подошёл близко. Крупные отлетают меньше, боссы почти не сдвинутся.", new Color(1f, 0.68f, 0.35f),
                new[] { Line(0f, 0.28f, 0.28f, 0f), Line(0.28f, 0f, 0f, -0.28f), Line(0f, -0.28f, -0.28f, 0f), Line(-0.28f, 0f, 0f, 0.28f),
                    Line(0.35f, 0.35f, 0.7f, 0.7f), Line(-0.35f, 0.35f, -0.7f, 0.7f), Line(0.35f, -0.35f, 0.7f, -0.7f), Line(-0.35f, -0.35f, -0.7f, -0.7f) },
                12f, 200, t => { t.radius = 6f; t.effects.push = 6f; });

            TalentData slow = EnsureTalent("SlowField", "Замедление", "Все вокруг ненадолго вязнут. На боссов действует слабо.", new Color(0.5f, 0.66f, 1f),
                new[] { Line(-0.6f, 0.6f, 0.6f, 0.6f), Line(0.6f, 0.6f, 0.6f, -0.6f), Line(0.6f, -0.6f, -0.3f, -0.6f), Line(-0.3f, -0.6f, -0.3f, 0.1f), Line(-0.3f, 0.1f, 0.2f, 0.1f) },
                16f, 250, t => { t.radius = 9f; t.effects.slow = 0.6f; t.effects.slowSeconds = 4f; });

            TalentData heal = EnsureTalent("Heal", "Лечение", "Сразу возвращает часть HP. При полном HP не тратится.", new Color(0.45f, 0.95f, 0.5f),
                new[] { Line(0f, 0.65f, 0f, -0.65f), Line(-0.65f, 0f, 0.65f, 0f) },
                30f, 300, t => t.healShare = 0.2f);

            TalentData stone = EnsureTalent("StoneSkin", "Каменная кожа", "Кожа твердеет, и герою ничего не вредит. Сквозь мобов пройти нельзя.", new Color(0.84f, 0.74f, 0.6f),
                new[] { Line(-0.65f, 0.55f, 0.65f, 0.55f), Line(0.65f, 0.55f, 0.65f, -0.55f), Line(0.65f, -0.55f, -0.65f, -0.55f), Line(-0.65f, -0.55f, -0.65f, 0.55f),
                    Line(-0.65f, 0f, 0.65f, 0f), Line(0.1f, 0.55f, 0.1f, 0f), Line(-0.25f, 0f, -0.25f, -0.55f) },
                18f, 350, t => t.hardenSeconds = 1.5f);

            TalentRoster roster = EnsureAsset<TalentRoster>(TalentRosterPath, null);
            foreach (TalentData talent in new[] { dash, wave, slow, heal, stone })
            {
                if (!roster.talents.Contains(talent)) roster.talents.Add(talent);
            }
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SandboxSceneBuilder] Talents are in place: {roster.talents.Count}");
        }

        private static TalentData EnsureTalent(string fileName, string title, string description, Color color, Vector4[] symbol,
            float cooldown, int price, System.Action<TalentData> skill) =>
            EnsureAsset<TalentData>($"{TalentsFolder}/{fileName}.asset", t =>
            {
                t.displayName = title;
                t.description = description;
                t.color = color;
                t.symbol = symbol;
                t.cooldown = cooldown;
                t.price = price;
                skill(t);
            });
    }
}

using System.Collections.Generic;

namespace RunicRealm
{
    /// <summary>How the numbers of a talent are described in the shop, on the preparation screen and in the character's details.</summary>
    public static class TalentTexts
    {
        private static string Second => Loc.T("s", "с");

        /// <summary>"cooldown 6 s"</summary>
        public static string Cooldown(TalentData talent) => $"{Loc.T("cooldown", "перезарядка")} {talent.cooldown:0.#} {Second}";

        /// <summary>What the skill does, in numbers, without the cooldown: "radius 9, slow 60% for 4 s".</summary>
        public static string Stats(TalentData talent)
        {
            var parts = new List<string>();
            RuneEffects e = talent.effects;
            if (talent.healShare > 0f) parts.Add($"+{talent.healShare * 100f:0}% HP");
            if (talent.dashDistance > 0f) parts.Add($"{Loc.T("distance", "дальность")} {talent.dashDistance:0.#}");
            if (talent.radius > 0f) parts.Add($"{Loc.T("radius", "радиус")} {talent.radius:0.#}");
            if (talent.radius > 0f && e.push > 0f) parts.Add($"{Loc.T("push", "толчок")} {e.push:0.#}");
            if (talent.radius > 0f && e.slowSeconds > 0f) parts.Add(Loc.T($"slow {e.slow * 100f:0}% for {e.slowSeconds:0.#} s", $"замедление {e.slow * 100f:0}% на {e.slowSeconds:0.#} с"));
            if (talent.radius > 0f && e.stunSeconds > 0f) parts.Add($"{Loc.T("stun", "оглушение")} {e.stunSeconds:0.##} {Second}");
            float safe = UnityEngine.Mathf.Max(talent.ghostSeconds, talent.hardenSeconds);
            if (safe > 0f) parts.Add($"{Loc.T("invulnerable for", "неуязвимость")} {safe:0.##} {Second}");
            return string.Join(", ", parts);
        }
    }
}

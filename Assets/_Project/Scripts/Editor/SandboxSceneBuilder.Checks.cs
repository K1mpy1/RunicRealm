using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Checks of the runes' numbers and symbols; they only print to the Console and change nothing.
    /// The balance report is an estimate for a character with base stats, without charms: it is good for comparing runes
    /// with each other, not for predicting the exact damage.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const float MobsPerUnit = 0.1f;       // crowd density around the character, mobs per square unit
        private const float HurtEverySeconds = 2f;    // how often mobs reach the character (for Thorns)
        private const float StaysInZone = 0.4f;       // part of a zone's life a mob spends in it (all of it if the zone pulls)
        private const float SteppedMines = 0.6f;      // part of the mines somebody steps on
        private const float TouchedAtOnce = 0.8f;    // share of the time a restored satellite does not wait for a mob

        // Wanted damage per second against a crowd, on level 1 and on the last level
        private static readonly Vector2 DamageFirst = new Vector2(12f, 50f), DamageLast = new Vector2(160f, 480f);
        private static readonly Vector2 ControlFirst = new Vector2(5f, 32f), ControlLast = new Vector2(40f, 270f);

        /// <summary>Damage per second of every rune, against one mob and against a crowd, marked when it does not fit its role.</summary>
        [MenuItem("RunicRealm/Rune Balance Report")]
        public static void RuneBalanceReport()
        {
            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            var text = new StringBuilder();
            int outside = 0;
            foreach (RuneData rune in pool.runes)
            {
                if (rune.behaviourPrefab is ShieldRune)
                {
                    text.AppendLine($"  {rune.displayName}: shield, not compared");
                    continue;
                }
                bool control = IsControl(rune);
                Vector2 first = DamagePerSecond(rune, 1), last = DamagePerSecond(rune, rune.MaxLevel);
                string mark = Fit(first.y, control ? ControlFirst : DamageFirst) + Fit(last.y, control ? ControlLast : DamageLast);
                if (mark.Trim('=').Length > 0) outside++;
                text.AppendLine($"  {mark} {rune.displayName} ({(control ? "control" : "damage")}): one mob {first.x:0} → {last.x:0}, crowd {first.y:0} → {last.y:0}");
            }
            Debug.Log($"[RuneBalance] Damage per second, level 1 → last. '=' fits the role, '+' too strong, '-' too weak. Outside: {outside}\n{text}");
        }

        private static string Fit(float value, Vector2 range) => value < range.x ? "-" : value > range.y ? "+" : "=";

        /// <summary>Runes that stop, weaken or hold mobs, or heal: they pay for it with damage.</summary>
        private static bool IsControl(RuneData rune)
        {
            RuneEffects e = rune.effects;
            bool pulls = rune.behaviourPrefab is ZoneRune && rune.GetLevel(1).pushSpeed > 0f;
            return e.slowSeconds > 0f || e.stunSeconds > 0f || e.vulnerabilitySeconds > 0f || e.lifesteal > 0f || pulls || rune.behaviourPrefab is WallRune || rune.behaviourPrefab is ReflectRune;
        }

        /// <returns>x = against one mob, y = against a crowd.</returns>
        private static Vector2 DamagePerSecond(RuneData rune, int level)
        {
            RuneLevelStats s = rune.GetLevel(level);
            RuneEffects e = rune.effects;
            int count = Mathf.Max(1, s.projectileCount);
            float hit = s.damage * (1f + e.critChance * Mathf.Max(0f, e.critMultiplier - 1f));
            float perSecond = hit / Mathf.Max(0.05f, s.cooldown);
            var so = new SerializedObject(rune.behaviourPrefab);

            switch (rune.behaviourPrefab)
            {
                case RetaliationRune _:
                    perSecond = hit / Mathf.Max(HurtEverySeconds, s.cooldown);
                    return new Vector2(perSecond, perSecond * MobsIn(s.radius));
                case ChainRune _:
                    return new Vector2(perSecond, perSecond * count);
                case SlashRune _:
                    float mobs = s.radius > 0f ? MobsOnLine(s.range, s.radius * 2f)
                        : 1f + MobsPerUnit * Mathf.PI * s.range * s.range * so.FindProperty("arcDegrees").floatValue / 360f;
                    return new Vector2(perSecond * count, perSecond * count * mobs);
                case LightningRune _:
                    return new Vector2(perSecond, perSecond * count * (s.radius > 0f ? MobsIn(s.radius) : 1f));
                case AreaStrikeRune _:
                    float total = perSecond * (1f + PuddleShare(so) * StaysInZone);
                    return new Vector2(total * count, total * count * MobsIn(s.radius));
                case ProjectileRune _:
                    return Shots(so, s, count, perSecond);
                case FamiliarRune _:
                    return new Vector2(perSecond * count, perSecond * count);
                case OrbitRune _:
                    if (s.blastRadius > 0f)
                    {
                        float blasts = perSecond * count * TouchedAtOnce;
                        return new Vector2(blasts, blasts * MobsIn(s.blastRadius + 0.5f)); // + half of a mob: its edge is enough
                    }
                    return new Vector2(perSecond, perSecond * (1f + MobsPerUnit * 2f * Mathf.PI * s.radius));
                case ZoneRune _:
                    return Zones(so, s, e, count, perSecond);
                case WallRune _:
                    float wall = hit / 0.6f * Mathf.Min(1f, s.effectSeconds / s.cooldown); // the wall hits a mob every 0.6 s
                    return new Vector2(wall, wall * count * MobsOnLine(s.radius * 2f, 1f));
                case ReflectRune _:
                    return new Vector2(perSecond, perSecond);
                default: // auras and bursts around the character
                    float around = perSecond + (e.burnSeconds > 0f ? hit * e.burnShare : 0f);
                    return new Vector2(around, around * MobsIn(s.radius));
            }
        }

        private static Vector2 Shots(SerializedObject rune, RuneLevelStats s, int count, float perSecond)
        {
            var shot = new SerializedObject(rune.FindProperty("projectilePrefab").objectReferenceValue);
            float hits = Mathf.Min(shot.FindProperty("pierce").intValue + 1f, MobsOnLine(s.range, 0.6f));
            int passes = shot.FindProperty("returns").boolValue ? 2 : 1;
            bool homing = shot.FindProperty("homingDegrees").floatValue > 0f;
            // Without homing only the shots that fly at somebody count: one of them is aimed, about half of the rest hit
            bool wide = rune.FindProperty("allDirections").boolValue && !homing;
            float aimed = wide ? 1f + (count - 1) * 0.5f : count;
            return new Vector2(perSecond * passes * (wide ? 1f : count), perSecond * passes * aimed * hits);
        }

        private static Vector2 Zones(SerializedObject rune, RuneLevelStats s, RuneEffects e, int count, float perSecond)
        {
            var zone = new SerializedObject(rune.FindProperty("zonePrefab").objectReferenceValue);
            if (zone.FindProperty("isMine").boolValue)
                return new Vector2(perSecond * SteppedMines, perSecond * SteppedMines * count * MobsIn(s.radius));

            float inside = s.damage / zone.FindProperty("tickSeconds").floatValue + (e.burnSeconds > 0f ? s.damage * e.burnShare : 0f);
            if (rune.FindProperty("underCharacter").boolValue)
            {
                // A trail: mobs that chase the character stand in it for a part of the time
                float length = s.effectSeconds * NormalRunSpeed;
                return new Vector2(inside * StaysInZone, inside * StaysInZone * MobsOnLine(length, s.radius * 2f));
            }
            float share = Mathf.Min(1f, s.effectSeconds / s.cooldown) * (s.pushSpeed > 0f ? 1f : StaysInZone);
            return new Vector2(inside * share, inside * share * count * MobsIn(s.radius));
        }

        private static float MobsIn(float radius) => 1f + MobsPerUnit * Mathf.PI * radius * radius;
        private static float MobsOnLine(float length, float width) => 1f + MobsPerUnit * length * (width + 1f) * 0.5f;

        /// <summary>Damage of the whole puddle under a thrown flask as a part of the hit's damage (0 = no puddle).</summary>
        private static float PuddleShare(SerializedObject rune)
        {
            var flask = new SerializedObject(rune.FindProperty("projectilePrefab").objectReferenceValue);
            return flask.FindProperty("puddlePrefab").objectReferenceValue == null ? 0f
                : flask.FindProperty("puddleDamageShare").floatValue * flask.FindProperty("puddleSeconds").floatValue / 0.5f;
        }

        // ---------- Drawing ----------

        /// <summary>
        /// Draws every rune many times the way a hand does (tilted, stretched, bent lines, ends that miss each other) and
        /// counts how often it is accepted next to two random runes, and how often it is taken for another one.
        /// </summary>
        [MenuItem("RunicRealm/Check Rune Drawing")]
        public static void CheckRuneDrawing()
        {
            const int tries = 25;
            var runes = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath).runes;
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            var random = new System.Random(12345); // the same drawings every time, so two runs can be compared
            var text = new StringBuilder();
            int accepted = 0, wrong = 0, strangers = 0, scribbles = 0;
            foreach (RuneData rune in runes)
            {
                int right = 0, mistaken = 0, stranger = 0;
                float sum = 0f;
                for (int i = 0; i < tries; i++)
                {
                    List<RuneData> offered = Offer(rune, runes, random);
                    List<List<Vector2>> drawing = HandDrawing(rune.symbol, random);
                    sum += RuneSymbolMatcher.Distance(drawing, rune.symbol);
                    int best = RuneSymbolMatcher.Recognize(drawing, offered, balance, out _);
                    if (best == 0) right++;
                    else if (best > 0) mistaken++;

                    // The same sign when it is not among the offered ones, and a senseless scribble: both must fail
                    List<RuneData> others = Offer(rune, runes, random);
                    others[0] = Offer(others[2], runes, random)[1];
                    if (!others.Contains(rune) && RuneSymbolMatcher.Recognize(drawing, others, balance, out _) >= 0) stranger++;
                    if (RuneSymbolMatcher.Recognize(Scribble(random), others, balance, out _) >= 0) scribbles++;
                }
                accepted += right;
                wrong += mistaken;
                strangers += stranger;
                text.AppendLine($"  {rune.displayName}: accepted {100f * right / tries:0}%, taken for another {100f * mistaken / tries:0}%, accepted when not offered {100f * stranger / tries:0}%, average difference {sum / tries:0.000}");
            }
            float all = runes.Count * tries;
            Debug.Log($"[RuneDrawing] Accepted {100f * accepted / all:0.0}%, taken for another {100f * wrong / all:0.0}%; " +
                $"must fail: not offered {100f * strangers / all:0.0}%, scribbles {100f * scribbles / all:0.0}%\n{text}");
        }

        /// <summary>The rune and two random other ones.</summary>
        private static List<RuneData> Offer(RuneData rune, List<RuneData> runes, System.Random random)
        {
            var offered = new List<RuneData> { rune };
            while (offered.Count < 3)
            {
                RuneData other = runes[random.Next(runes.Count)];
                if (!offered.Contains(other)) offered.Add(other);
            }
            return offered;
        }

        /// <summary>One line through 6 random points.</summary>
        private static List<List<Vector2>> Scribble(System.Random random)
        {
            var line = new List<Vector2>();
            for (int i = 0; i < 6; i++) line.Add(new Vector2((float)random.NextDouble(), (float)random.NextDouble()) * 2f - Vector2.one);
            return new List<List<Vector2>> { line };
        }

        private static List<List<Vector2>> HandDrawing(Vector4[] symbol, System.Random random)
        {
            float Noise(float size) => (float)(random.NextDouble() + random.NextDouble() + random.NextDouble() - 1.5) * size;

            Quaternion tilt = Quaternion.Euler(0f, 0f, Noise(9f));
            var stretch = new Vector2(1f + Noise(0.22f), 1f + Noise(0.22f));
            var strokes = new List<List<Vector2>>();
            foreach (Vector4 s in symbol)
            {
                Vector2 a = new Vector2(s.x + Noise(0.17f), s.y + Noise(0.17f)), b = new Vector2(s.z + Noise(0.17f), s.w + Noise(0.17f));
                Vector2 bend = Vector2.Perpendicular(b - a) * Noise(0.14f);
                var stroke = new List<Vector2>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    stroke.Add(tilt * Vector2.Scale(Vector2.Lerp(a, b, t) + bend * (4f * t * (1f - t)), stretch));
                }
                strokes.Add(stroke);
            }
            return strokes;
        }
    }
}

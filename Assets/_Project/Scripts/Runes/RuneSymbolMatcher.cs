using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Compares a drawing with a rune's symbol (RuneData.symbol: straight lines in −1..1).
    /// Both are turned into evenly spaced points, moved to the center and scaled to the same size
    /// (the aspect stays, so a tall sign does not match a wide one). The distance is the larger of
    /// "how far the drawing is from the symbol" and "how far the symbol is from the drawing", on average
    /// per point: an extra line and a missing line both make it grow. Stroke order and direction do not matter.
    /// 0 = the same picture; about 0.1 = drawn carefully; above 0.3 = another sign.
    /// </summary>
    public static class RuneSymbolMatcher
    {
        private const int Samples = 64;

        /// <summary>Distance between the drawing (strokes of points, any units) and the symbol; +∞ if one of them is empty.</summary>
        public static float Distance(IReadOnlyList<List<Vector2>> strokes, Vector4[] symbol)
        {
            List<Vector2> drawn = Normalize(Sample(strokes));
            if (drawn == null || symbol == null || symbol.Length == 0) return float.PositiveInfinity;

            var lines = new List<List<Vector2>>();
            foreach (Vector4 s in symbol) lines.Add(new List<Vector2> { new Vector2(s.x, s.y), new Vector2(s.z, s.w) });
            List<Vector2> template = Normalize(Sample(lines));
            if (template == null) return float.PositiveInfinity;

            return Mathf.Max(MeanNearest(drawn, template), MeanNearest(template, drawn));
        }

        /// <summary>Total length of the strokes (to ignore a click or a tiny scribble).</summary>
        public static float Length(IReadOnlyList<List<Vector2>> strokes)
        {
            float length = 0f;
            foreach (List<Vector2> stroke in strokes)
                for (int i = 1; i < stroke.Count; i++) length += Vector2.Distance(stroke[i - 1], stroke[i]);
            return length;
        }

        /// <summary>Points spread evenly along all strokes; every stroke gets a share by its length.</summary>
        private static List<Vector2> Sample(IReadOnlyList<List<Vector2>> strokes)
        {
            var points = new List<Vector2>();
            float total = Length(strokes);
            if (total <= 0f) return points;

            foreach (List<Vector2> stroke in strokes)
            {
                if (stroke.Count < 2) continue;
                float length = 0f;
                for (int i = 1; i < stroke.Count; i++) length += Vector2.Distance(stroke[i - 1], stroke[i]);
                int count = Mathf.Max(2, Mathf.RoundToInt(Samples * length / total));
                float step = length / (count - 1);

                // Walk along the stroke and drop a point every 'step'
                points.Add(stroke[0]);
                float walked = 0f, next = step;
                for (int i = 1; i < stroke.Count && points.Count < 100000; i++)
                {
                    Vector2 a = stroke[i - 1], b = stroke[i];
                    float piece = Vector2.Distance(a, b);
                    while (piece > 0f && next <= walked + piece + 1e-4f && next < length - 1e-4f)
                    {
                        points.Add(Vector2.Lerp(a, b, (next - walked) / piece));
                        next += step;
                    }
                    walked += piece;
                }
                points.Add(stroke[stroke.Count - 1]);
            }
            return points;
        }

        /// <summary>Centers the points on their bounding box and scales its longer side to 2; null if they are all in one spot.</summary>
        private static List<Vector2> Normalize(List<Vector2> points)
        {
            if (points.Count == 0) return null;
            Vector2 min = points[0], max = points[0];
            foreach (Vector2 p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float half = Mathf.Max(max.x - min.x, max.y - min.y) / 2f;
            if (half < 1e-5f) return null;

            Vector2 center = (min + max) / 2f;
            for (int i = 0; i < points.Count; i++) points[i] = (points[i] - center) / half;
            return points;
        }

        private static float MeanNearest(List<Vector2> from, List<Vector2> to)
        {
            float sum = 0f;
            foreach (Vector2 p in from)
            {
                float best = float.MaxValue;
                foreach (Vector2 q in to) best = Mathf.Min(best, (p - q).sqrMagnitude);
                sum += Mathf.Sqrt(best);
            }
            return sum / from.Count;
        }
    }
}

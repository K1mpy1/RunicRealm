using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Compares a drawing with a rune's symbol (RuneData.symbol: straight lines in −1..1).
    /// Both are turned into evenly spaced points, moved to the center and scaled to the same size
    /// (the aspect stays, so a tall sign does not match a wide one). The distance is the larger of
    /// "how far the drawing is from the symbol" and "how far the symbol is from the drawing", on average
    /// per point: an extra line and a missing line both make it grow. Stroke order and direction do not matter.
    /// A small tilt, shift and stretch of the drawing are forgiven (Fit).
    /// 0 = the same picture; about 0.07 = the usual drawing; above 0.2 = another sign.
    /// </summary>
    public static class RuneSymbolMatcher
    {
        private const int Samples = 64;
        private const int FitSteps = 4;
        private const float TooFar = 0.35f; // such a drawing is another sign: fitting would not save it
        private const float MaxStretch = 1.25f; // how much wider or taller than the symbol a drawing may be
        private const float MaxShift = 0.25f;
        private static readonly float[] Tilts = { 0f, -8f, 8f }; // degrees

        /// <summary>
        /// Finds which of the offered runes is drawn: its index, or −1 if none is similar enough or two are equally similar
        /// (limits in BalanceConfig).
        /// </summary>
        public static int Recognize(IReadOnlyList<List<Vector2>> strokes, IReadOnlyList<RuneData> offered, BalanceConfig balance, out string details)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity, secondDistance = float.PositiveInfinity;
            var log = new StringBuilder();
            for (int i = 0; i < offered.Count; i++)
            {
                float distance = Distance(strokes, offered[i].symbol);
                log.Append($" {offered[i].displayName} {distance:0.000};");
                if (distance < bestDistance)
                {
                    secondDistance = bestDistance;
                    bestDistance = distance;
                    best = i;
                }
                else if (distance < secondDistance) secondDistance = distance;
            }

            details = $"{log} limit {balance.runeDrawMaxDistance:0.000}, margin {balance.runeDrawMinMargin:0.000}";
            return bestDistance <= balance.runeDrawMaxDistance && secondDistance - bestDistance >= balance.runeDrawMinMargin ? best : -1;
        }

        /// <summary>Distance between the drawing (strokes of points, any units) and the symbol; +∞ if one of them is empty.</summary>
        public static float Distance(IReadOnlyList<List<Vector2>> strokes, Vector4[] symbol)
        {
            List<Vector2> drawn = Normalize(Sample(strokes));
            if (drawn == null || symbol == null || symbol.Length == 0) return float.PositiveInfinity;

            var lines = new List<List<Vector2>>();
            foreach (Vector4 s in symbol) lines.Add(new List<Vector2> { new Vector2(s.x, s.y), new Vector2(s.z, s.w) });
            List<Vector2> template = Normalize(Sample(lines));
            if (template == null) return float.PositiveInfinity;

            float best = Difference(drawn, template);
            if (best > TooFar) return best;
            foreach (float tilt in Tilts)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, tilt);
                best = Mathf.Min(best, Difference(Fit(drawn.ConvertAll(p => (Vector2)(turn * p)), template), template));
            }
            return best;
        }

        private static float Difference(List<Vector2> a, List<Vector2> b) => Mathf.Max(MeanNearest(a, b), MeanNearest(b, a));

        /// <summary>
        /// Lays the drawing over the symbol: one line that is a bit too long moves and shrinks the whole picture when it is
        /// scaled by its edges, so the best shift and stretch are looked for (within small limits: another sign stays another sign).
        /// </summary>
        private static List<Vector2> Fit(List<Vector2> drawn, List<Vector2> template)
        {
            List<Vector2> moved = drawn;
            for (int step = 0; step < FitSteps; step++)
            {
                // Every point is paired with the closest one of the other picture, both ways
                var from = new List<Vector2>();
                var to = new List<Vector2>();
                for (int i = 0; i < moved.Count; i++)
                {
                    from.Add(drawn[i]);
                    to.Add(template[Nearest(moved[i], template)]);
                }
                foreach (Vector2 q in template)
                {
                    from.Add(drawn[Nearest(q, moved)]);
                    to.Add(q);
                }

                Vector2 fromMean = Mean(from), toMean = Mean(to), both = Vector2.zero, own = Vector2.zero;
                for (int i = 0; i < from.Count; i++)
                {
                    Vector2 f = from[i] - fromMean;
                    both += Vector2.Scale(f, to[i] - toMean);
                    own += Vector2.Scale(f, f);
                }
                var scale = new Vector2(Stretch(both.x, own.x), Stretch(both.y, own.y));
                Vector2 shift = toMean - Vector2.Scale(fromMean, scale);
                shift = new Vector2(Mathf.Clamp(shift.x, -MaxShift, MaxShift), Mathf.Clamp(shift.y, -MaxShift, MaxShift));
                moved = drawn.ConvertAll(p => Vector2.Scale(p, scale) + shift);
            }
            return moved;
        }

        private static float Stretch(float both, float own) => own < 1e-3f ? 1f : Mathf.Clamp(both / own, 1f / MaxStretch, MaxStretch);

        private static Vector2 Mean(List<Vector2> points)
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 p in points) sum += p;
            return sum / points.Count;
        }

        private static int Nearest(Vector2 point, List<Vector2> points)
        {
            int best = 0;
            for (int i = 1; i < points.Count; i++)
                if ((points[i] - point).sqrMagnitude < (points[best] - point).sqrMagnitude) best = i;
            return best;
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

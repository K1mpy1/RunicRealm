using UnityEngine;

namespace RunicRealm
{
    /// <summary>A breathing glow (and optionally a sign) on an item lying on the ground, so it is easy to spot.</summary>
    public class PickupGlow : MonoBehaviour
    {
        private SpriteRenderer glow;
        private Color color;
        private Vector3 baseScale;

        /// <param name="units">Size of the glow in world units.</param>
        /// <param name="sign">Optional sign drawn on the item.</param>
        public static void Add(GameObject item, Color color, float units, Sprite sign = null)
        {
            if (!item.TryGetComponent(out PickupGlow pickup)) pickup = item.AddComponent<PickupGlow>();
            if (pickup.glow == null) pickup.Build(units, sign);
            pickup.color = color;
            pickup.Update();
        }

        private void Build(float units, Sprite sign)
        {
            int order = TryGetComponent(out SpriteRenderer item) ? item.sortingOrder : 7;
            baseScale = LocalScaleFor(units);
            glow = VfxSprites.Child("Glow", transform, VfxSprites.Glow, Color.white, order - 1);
            if (sign == null) return;
            Transform mark = VfxSprites.Child("Sign", transform, sign, new Color(0f, 0f, 0f, 0.6f), order + 1).transform;
            mark.localScale = LocalScaleFor(0.45f);
            mark.rotation = Quaternion.identity; // upright even on a turned item
        }

        /// <summary>Local scale that gives the same world size on both axes of a stretched item.</summary>
        private Vector3 LocalScaleFor(float units)
        {
            Vector3 parent = transform.lossyScale;
            return new Vector3(units / Mathf.Max(0.01f, parent.x), units / Mathf.Max(0.01f, parent.y), 1f);
        }

        private void Update()
        {
            if (glow == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            glow.color = VfxSprites.WithAlpha(color, Mathf.Lerp(0.45f, 0.8f, wave));
            glow.transform.localScale = baseScale * Mathf.Lerp(0.9f, 1.1f, wave);
        }
    }
}

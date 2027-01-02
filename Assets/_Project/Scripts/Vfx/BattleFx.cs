using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Short battle effects: sparks, bursts, explosions, rings, damage numbers, screen edges.
    /// Creates itself on the first use in a level. Purely decorative: no game rule reads it.
    /// All particles share a few particle systems, so hundreds of hits stay cheap.
    /// </summary>
    public class BattleFx : MonoBehaviour
    {
        private const int MaxNumbers = 70;
        private const float NumberSeconds = 0.6f;
        private const float BigMob = 1.6f; // size from which a death also sends a ring

        private static BattleFx instance;

        private class Number
        {
            public TextMesh text;
            public Color color;
            public float left;
            public Vector3 velocity;
        }

        private readonly List<Number> shown = new List<Number>();
        private readonly Stack<Number> spare = new Stack<Number>();
        private ParticleSystem sparks, glows, rings, stones;
        private Image hurtEdges;
        private float hurt, lowHealth;
        private CameraFollow follow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>The effects of the current scene.</summary>
        public static BattleFx Get()
        {
            if (instance == null) instance = new GameObject("Battle Fx").AddComponent<BattleFx>();
            return instance;
        }

        private void Awake()
        {
            glows = CreateSystem("Glows", VfxSprites.Glow, 11, grow: false);
            rings = CreateSystem("Rings", VfxSprites.Ring, 4, grow: true);
            stones = CreateSystem("Stones", VfxSprites.Stone, 9, grow: false);
            sparks = CreateSystem("Sparks", VfxSprites.Spark, 12, grow: false);
            var sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sparkRenderer.velocityScale = 0.06f;
            sparkRenderer.lengthScale = 1f;

            // Under the HUD: dark screen edges, and red ones after a hit
            var canvasGo = new GameObject("Screen Edges");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            UiKit.Stretch(UiKit.Image("Dark", canvasGo.transform, VfxSprites.Vignette, new Color(0f, 0f, 0.02f, 0.85f))).material = VfxMaterials.UiGlow;
            hurtEdges = UiKit.Stretch(UiKit.Image("Hurt", canvasGo.transform, VfxSprites.Vignette, Color.clear));
            hurtEdges.material = VfxMaterials.UiGlow;

            follow = FindAnyObjectByType<CameraFollow>();
        }

        private ParticleSystem CreateSystem(string systemName, Sprite sprite, int sortingOrder, bool grow)
        {
            var go = new GameObject(systemName);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false; // only by hand, with Emit
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grow
                ? new AnimationCurve(new Keyframe(0f, 0.25f, 0f, 2.4f), new Keyframe(1f, 1f, 0f, 0f))
                : AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(VfxSprites.LineMaterial) { mainTexture = sprite.texture };
            renderer.sortingOrder = sortingOrder;
            renderer.maxParticleSize = 5f; // big blasts must not be cut to half of the screen
            return system;
        }

        private static void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, Color color, float size, float seconds,
            float rotation = 0f) => system.Emit(new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startColor = color,
            startSize = size,
            startLifetime = seconds,
            rotation = rotation,
        }, 1);

        // ---------- Effects ----------

        /// <summary>Something was hit: a small flash and a few sparks.</summary>
        public void Hit(Vector2 position, Color color, int count = 4)
        {
            Emit(glows, position, Vector2.zero, VfxSprites.WithAlpha(color, 0.7f), 1.1f, 0.14f);
            Sparks(position, color, count, 7f, 0.28f);
        }

        public void Sparks(Vector2 position, Color color, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
                Emit(sparks, position, Random.insideUnitCircle.normalized * (speed * Random.Range(0.4f, 1f)), color, size, Random.Range(0.18f, 0.38f));
        }

        /// <summary>A mob died: a short dim flash. The body itself turns into smoke (DeathSmoke).</summary>
        public void Death(Vector2 position, Color color, float size)
        {
            Emit(glows, position, Vector2.zero, VfxSprites.WithAlpha(color, 0.45f), size * 1.8f, 0.18f);
            if (size >= BigMob) Ring(position, size * 1.1f, VfxSprites.WithAlpha(color, 0.5f), 0.35f);
        }

        /// <summary>An area blast: a flash, a wave up to the radius, flying sparks.</summary>
        public void Explosion(Vector2 position, float radius, Color color)
        {
            Emit(glows, position, Vector2.zero, Color.Lerp(color, Color.white, 0.6f), radius * 1.6f, 0.16f);
            Emit(glows, position, Vector2.zero, color, radius * 3f, 0.38f);
            Ring(position, radius, color, 0.35f);
            for (int i = 0; i < 12; i++)
            {
                Vector2 direction = Random.insideUnitCircle;
                Emit(glows, position + direction * (radius * 0.4f), direction * (radius * 2f), VfxSprites.WithAlpha(color, 0.8f),
                    radius * Random.Range(0.3f, 0.6f), Random.Range(0.25f, 0.55f));
            }
            Sparks(position, Color.Lerp(color, Color.white, 0.4f), 10, radius * 6f, 0.32f);
        }

        /// <summary>A ring growing to the radius.</summary>
        public void Ring(Vector2 position, float radius, Color color, float seconds) =>
            Emit(rings, position, Vector2.zero, color, radius * 2f / VfxSprites.RingLine, seconds);

        /// <summary>Stones thrown up along a circle.</summary>
        public void StoneBurst(Vector2 center, float radius, Color color, int count)
        {
            float start = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, start + i * 360f / count) * Vector2.right;
                Emit(stones, center + direction * (radius * Random.Range(0.75f, 1f)), direction * Random.Range(1f, 3f),
                    Color.Lerp(color, Color.white, Random.value * 0.3f), Random.Range(0.3f, 0.6f), Random.Range(0.3f, 0.55f), Random.value * 360f);
            }
        }

        /// <summary>One puff of a burning tail.</summary>
        public void Ember(Vector2 position, Color color, float size) =>
            Emit(glows, position + Random.insideUnitCircle * (size * 0.25f), Random.insideUnitCircle, color, size, Random.Range(0.2f, 0.4f));

        // ---------- Damage numbers ----------

        public void Damage(Vector2 position, float amount, Color color, float size = 1f)
        {
            if (amount >= 0.5f) Text(position, $"{amount:0}", color, size);
        }

        public void Text(Vector2 position, string value, Color color, float size = 1f)
        {
            if (shown.Count >= MaxNumbers) return; // enough to read anyway

            Number number = spare.Count > 0 ? spare.Pop() : CreateNumber();
            number.text.gameObject.SetActive(true);
            number.text.text = value;
            number.text.characterSize = 0.085f * size;
            number.color = color;
            number.text.color = color;
            number.left = NumberSeconds;
            number.velocity = new Vector3(Random.Range(-0.8f, 0.8f), 3f, 0f);
            number.text.transform.position = position + new Vector2(Random.Range(-0.25f, 0.25f), 0.35f);
            shown.Add(number);
        }

        private Number CreateNumber()
        {
            var go = new GameObject("Number");
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMesh>();
            text.font = UiKit.BoldFont;
            text.fontSize = 56;
            text.anchor = TextAnchor.MiddleCenter;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = UiKit.BoldFont.material;
            renderer.sortingOrder = 30;
            return new Number { text = text };
        }

        // ---------- Screen ----------

        /// <summary>The character was hit: red screen edges and a shake.</summary>
        /// <param name="share">Damage as a part of the max HP.</param>
        public void CharacterHurt(float share)
        {
            hurt = Mathf.Clamp01(Mathf.Max(hurt, 0.25f + share * 4f));
            Shake(Mathf.Clamp(share * 3f, 0.04f, 0.4f));
        }

        /// <summary>The character is close to death: dark red edges pulse.</summary>
        /// <param name="strength">0 = enough HP, 1 = almost dead.</param>
        public void SetLowHealth(float strength) => lowHealth = strength;

        public void Shake(float strength)
        {
            if (follow != null) follow.Shake(strength);
        }

        private void Update()
        {
            hurt = Mathf.MoveTowards(hurt, 0f, 2.2f * Time.deltaTime);
            VisualConfig look = VisualConfig.Current;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * look.lowHealthPulse * 2f * Mathf.PI);
            float low = lowHealth * look.lowHealthEdges * pulse, hit = hurt * 0.75f;
            hurtEdges.color = low > hit ? new Color(0.45f, 0.02f, 0.04f, low) : new Color(0.9f, 0.08f, 0.1f, hit);

            for (int i = shown.Count - 1; i >= 0; i--)
            {
                Number number = shown[i];
                number.left -= Time.deltaTime;
                if (number.left <= 0f)
                {
                    number.text.gameObject.SetActive(false);
                    spare.Push(number);
                    shown.RemoveAt(i);
                    continue;
                }
                number.velocity.y -= 5f * Time.deltaTime;
                number.text.transform.position += number.velocity * Time.deltaTime;
                number.text.color = VfxSprites.WithAlpha(number.color, Mathf.Clamp01(number.left / (NumberSeconds * 0.5f)));
            }
        }
    }
}

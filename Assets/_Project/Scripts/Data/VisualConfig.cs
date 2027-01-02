using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Look of the battle: numbers of all shaders and of the screen effects. Purely decorative, no game rule reads it.
    /// The asset lies in Resources/VisualConfig, so battle code finds it without a link in the scene.
    /// Changes made in the Inspector are visible at once, also in Play mode.
    /// </summary>
    [CreateAssetMenu(fileName = "VisualConfig", menuName = "RunicRealm/Visual Config")]
    public class VisualConfig : ScriptableObject
    {
        /// <summary>Look of one floor's ground.</summary>
        [Serializable]
        public struct GroundLook
        {
            [Tooltip("The slabs are multiplied by this color")]
            public Color tint;
            [Tooltip("Color of the mist; alpha = how dense it is")]
            public Color mist;
            [Tooltip("Smaller = bigger clouds of mist")]
            [Min(0.01f)] public float mistScale;
            [Tooltip("Where and how fast the mist drifts, units per second")]
            public Vector2 wind;
            [Tooltip("Fast pale streaks of wind")]
            [Range(0f, 1f)] public float streaks;
            [Tooltip("Color of the glow in the cracks")]
            public Color crackGlow;
            [Tooltip("Smoldering cracks; 0 = none")]
            [Range(0f, 1f)] public float cracks;
        }

        [Header("What stands out")]
        [Tooltip("Brightness of enemy bullets and aim lines; above 1 they glow")]
        [Range(0.5f, 4f)] public float dangerBrightness = 3f;
        [Tooltip("Brightness of enemy circles and trails on the ground: they are big, so they need less than bullets")]
        [Range(0.5f, 4f)] public float dangerZoneBrightness = 1.5f;
        [Tooltip("Brightness of the player's runes and effects")]
        [Range(0.5f, 4f)] public float runeBrightness = 1.7f;
        [Tooltip("How gray the player's runes are: 0 = full color")]
        [Range(0f, 1f)] public float runeMute = 0f;

        [Header("Mobs and characters")]
        [Tooltip("How gray the bodies are: 0 = full color, 1 = black and white")]
        [Range(0f, 1f)] public float bodyMute = 0.1f;
        [Range(0.3f, 1.5f)] public float bodyBrightness = 0.72f;
        [Tooltip("The same two numbers for the characters: they must not get lost among the mobs")]
        [Range(0f, 1f)] public float heroMute = 0f;
        [Range(0.3f, 2.5f)] public float heroBrightness = 1.1f;
        public Color outlineColor = new Color(0.07f, 0.03f, 0.09f, 1f);
        [Tooltip("Width of the dark outline, units")]
        [Range(0f, 0.3f)] public float outlineWidth = 0.04f;
        [Tooltip("How strongly a hit colors the body")]
        [Range(0f, 1f)] public float flashStrength = 0.6f;
        [Tooltip("Seconds in which frost, fire and other effects appear on the body and leave it")]
        [Min(0.01f)] public float statusFadeSeconds = 0.2f;

        [Header("Death")]
        [Tooltip("Seconds a dead mob dissolves into smoke; 0 = no smoke")]
        [Min(0f)] public float smokeSeconds = 0.65f;
        public Color smokeColor = new Color(0.4f, 0.34f, 0.5f, 1f);
        [Tooltip("No more than this many smoking bodies at once (protects the frame rate when a whole crowd dies)")]
        [Min(0)] public int maxSmokes = 60;

        [Header("Zones")]
        [Tooltip("Bright edge of the enemy's spell circles")]
        [Range(0f, 1f)] public float dangerRim = 0.3f;
        [Tooltip("Bright edge of the player's zones and auras")]
        [Range(0f, 1f)] public float runeRim = 0f;
        [Tooltip("How ragged the edge of the player's zones is")]
        [Range(0f, 1f)] public float runeRagged = 0.5f;
        [Tooltip("The same for enemy spell circles: keep it low, their real edge must be readable")]
        [Range(0f, 1f)] public float dangerRagged = 0.1f;
        [Tooltip("The same for the trails of mobs: many round pieces should look like one stain")]
        [Range(0f, 1f)] public float trailRagged = 0.6f;

        [Header("Floors")]
        public GroundLook highFloor = new GroundLook
        {
            tint = new Color(0.46f, 0.56f, 0.82f), mist = new Color(0.24f, 0.33f, 0.52f, 0.26f), mistScale = 0.1f,
            wind = new Vector2(2.2f, 0.7f), streaks = 0.25f, crackGlow = Color.black, cracks = 0f,
        };
        public GroundLook middleFloor = new GroundLook
        {
            tint = new Color(0.56f, 0.5f, 0.78f), mist = new Color(0.22f, 0.17f, 0.34f, 0.32f), mistScale = 0.14f,
            wind = new Vector2(0.35f, 0.12f), streaks = 0f, crackGlow = Color.black, cracks = 0f,
        };
        public GroundLook lowFloor = new GroundLook
        {
            tint = new Color(0.95f, 0.66f, 0.68f), mist = new Color(0.2f, 0.08f, 0.12f, 0.35f), mistScale = 0.12f,
            wind = new Vector2(0.15f, 0.25f), streaks = 0f, crackGlow = new Color(1f, 0.34f, 0.08f), cracks = 0.6f,
        };

        [Header("Pixel mist")]
        [Tooltip("Mist, smoke and dark patches are drawn with this many flat tones; fewer = rougher, 0 = smooth")]
        [Range(0, 16)] public int mistTones = 3;
        [Tooltip("Where two tones meet, their pixels are mixed in a checkered pattern: 0 = a hard border, 1 = mixed everywhere")]
        [Range(0f, 1f)] public float mistMix = 0.15f;
        [Tooltip("The same number of tones for the big glows of the menu background and for the dark edges of the screen")]
        [Range(0, 32)] public int glowTones = 10;

        [Header("Screen")]
        [Tooltip("The battle is drawn about this many pixels high and enlarged, so everything looks like pixel art. 540 = blocks of 2×2 on a 1080p screen, 360 = 3×3, 0 = off. The enlargement is always a whole number, so all pixels are equal")]
        [Min(0)] public int pixelHeight = 540;
        [Tooltip("Turns off everything below at once: glow, grain and contrast (for slow computers)")]
        public bool screenEffects = true;
        [Tooltip("Colors of the whole picture: −100 = black and white, 0 = unchanged, above 0 = richer")]
        [Range(-100f, 50f)] public float saturation = 8f;
        [Range(-50f, 50f)] public float contrast = 10f;
        [Tooltip("Strength of the glow around bright things")]
        [Range(0f, 3f)] public float bloom = 1.1f;
        [Tooltip("Only things brighter than this glow. Below 1 ordinary things begin to glow too")]
        [Range(0f, 3f)] public float bloomThreshold = 0.9f;
        [Range(0f, 1f)] public float bloomSpread = 0.55f;
        [Tooltip("Film grain")]
        [Range(0f, 1f)] public float grain = 0f;

        [Header("Low HP")]
        [Tooltip("The world starts losing its color below this part of HP")]
        [Range(0f, 1f)] public float lowHealthStart = 0.4f;
        [Tooltip("Below this part of HP the world is completely gray")]
        [Range(0f, 1f)] public float lowHealthFull = 0.12f;
        [Tooltip("Strength of the pulsing dark red screen edges")]
        [Range(0f, 1f)] public float lowHealthEdges = 0.55f;
        [Tooltip("Pulses per second")]
        [Min(0f)] public float lowHealthPulse = 1.1f;

        private static VisualConfig current;

        /// <summary>The config of the game; default numbers if the asset is missing.</summary>
        public static VisualConfig Current
        {
            get
            {
                if (current != null) return current;
                current = Resources.Load<VisualConfig>("VisualConfig");
                if (current == null)
                {
                    Debug.LogWarning("VisualConfig: Resources/VisualConfig is missing, default numbers are used");
                    current = CreateInstance<VisualConfig>();
                }
                return current;
            }
        }

        /// <summary>Side of one big pixel in pixels of the screen. Always a whole number: otherwise some pixels would be bigger than others.</summary>
        public int PixelBlock(float screenHeight) =>
            pixelHeight <= 0 || screenHeight <= pixelHeight ? 1 : Mathf.Max(2, Mathf.RoundToInt(screenHeight / pixelHeight));

        public GroundLook GroundOf(FloorTier tier) =>
            tier == FloorTier.High ? highFloor : tier == FloorTier.Low ? lowFloor : middleFloor;

        private void OnValidate() => VfxMaterials.Refresh();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Materials of the battle shaders (Resources/Shaders), made in code and shared: one material per look.
    /// Their numbers come from VisualConfig.
    /// </summary>
    public static class VfxMaterials
    {
        private const float ShieldPattern = 7f; // the other patterns of the Zone shader are the values of RuneElement

        private static readonly int UiPixelId = Shader.PropertyToID("_RunicUiPixel");

        private class Entry
        {
            public Material material;
            public Action<Material, VisualConfig> setup;
        }

        private static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        /// <summary>The player's glows, trails, lightning and particles.</summary>
        public static Material Rune => Get("Magic", "rune", (m, c) =>
        {
            m.SetFloat("_Boost", c.runeBrightness);
            m.SetFloat("_Mute", c.runeMute);
        });

        /// <summary>Everything of the enemy that hurts. Brighter than the rest and keeps its color at low HP.</summary>
        public static Material Danger => Get("Magic", "danger", (m, c) =>
        {
            m.SetFloat("_Boost", c.dangerBrightness);
            m.SetFloat("_Drain", 0f);
        });

        /// <summary>Bodies of mobs.</summary>
        public static Material Body => Get("Body", "body", (m, c) => SetupBody(m, c, c.bodyMute, c.bodyBrightness));

        /// <summary>Bodies of characters: brighter than the mobs.</summary>
        public static Material Hero => Get("Body", "hero", (m, c) => SetupBody(m, c, c.heroMute, c.heroBrightness));

        private static void SetupBody(Material m, VisualConfig c, float mute, float brightness)
        {
            m.SetFloat("_Mute", mute);
            m.SetFloat("_Brightness", brightness);
            m.SetColor("_OutlineColor", c.outlineColor);
            m.SetFloat("_OutlineWidth", c.outlineWidth);
        }

        public static Material Smoke => Get("DeathSmoke", "smoke", (m, c) =>
        {
            m.SetFloat("_Mute", c.bodyMute);
            m.SetColor("_SmokeColor", c.smokeColor);
            m.SetFloat("_Padding", DeathSmoke.Padding);
        });

        public static Material Shield => Get("Zone", "shield", (m, c) => SetupZone(m, c, ShieldPattern, danger: false));

        public static Material Haze => Get("MirrorHaze", "haze", (m, c) => { });

        /// <summary>A big smooth glow or shadow of the UI, drawn with a few flat tones.</summary>
        public static Material UiGlow => Get("UiPixel", "ui glow", (m, c) => m.SetFloat("_Tones", c.glowTones));

        /// <summary>A turning UI image: its pixels stay on the common grid and do not turn with it.</summary>
        public static Material UiShape => Get("UiPixel", "ui shape", (m, c) => { });

        /// <summary>Tells the two materials above how many screen pixels one pixel of the UI takes.</summary>
        public static void SetUiPixel(int block) => Shader.SetGlobalFloat(UiPixelId, block);

        /// <summary>A disc on the ground: an aura, a puddle, a trail.</summary>
        /// <param name="danger">True = made by mobs and hurts the player.</param>
        public static Material Zone(RuneElement element, bool danger) =>
            Get("Zone", (danger ? "danger zone " : "zone ") + element,
                (m, c) => SetupZone(m, c, element == RuneElement.Auto ? (float)RuneElement.Mist : (float)element, danger));

        public static Material Ground(FloorTier tier) => Get("Ground", "ground " + tier, (m, c) =>
        {
            VisualConfig.GroundLook look = c.GroundOf(tier);
            m.SetColor("_Tint", look.tint);
            m.SetColor("_MistColor", look.mist);
            m.SetFloat("_MistScale", look.mistScale);
            m.SetVector("_Wind", look.wind);
            m.SetFloat("_Streaks", look.streaks);
            m.SetColor("_CrackColor", look.crackGlow);
            m.SetFloat("_Cracks", look.cracks);
        });

        private static void SetupZone(Material material, VisualConfig config, float pattern, bool danger)
        {
            material.SetFloat("_Pattern", pattern);
            material.SetFloat("_Boost", danger ? config.dangerZoneBrightness : config.runeBrightness);
            material.SetFloat("_Mute", danger ? 0f : config.runeMute);
            material.SetFloat("_Drain", danger ? 0f : 1f);
            // Trails have an element, spell circles are plain mist
            bool trail = danger && pattern != (float)RuneElement.Mist;
            material.SetFloat("_Rim", trail ? 0f : danger ? config.dangerRim : config.runeRim);
            material.SetFloat("_Ragged", trail ? config.trailRagged : danger ? config.dangerRagged : pattern == ShieldPattern ? 0f : config.runeRagged);
        }

        /// <summary>Writes the numbers of VisualConfig into the materials again (they were changed in the Inspector).</summary>
        public static void Refresh()
        {
            foreach (Entry entry in entries.Values)
            {
                if (entry.material != null) entry.setup(entry.material, VisualConfig.Current);
            }
        }

        private static Material Get(string shaderName, string key, Action<Material, VisualConfig> setup)
        {
            // "!= null" also skips materials destroyed since the last Play
            if (entries.TryGetValue(key, out Entry cached) && cached.material != null) return cached.material;

            var shader = Resources.Load<Shader>("Shaders/" + shaderName);
            if (shader == null)
            {
                Debug.LogError($"VfxMaterials: shader Resources/Shaders/{shaderName} is missing");
                shader = Shader.Find("Sprites/Default");
            }
            var material = new Material(shader) { name = "Vfx " + key };
            setup(material, VisualConfig.Current);
            entries[key] = new Entry { material = material, setup = setup };
            return material;
        }
    }
}

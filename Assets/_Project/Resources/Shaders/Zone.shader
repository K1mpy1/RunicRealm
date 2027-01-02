// Auras, puddles, trails and shields: a living pattern of an element instead of a flat disc.
// The sprite gives the shape and the base opacity, the sprite color gives the color of the rune.
Shader "RunicRealm/Zone"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [Enum(Mist, 1, Fire, 2, Ice, 3, Poison, 4, Void, 5, Lightning, 6, Shield, 7)] _Pattern ("Pattern", Float) = 1
        _Boost ("Brightness", Float) = 1
        _Rim ("Bright edge", Range(0, 1)) = 0.3
        _Ragged ("Ragged edge", Range(0, 1)) = 0
        _Mute ("Muted colors", Range(0, 1)) = 0
        _Drain ("Loses color at low HP", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex RunicVertex
            #pragma fragment Fragment
            #include "RunicCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Pattern;
                half _Boost;
                half _Rim;
                half _Ragged;
                half _Mute;
                half _Drain;
            CBUFFER_END

            // rgb = color, a = opacity multiplier (about 1 on average)
            half4 Pattern(half3 color, float2 world, float2 p, float r)
            {
                float t = _Time.y;
                half4 result;

                UNITY_BRANCH if (_Pattern < 1.5) // Mist
                {
                    float n = Clouds(world * 0.8 + float2(t * 0.25, t * 0.12) + Noise(world * 0.6 - t * 0.2));
                    n = Stepped(smoothstep(0.2, 0.8, n), PixelCell(world));
                    result = half4(color * lerp(0.83, 1.07, n), lerp(0.2, 1.9, n));
                }
                else if (_Pattern < 2.5) // Fire: a dark crust with hot flowing seams
                {
                    float2 q = world * 1.1 + (Clouds(world * 0.9 + t * 0.18) - 0.5) * 1.8;
                    float seam = 1.0 - abs(Clouds(q + float2(0, -t * 0.22)) - 0.5) * 8.0;
                    seam = saturate(seam) * lerp(0.6, 1.0, Noise(world * 0.7 + t * 0.6));
                    half3 hot = lerp(color, half3(1.0, 0.85, 0.45), seam * seam * 0.7);
                    result = half4(lerp(color * 0.1, hot, seam * seam), lerp(1.8, 2.3, seam));
                }
                else if (_Pattern < 3.5) // Ice: still cracks and rare sparkles
                {
                    float crack = smoothstep(0.05, 0.0, CellBorder(world * 0.9 + (Noise(world * 1.2) - 0.5) * 0.3)) * 0.8;
                    float2 grid = floor(world * 5.0);
                    float2 dot2 = frac(world * 5.0) - 0.5;
                    float sparkle = step(0.93, Hash(grid)) * pow(saturate(sin(t * 2.0 + Hash(grid + 7.0) * 6.28)), 8.0)
                                  * smoothstep(0.25, 0.0, length(dot2));
                    float light = saturate(crack * 0.7 + sparkle);
                    result = half4(lerp(color * 0.4, lerp(color, half3(1, 1, 1), 0.35), light), 0.8 + Noise(world * 0.9) * 0.4 + light * 1.4);
                }
                else if (_Pattern < 4.5) // Poison: a murky swamp with dark gas pits
                {
                    float n = Clouds(world * 0.9 + (Noise(world * 0.8 + t * 0.3) - 0.5) * 1.5);
                    float2 cell = floor(world * 1.6);
                    float life = frac(t * 0.45 + Hash(cell));
                    float2 center = 0.5 + (Hash2(cell + floor(t * 0.45 + Hash(cell))) - 0.5) * 0.4;
                    float away = length(frac(world * 1.6) - center);
                    float bubble = smoothstep(0.02 + life * 0.26, life * 0.1, away) * saturate((1.0 - life) * 2.0) * step(0.5, Hash(cell + 5.0));
                    result = half4(color * lerp(0.12, 0.85, n * n * 1.4) * (1.0 - bubble * 0.6), lerp(1.0, 1.7, n) + bubble * 0.6);
                }
                else if (_Pattern < 5.5) // Void: a dark whirl
                {
                    float angle = (1.0 - r) * 4.0 + t * 1.3;
                    float s = sin(angle), c = cos(angle);
                    float2 q = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                    float arms = Clouds(q * 2.6 + 11.0);
                    float light = smoothstep(0.45, 0.75, arms) * smoothstep(0.1, 0.6, r);
                    result = half4(lerp(color * 0.12, color * 1.1, light), lerp(1.9, 1.5, light));
                }
                else if (_Pattern < 6.5) // Lightning: a dark cloud with jumping arcs
                {
                    float jump = floor(t * 9.0);
                    float arc = smoothstep(0.02, 0.0, abs(Clouds(world * 1.1 + jump * 3.7) - 0.5));
                    arc *= step(0.35, Hash(float2(jump, 3.0)));
                    float cloud = Clouds(world * 0.8 + t * 0.3);
                    result = half4(lerp(color * lerp(0.12, 0.55, cloud), lerp(color, half3(1, 1, 1), 0.5), arc), lerp(0.7, 1.5, cloud) + arc * 1.8);
                }
                else // Shield: a light sheen running over a clear bubble
                {
                    float sheen = smoothstep(0.25, 0.0, abs(frac((p.x + p.y) * 0.35 - t * 0.35) - 0.5));
                    result = half4(lerp(color, half3(1, 1, 1), sheen * 0.35), 0.2 + pow(saturate(r), 6.0) * 0.9 + sheen * 0.45);
                }
                return result;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);

                half4 pattern = Pattern(input.color.rgb, input.world, p, r);
                float rim = smoothstep(0.86, 0.95, r) * _Rim;
                half3 color = lerp(pattern.rgb, input.color.rgb, rim);
                // The edge is eaten away by noise, so the zone looks like a stain and not like a drawn disc
                float eaten = Clouds(input.world * 0.9 + 40.0) * 0.65;
                shape *= lerp(1.0, smoothstep(0.0, 0.28, 1.0 - r - (eaten - 0.3) * 0.5 + 0.06), _Ragged);
                half alpha = saturate(shape * input.color.a * (pattern.a + rim * 1.5));

                color = Mute(color, max(_Mute, _RunicDrain * _Drain * 0.9)) * _Boost;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

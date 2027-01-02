// Floor of an arena: the slab texture plus drifting mist, wind streaks and smoldering cracks.
// Every floor has its own numbers (VisualConfig), so three floors are one shader.
Shader "RunicRealm/Ground"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _MistColor ("Mist (alpha = density)", Color) = (0.3, 0.32, 0.36, 0.3)
        _MistScale ("Mist Scale", Float) = 0.12
        _Wind ("Wind, units per second", Vector) = (0.3, 0.1, 0, 0)
        _Streaks ("Wind Streaks", Range(0, 1)) = 0
        _CrackColor ("Glow of the Cracks", Color) = (0.9, 0.3, 0.08, 1)
        _Cracks ("Cracks", Range(0, 1)) = 0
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
                half4 _Tint;
                half4 _MistColor;
                half4 _CrackColor;
                float4 _Wind;
                float _MistScale;
                half _Streaks;
                half _Cracks;
            CBUFFER_END

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                float2 world = input.world;
                float2 cell = PixelCell(world);
                float t = _Time.y;

                // Big dark patches
                float stains = Stepped(Clouds(world * 0.09 + 3.0), cell);
                color.rgb *= _Tint.rgb * lerp(0.55, 1.15, stains);

                if (_Cracks > 0.001)
                {
                    float2 bent = world * 0.2 + (Clouds(world * 0.6) - 0.5) * 0.5;
                    float border = CellBorder(bent);
                    float heat = smoothstep(0.45, 0.75, Noise(world * 0.13 + t * 0.06)) * (0.75 + 0.25 * sin(t * 1.4 + world.x * 0.4));
                    float crack = smoothstep(0.035, 0.008, border);
                    float halo = Stepped(smoothstep(0.2, 0.0, border), cell);
                    color.rgb = lerp(color.rgb, color.rgb * 0.25, crack * _Cracks);
                    color.rgb += _CrackColor.rgb * (_Cracks * heat * (crack * 0.8 + halo * halo * 0.16));
                }

                // The mist drifts by whole pixels together with its checkered borders, so they do not flicker
                float pixel = max(_RunicPixel.x, 1e-4);
                float2 passed = _RunicPixel.z < 1.0 ? _Wind.xy * t / pixel : floor(_Wind.xy * t / pixel);
                float2 drift = world - passed * pixel;
                float mist = Clouds(drift * _MistScale + (Noise(drift * _MistScale * 1.7 + t * 0.05) - 0.5) * 1.2);

                mist = Stepped(smoothstep(0.3, 0.8, mist), cell - passed);
                color.rgb = lerp(color.rgb, _MistColor.rgb, _MistColor.a * mist);

                if (_Streaks > 0.001)
                {
                    float2 along = normalize(_Wind.xy + 1e-4);
                    float2 q = float2(dot(world, along), dot(world, float2(-along.y, along.x)));
                    q.y += sin(q.x * 0.25) * 0.4;
                    float streak = Noise(float2(q.x * 0.16 - t * 1.7, q.y * 1.9));
                    streak = smoothstep(0.8, 0.98, streak) * Noise(q * 0.12 + 8.0);
                    color.rgb += _MistColor.rgb * (Stepped(streak, cell) * _Streaks);
                }

                color.rgb = Mute(color.rgb, _RunicDrain * 0.9);
                return color;
            }
            ENDHLSL
        }
    }
}

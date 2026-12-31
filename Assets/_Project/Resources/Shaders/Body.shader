// Bodies of mobs and characters: muted color, dark outline, a flash when hit,
// and frost / fire / stun / curse visible on the body itself.
Shader "RunicRealm/Body"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Mute ("Muted colors", Range(0, 1)) = 0.35
        _Brightness ("Brightness", Float) = 0.9
        _OutlineColor ("Outline Color", Color) = (0.02, 0.02, 0.04, 1)
        _OutlineWidth ("Outline Width, units", Float) = 0.06
        _Status ("Frost, Fire, Stun, Curse", Vector) = (0, 0, 0, 0)
        _Flash ("Flash (alpha = strength)", Color) = (1, 0, 0, 0)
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
                half4 _OutlineColor;
                half4 _Flash;
                float4 _Status;
                half _Mute;
                half _Brightness;
                float _OutlineWidth;
            CBUFFER_END

            half AlphaAt(float2 uv)
            {
                // Outside of the texture there is nothing, whatever the wrap mode says
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * inside.x * inside.y;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 color = tex.rgb * input.color.rgb;

                // The outline has the same width in the world on small and big bodies
                float uvPerUnit = length(fwidth(input.uv)) / max(length(fwidth(input.world)), 1e-5);
                float w = min(_OutlineWidth * uvPerUnit, 0.12);
                half inner = min(min(AlphaAt(input.uv + float2(w, 0)), AlphaAt(input.uv - float2(w, 0))),
                                 min(AlphaAt(input.uv + float2(0, w)), AlphaAt(input.uv - float2(0, w))));
                float d = w * 0.707;
                inner = min(inner, min(min(AlphaAt(input.uv + float2(d, d)), AlphaAt(input.uv - float2(d, d))),
                                       min(AlphaAt(input.uv + float2(d, -d)), AlphaAt(input.uv - float2(d, -d)))));

                // A heavy look: darker at the bottom, slightly stained
                float2 p = input.uv * 2.0 - 1.0;
                float2 units = p / max(uvPerUnit, 1e-3);
                color *= _Brightness * lerp(0.75, 1.08, input.uv.y);
                color = Mute(color, max(_Mute, _RunicDrain * 0.9));

                float time = _Time.y;
                if (dot(_Status, 1.0) > 0.001)
                {
                    // Frost: a cold tint and white cracks growing from the edge
                    float frost = smoothstep(0.07, 0.0, CellBorder(units * 2.2)) * saturate(length(p) * 1.3 - 0.1);
                    half shade = dot(color, half3(0.33, 0.33, 0.33));
                    half3 frozen = lerp(half3(0.35, 0.6, 0.85) * (shade + 0.06), half3(0.55, 0.7, 0.8), frost);
                    color = lerp(color, frozen, _Status.x * saturate(0.75 + frost));

                    // Fire: burning seams in the charred body
                    float ember = 1.0 - abs(Noise(units * 2.6 + float2(0, -time * 0.5)) - 0.5) * 6.5;
                    ember = saturate(ember) * lerp(0.35, 1.0, Noise(units * 2.5 - time * 1.3));
                    color = lerp(color, lerp(color * half3(0.4, 0.2, 0.16) + half3(0.05, 0.008, 0.0), half3(1.15, 0.3, 0.05), ember), _Status.y);

                    // Curse: dark veins that breathe
                    float vein = smoothstep(0.17, 0.02, abs(Noise(units * 2.8 + time * 0.25) - 0.5) * 2.0);
                    half3 cursed = lerp(color * 0.55, half3(0.5, 0.12, 0.68), vein * (0.7 + 0.3 * sin(time * 4.0)));
                    color = lerp(color, cursed, _Status.w);

                    // Stun: thin arcs jumping to a new place several times per second
                    float jump = floor(time * 11.0) * 7.3;
                    float arc = smoothstep(0.035, 0.0, abs(Noise(units * 3.2 + jump) - 0.5));
                    color = lerp(color, half3(1.0, 0.92, 0.55), _Status.z * saturate(arc + 0.12));
                }

                color = lerp(_OutlineColor.rgb, color, lerp(1.0, inner, _OutlineColor.a));
                color = lerp(color, _Flash.rgb, _Flash.a);
                return half4(color, tex.a * input.color.a);
            }
            ENDHLSL
        }
    }
}

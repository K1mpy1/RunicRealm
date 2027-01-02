// A dead mob turns into smoke: the body blurs, darkens and floats away.
// The alpha of the sprite color is the life of the smoke: 1 = still a body, 0 = gone.
Shader "RunicRealm/Death Smoke"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _SmokeColor ("Smoke Color", Color) = (0.2, 0.2, 0.25, 1)
        _Mute ("Muted colors", Range(0, 1)) = 0.35
        _Padding ("Sprite is this many times bigger than the body", Float) = 2.4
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
                half4 _SmokeColor;
                half _Mute;
                float _Padding;
            CBUFFER_END

            half4 Fragment(Varyings input) : SV_Target
            {
                float t = saturate(1.0 - input.color.a);

                float2 p = (input.uv * 2.0 - 1.0) * _Padding;
                float2 flow = float2(Clouds(input.world * 1.7 + float2(0, -t * 2.0)),
                                     Clouds(input.world * 1.7 + float2(31.4, 9.2 - t * 2.0))) - 0.5;
                p += flow * t * 1.9;
                p.y -= t * 0.55;       // rises
                p /= 1.0 + t * 0.55;   // spreads

                float2 uv = p * 0.5 + 0.5;
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                // Blurrier mips make the edge soft
                half4 tex = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, t * 4.0);
                half alpha = tex.a * inside.x * inside.y;

                float holes = Clouds(input.world * 2.6 + float2(3.7, -t * 1.5));
                alpha *= smoothstep(t * 1.2 - 0.45, t * 1.2 + 0.05, holes);
                alpha *= saturate((1.0 - t) * 1.4);
                // At the very start it is still the body, so it turns into flat tones gradually
                float2 cell = PixelCell(input.world);
                alpha = lerp(alpha, Stepped(alpha, cell), saturate(t * 5.0));
                holes = Stepped(holes, cell);

                half3 body = Mute(tex.rgb * input.color.rgb, max(_Mute, _RunicDrain * 0.9));
                half3 smoke = lerp(_SmokeColor.rgb, body, 0.15) * lerp(0.45, 1.2, holes);
                return half4(lerp(body, smoke, saturate(t * 3.0)), alpha);
            }
            ENDHLSL
        }
    }
}

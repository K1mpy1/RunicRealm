// Glows, sparks, trails, lightning, magic circles: a plain tinted sprite with adjustable brightness.
// Brightness above 1 makes the bloom pick it up, so dangers (a separate material) stand out in the dark picture.
Shader "RunicRealm/Magic"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Boost ("Brightness", Float) = 1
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
                half _Boost;
                half _Mute;
                half _Drain;
            CBUFFER_END

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                color.rgb = Mute(color.rgb, max(_Mute, _RunicDrain * _Drain * 0.9)) * _Boost;
                return color;
            }
            ENDHLSL
        }
    }
}

// UI images on the common pixel grid: whatever the size and the turn of the image, its pixels are as big as all others.
// A smooth image (a glow, a vignette) gets a few flat tones instead of a gradient.
Shader "RunicRealm/UI Pixel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tones ("Tones, 0 = leave the image as it is", Float) = 0
        _Mix ("Mixed border between tones", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "PixelSteps.hlsl"

            sampler2D _MainTex;
            float _Tones;
            float _Mix;
            float _RunicUiPixel; // screen pixels in one pixel of the UI, set by UiKit.UpdatePixelSize

            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            Output Vertex(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 Fragment(Output i) : SV_Target
            {
                float size = max(1.0, _RunicUiPixel);
                float2 cell = floor(i.position.xy / size);
                // The whole block takes the color of the image at the block's center
                float2 toCenter = (cell + 0.5) * size - i.position.xy;
                float2 uv = i.uv + ddx(i.uv) * toCenter.x + ddy(i.uv) * toCenter.y;
                fixed4 color = tex2Dlod(_MainTex, float4(uv, 0, 0));
                color.a = Stepped(color.a, cell, _Tones, _Mix);
                return color * i.color;
            }
            ENDCG
        }
    }
}

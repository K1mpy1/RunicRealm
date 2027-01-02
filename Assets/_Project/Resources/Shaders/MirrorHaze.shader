// Light drifting haze over the floor shown in the mirror (a UI image on an overlay canvas).
// The game is paused at that moment, so the time comes from ScreenLook (_RunicUnscaledTime).
Shader "RunicRealm/Mirror Haze"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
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

            float _RunicUnscaledTime;

            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; fixed4 color : COLOR; float4 screen : TEXCOORD0; };

            Output Vertex(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.screen = ComputeScreenPos(o.position);
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 Fragment(Output i) : SV_Target
            {
                // One pixel of the haze = one pixel of the battle under it
                float size = max(1.0, _RunicPixel.y);
                float2 cell = floor(i.screen.xy / i.screen.w * _ScreenParams.xy / size);
                float2 uv = (cell + 0.5) * size / _ScreenParams.xy;
                float2 p = float2(uv.x * _ScreenParams.x / _ScreenParams.y, uv.y);
                float t = _RunicUnscaledTime;
                float2 bend = float2(Noise(p * 2.0 + t * 0.15), Noise(p * 2.0 + 9.0 - t * 0.12));
                float mist = Noise(p * 2.5 + bend * 1.5 + float2(t * 0.12, 0)) * 0.6 + Noise(p * 6.0 + bend * 2.0 - float2(t * 0.1, 0)) * 0.4;
                float edge = smoothstep(0.35, 0.95, length(uv - 0.5) * 1.5); // denser toward the edges, clear in the middle
                fixed4 color = i.color;
                color.a *= Stepped(saturate((0.1 + mist * 0.7 + edge * 0.7) / 1.5), cell) * 1.5;
                return color;
            }
            ENDCG
        }
    }
}

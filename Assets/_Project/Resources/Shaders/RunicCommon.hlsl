#ifndef RUNIC_COMMON_INCLUDED
#define RUNIC_COMMON_INCLUDED

// Shared by all battle shaders: sprite input, noise, muted colors.
// Works for SpriteRenderer, LineRenderer, TrailRenderer and particles.

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
#include "PixelSteps.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

// Global, set by ScreenLook: 0 = normal, 1 = the character is almost dead and the world loses its color
float _RunicDrain;

struct Attributes
{
    float3 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
    half4  color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float2 world      : TEXCOORD1;
    half4  color      : COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings RunicVertex(Attributes input)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 position = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
    float3 world = TransformObjectToWorld(position);
    o.positionCS = TransformWorldToHClip(world);
    o.world = world.xy;
    o.uv = input.uv;
    o.color = input.color * unity_SpriteColor;
    return o;
}

float Hash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float2 Hash2(float2 p)
{
    float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}

// Smooth noise, 0..1
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

// Clouds: three layers of noise, 0..1
float Clouds(float2 p)
{
    return Noise(p) * 0.55 + Noise(p * 2.03 + 17.1) * 0.3 + Noise(p * 4.1 + 5.7) * 0.15;
}

// Distance to the nearest border between random cells: 0 on the border. Used for cracks and frost
float CellBorder(float2 p)
{
    float2 cell = floor(p), f = frac(p);
    float nearest = 8.0, second = 8.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 offset = float2(x, y);
            float2 d = offset + Hash2(cell + offset) - f;
            float distance = dot(d, d);
            if (distance < nearest) { second = nearest; nearest = distance; }
            else second = min(second, distance);
        }
    }
    return sqrt(second) - sqrt(nearest);
}

half3 Mute(half3 color, half amount)
{
    half gray = dot(color, half3(0.2126, 0.7152, 0.0722));
    return lerp(color, gray.xxx, saturate(amount));
}

#endif

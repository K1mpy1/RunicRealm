#ifndef RUNIC_PIXEL_STEPS_INCLUDED
#define RUNIC_PIXEL_STEPS_INCLUDED

// Turns smooth gradients (mist, smoke, glow) into pixel art: a few flat tones, and where two tones meet the pixels
// are mixed in a checkered pattern. Shared by the battle and the UI shaders.

// Global, set by ScreenLook: x = size of one pixel in the world, y = the same in screen pixels,
// z = number of tones (0 = smooth), w = width of the mixed border between two tones, 0..1
float4 _RunicPixel;

float Bayer2(float2 p)
{
    return frac(p.x * 0.5 + p.y * p.y * 0.75);
}

// 4×4 pattern of thresholds, 0..1. The argument is the number of the pixel
float Bayer(float2 cell)
{
    cell = floor(cell - 4.0 * floor(cell * 0.25));
    return Bayer2(floor(cell * 0.5)) * 0.25 + Bayer2(cell) + 0.03125;
}

// value 0..1 → one of the tones
float Stepped(float value, float2 cell, float tones, float mix)
{
    if (tones < 1.0) return value;
    return saturate(floor(value * tones + 0.5 + (Bayer(cell) - 0.5) * mix) / tones);
}

float Stepped(float value, float2 cell)
{
    return Stepped(value, cell, _RunicPixel.z, _RunicPixel.w);
}

// Number of the battle pixel at this point of the world. The camera stops only on whole pixels, so a pixel's center lies
// at a half or at a whole number; the quarter keeps both away from the border
float2 PixelCell(float2 world)
{
    return floor(world / max(_RunicPixel.x, 1e-4) + 0.25);
}

#endif

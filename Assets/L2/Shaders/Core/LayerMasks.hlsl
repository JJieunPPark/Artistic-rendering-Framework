float2 ArtisticMasks(float ndl, float threshold, float softness)
{
    float width = max(softness, 0.0001);
    float form = 1.0 - smoothstep(threshold - width, threshold + width, ndl);
    return float2(saturate(ndl), form);
}

float2 ArtisticMasks(float ndl, float threshold, float softness)
{
    float width = max(softness, 0.0001);
    float form = 1.0 - smoothstep(threshold - width, threshold + width, ndl);
    return float2(saturate(ndl), form);
}

// Remap only the filtered visibility result. Fully visible samples stay clear.
float CastCoverage(float visibility, float threshold, float softness)
{
    float width = max(softness, 0.0001);
    return smoothstep(max(0.0, threshold - width), min(1.0, threshold + width), saturate(1.0 - visibility));
}

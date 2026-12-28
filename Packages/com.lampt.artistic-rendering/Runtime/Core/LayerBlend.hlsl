float3 PaintLayer(float3 albedo, float3 tint, float intensity, float3 lightRGB, float influence, float mode)
{
    float3 paint = tint * intensity * lerp(1.0.xxx, lightRGB, influence);
    if (mode < 0.5) return albedo * paint;
    if (mode < 1.5) return albedo + paint;
    return albedo + (1.0 - albedo) * paint;
}

// Each layer replaces its share of the original lighting, never the source texture.
float3 ComposeLayers(float3 original, float3 direct, float3 form, float2 coverage)
{
    float2 weights = saturate(coverage);
    weights.x *= 1.0 - weights.y;
    return original * (1.0 - weights.x - weights.y) + direct * weights.x + form * weights.y;
}

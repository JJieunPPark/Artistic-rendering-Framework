#include "LayerMasks.hlsl"
#include "LayerBlend.hlsl"

struct ArtLayerParams
{
    float3 tint;
    float intensity;
    float influence;
    float blend;
    float enabled;
    float opacity;
};

float2 ArtSurfaceMasks(float3 normalVector, float3 lightDirection, float threshold, float softness)
{
    return ArtisticMasks(dot(normalize(normalVector), lightDirection), threshold, softness);
}

float3 ArtDiffuseColor(float3 original, float3 albedo, float3 key, float2 masks,
                       ArtLayerParams directLayer, ArtLayerParams formLayer)
{
    float3 direct = PaintLayer(albedo, directLayer.tint, directLayer.intensity, key, directLayer.influence, directLayer.blend);
    float3 form = PaintLayer(albedo, formLayer.tint, formLayer.intensity, key, formLayer.influence, formLayer.blend);
    float2 opacity = saturate(float2(directLayer.enabled * directLayer.opacity, formLayer.enabled * formLayer.opacity));
    // Once either layer owns the diffuse stage, the uncovered area is unlit albedo.
    // Fade that stage back to the input color as the last active layer fades out.
    float ownership = max(opacity.x, opacity.y);
    if (ownership <= 0.0) return original;
    float3 painted = ComposeLayers(albedo, direct, form, masks * (opacity / ownership));
    return lerp(original, painted, ownership);
}

float ArtCastCoverage(float visibility, float threshold, float softness, float fade)
{
    return CastCoverage(visibility, threshold, softness) * (1.0 - fade);
}

float3 ArtCastColor(float3 baseColor, float3 albedo, float mask, float3 key, ArtLayerParams layer)
{
    float weight = mask * layer.opacity;
    float3 cast = PaintLayer(albedo, layer.tint, layer.intensity, key, layer.influence, layer.blend);
    return lerp(baseColor, cast, weight);
}

float3 ArtCastPreview(float cast, float form, bool overlap)
{
    return (overlap ? cast * form : cast).xxx;
}

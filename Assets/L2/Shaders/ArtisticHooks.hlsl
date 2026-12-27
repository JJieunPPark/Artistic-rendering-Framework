#include "Assets/L2/Shaders/Core/LayerMasks.hlsl"
#include "Assets/L2/Shaders/Core/LayerBlend.hlsl"

float2 ArtMasksWS(float3 normalWS)
{
    Light key = GetMainLight();
    return ArtisticMasks(dot(normalize(normalWS), key.direction), _FormThreshold, _FormSoftness);
}

float3 ArtDiffuse(float3 original, float3 albedo, float3 normalWS)
{
    if (_ArtView != 3 || (_DirectEnabled == 0 && _FormEnabled == 0)) return original;
    float3 key = GetMainLight().color;
    float2 masks = ArtMasksWS(normalWS);
    float3 direct = PaintLayer(albedo, _DirectColor.rgb, _DirectIntensity, key, _DirectInfluence, _DirectBlend);
    float3 form = PaintLayer(albedo, _FormColor.rgb, _FormIntensity, key, _FormInfluence, _FormBlend);
    float2 opacity = saturate(float2(_DirectEnabled * _DirectOpacity, _FormEnabled * _FormOpacity));
    // Once either layer owns the diffuse stage, the uncovered area is unlit albedo.
    // Fade that stage back to lilToon as the last active layer fades out.
    float ownership = max(opacity.x, opacity.y);
    if (ownership <= 0.0) return original;
    float3 painted = ComposeLayers(albedo, direct, form, masks * (opacity / ownership));
    return lerp(original, painted, ownership);
}
#define BEFORE_RIMSHADE fd.col.rgb = ArtDiffuse(fd.col.rgb, fd.albedo, fd.N);
#define BEFORE_OUTPUT if (_ArtView == 1 || _ArtView == 2) { float2 artMask = ArtMasksWS(fd.N); fd.col.rgb = (_ArtView == 1 ? artMask.x : artMask.y).xxx; }

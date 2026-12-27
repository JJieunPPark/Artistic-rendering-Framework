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
float ArtCastMask(float3 positionWS)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float visibility = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
    float fade = GetMainLightShadowFade(positionWS);
    return CastCoverage(visibility, _CastThreshold, _CastSoftness) * (1.0 - fade);
#else
    return 0.0;
#endif
}

float3 ArtComposite(float3 original, float3 albedo, float3 normalWS, float3 positionWS)
{
    float3 baseColor = ArtDiffuse(original, albedo, normalWS);
    if (_ArtView != 3 || _CastEnabled == 0 || _CastOpacity <= 0) return baseColor;
    float weight = ArtCastMask(positionWS) * _CastOpacity;
    float3 cast = PaintLayer(albedo, _CastColor.rgb, _CastIntensity, GetMainLight().color, _CastInfluence, _CastBlend);
    return lerp(baseColor, cast, weight);
}

float3 ArtDebug(float3 color, float3 normalWS, float3 positionWS)
{
    if (_ArtView == 0 || _ArtView == 3) return color;
    float2 masks = ArtMasksWS(normalWS);
    if (_ArtView == 1) return masks.xxx;
    if (_ArtView == 2) return masks.yyy;
    float cast = ArtCastMask(positionWS);
    return (_ArtView == 5 ? cast * masks.y : cast).xxx;
}

// Only take over lilToon's diffuse shadow reception while painting the cast layer.
#define BEFORE_SHADOW float artAttenuation = fd.attenuation; if (_ArtView == 3 && _CastEnabled > 0 && _CastOpacity > 0) fd.attenuation = 1.0;
#define BEFORE_RIMSHADE fd.attenuation = artAttenuation; fd.col.rgb = ArtComposite(fd.col.rgb, fd.albedo, fd.N, fd.positionWS);
#define BEFORE_OUTPUT fd.col.rgb = ArtDebug(fd.col.rgb, fd.N, fd.positionWS);

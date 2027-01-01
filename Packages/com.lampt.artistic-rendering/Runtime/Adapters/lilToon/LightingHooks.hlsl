float2 ArtMasksWS(
    float3 normalWS,
    float3 positionWS,
    float3 viewWS,
    float2 uv
)
{
    float3 L = ArtMainLightDirection();

    float2 masks = ArtSurfaceMasks(
        normalWS,
        L,
        _FormThreshold,
        _FormSoftness
    );

    if (_ASEEnabled > 0.5)
    {
        // UV와 위치 변화량으로 머리카락 결 방향 추출
        float3 dpdx = ddx(positionWS);
        float3 dpdy = ddy(positionWS);

        float2 duvdx = ddx(uv);
        float2 duvdy = ddy(uv);

        float det = duvdx.x * duvdy.y
                  - duvdx.y * duvdy.x;

        float3 T = (dpdy * duvdx.x
                  - dpdx * duvdy.x) * sign(det);

        T -= normalWS * dot(normalWS, T);

        if (abs(det) > 1e-10 && dot(T, T) > 1e-12)
        {
            T = normalize(T);

            masks.y = ASE_Calculate(
                masks.y,
                normalWS,
                T,
                L,
                viewWS,
                uv.x,
                12.0, // Frequency
                0.35, // Amplitude
                0.65, // Roughness T
                0.22, // Roughness B
                0.25, // Threshold
                0.025, // Softness
                1.0 // Strength
            );
        }
    }

    return masks;
}

float3 ArtDiffuse(float3 original, float3 albedo, float3 normalWS, float3 positionWS, float3 viewWS, float2 uv)
{
    if (_ArtView != 3 || (_DirectEnabled == 0 && _FormEnabled == 0)) return original;
    float3 key = ArtMainLightColor();
    float2 masks = ArtMasksWS(normalWS, positionWS, viewWS, uv);
    ArtLayerParams directLayer = { _DirectColor.rgb, _DirectIntensity, _DirectInfluence, _DirectBlend, _DirectEnabled, _DirectOpacity };
    ArtLayerParams formLayer = { _FormColor.rgb, _FormIntensity, _FormInfluence, _FormBlend, _FormEnabled, _FormOpacity };
    return ArtDiffuseColor(original, albedo, key, masks, directLayer, formLayer);
}

float ArtCastMask(float3 positionWS)
{
    float visibility, fade;
    if (!ArtReadMainShadow(positionWS, visibility, fade)) return 0.0;
    return ArtCastCoverage(visibility, _CastThreshold, _CastSoftness, fade);
}

float3 ArtComposite(float3 original, float3 albedo, float3 normalWS, float3 positionWS, float3 viewWS, float2 uv)
{
    float3 baseColor = ArtDiffuse(original, albedo, normalWS, positionWS, viewWS, uv);
    if (_ArtView != 3 || _CastEnabled == 0 || _CastOpacity <= 0) return baseColor;
    float mask = ArtCastMask(positionWS);
    ArtLayerParams castLayer = { _CastColor.rgb, _CastIntensity, _CastInfluence, _CastBlend, _CastEnabled, _CastOpacity };
    return ArtCastColor(baseColor, albedo, mask, ArtMainLightColor(), castLayer);
}

float3 ArtDebug(
    float3 color,
    float3 normalWS,
    float3 positionWS,
    float3 viewWS,
    float2 uv
)
{
    if (_ArtView == 0 || _ArtView == 3) return color;

    float2 masks = ArtMasksWS(normalWS, positionWS, viewWS, uv);

    if (_ArtView == 1) return masks.xxx;
    if (_ArtView == 2) return masks.yyy;

    float cast = ArtCastMask(positionWS);

    return ArtCastPreview(cast, masks.y, _ArtView == 5);
}

// Only take over lilToon's diffuse shadow reception while painting the cast layer.
#define BEFORE_SHADOW float artAttenuation = fd.attenuation; if (_ArtView == 3 && _CastEnabled > 0 && _CastOpacity > 0) fd.attenuation = 1.0;
#define BEFORE_RIMSHADE \
    fd.attenuation = artAttenuation; \
    fd.col.rgb = ArtComposite( \
        fd.col.rgb, fd.albedo, fd.N, \
        fd.positionWS, fd.V, fd.uv0);

#define BEFORE_OUTPUT \
    fd.col.rgb = ArtDebug( \
        fd.col.rgb, fd.N, \
        fd.positionWS, fd.V, fd.uv0);

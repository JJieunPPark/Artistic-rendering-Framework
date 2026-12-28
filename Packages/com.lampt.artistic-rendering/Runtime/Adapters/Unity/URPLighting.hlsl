float3 ArtMainLightDirection()
{
    return GetMainLight().direction;
}

float3 ArtMainLightColor()
{
    return GetMainLight().color;
}

// A missing shadow variant must bypass coverage remapping entirely.
bool ArtReadMainShadow(float3 positionWS, out float visibility, out float fade)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    visibility = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
    fade = GetMainLightShadowFade(positionWS);
    return true;
#else
    visibility = 1.0;
    fade = 0.0;
    return false;
#endif
}

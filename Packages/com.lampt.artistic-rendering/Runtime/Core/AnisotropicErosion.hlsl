#ifndef LAMPT_ANISOTROPIC_EROSION_INCLUDED
#define LAMPT_ANISOTROPIC_EROSION_INCLUDED

float3 ASE_ProceduralNormal(
    float3 N,
    float3 B,
    float u,
    float frequency,
    float amplitude
)
{
    float phase = u * frequency * 6.2831853;
    float slope = cos(phase) * amplitude;

    return normalize(N - B * slope);
}

float ASE_Distribution(
    float3 N,
    float3 T,
    float3 B,
    float3 H,
    float roughnessT,
    float roughnessB
)
{
    float x = dot(T, H) / max(roughnessT, 0.001);
    float y = dot(B, H) / max(roughnessB, 0.001);
    float z = dot(N, H);

    float q = x*x + y*y + z*z;

    return step(0.0001, z) *
           saturate(rcp(max(q*q, 0.000001)));
}

float ASE_Erode(
    float baseShadow,
    float distribution,
    float threshold,
    float softness,
    float strength
)
{
    softness = max(softness, 0.0001);

    float eraseMask = smoothstep(
        threshold - softness,
        threshold + softness,
        distribution
    );

    return baseShadow *
           (1.0 - eraseMask * saturate(strength));
}

float ASE_Calculate(
    float baseShadow,
    float3 N,
    float3 T,
    float3 L,
    float3 V,
    float u,

    float frequency,
    float amplitude,
    float roughnessT,
    float roughnessB,
    float threshold,
    float softness,
    float strength
)
{
    // 1. 접선 좌표계 구성
    N = normalize(N);
    T = normalize(T - N * dot(N, T));

    float3 B = normalize(cross(N, T));

    // 2. 가상 요철 생성
    float3 Np = ASE_ProceduralNormal(
        N, B, u, frequency, amplitude
    );

    // 3. 변형된 법선에 맞춰 좌표계 재구성
    float3 Tp = normalize(T - Np * dot(Np, T));
    float3 Bp = normalize(cross(Np, Tp));

    // 4. Half Vector 계산
    float3 h = normalize(L) + normalize(V);
    float3 H = h * rsqrt(max(dot(h, h), 0.000001));

    // 5. 이방성 분포 계산
    float distribution = ASE_Distribution(
        Np, Tp, Bp, H,
        roughnessT, roughnessB
    );

    // 6. 그림자 침식
    return ASE_Erode(
        baseShadow,
        distribution,
        threshold,
        softness,
        strength
    );
}

#endif

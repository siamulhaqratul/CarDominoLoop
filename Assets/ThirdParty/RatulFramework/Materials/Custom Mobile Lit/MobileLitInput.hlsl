#ifndef MOBILE_LIT_INPUT_INCLUDED
#define MOBILE_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

// SRP Batcher requires ALL properties declared, even unused ones
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _DetailAlbedoMap_ST;
    half4  _BaseColor;
    half4  _SpecColor;
    half4  _EmissionColor;
    half   _Cutoff;
    half   _Smoothness;
    half   _Metallic;
    half   _BumpScale;
    half   _Parallax;
    half   _OcclusionStrength;
    half   _ClearCoatMask;
    half   _ClearCoatSmoothness;
    half   _DetailAlbedoMapScale;
    half   _DetailNormalMapScale;
    half   _Surface;
    half   _Saturation;
    half   _ZVisibility;
    float  _ZBoundsMin;
    float  _ZBoundsMax;
CBUFFER_END

TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

half SampleOcclusion(float2 uv)
{
#ifdef _OCCLUSIONMAP
    half occ = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uv).g;
    return LerpWhiteTo(occ, _OcclusionStrength);
#else
    return half(1.0);
#endif
}

inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    outSurfaceData = (SurfaceData)0;

    half4 albedoAlpha = SampleAlbedoAlpha(uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
    outSurfaceData.alpha    = Alpha(albedoAlpha.a, _BaseColor, _Cutoff);
    outSurfaceData.albedo   = AlphaModulate(albedoAlpha.rgb * _BaseColor.rgb, outSurfaceData.alpha);
    outSurfaceData.metallic = _Metallic;
    outSurfaceData.specular = half3(0, 0, 0);
    outSurfaceData.smoothness = _Smoothness;
    outSurfaceData.normalTS   = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
    outSurfaceData.occlusion  = SampleOcclusion(uv);
    outSurfaceData.emission   = SampleEmission(uv, _EmissionColor.rgb, TEXTURE2D_ARGS(_EmissionMap, sampler_EmissionMap));
    outSurfaceData.clearCoatMask       = half(0.0);
    outSurfaceData.clearCoatSmoothness = half(0.0);
}

#endif

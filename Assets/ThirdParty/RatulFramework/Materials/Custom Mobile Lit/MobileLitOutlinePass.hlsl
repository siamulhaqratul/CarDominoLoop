#ifndef MOBILE_LIT_OUTLINE_PASS_INCLUDED
#define MOBILE_LIT_OUTLINE_PASS_INCLUDED

#include "MobileLitInput.hlsl"

// Outline modes
#define OUTLINE_NONE            0
#define OUTLINE_ALL             1
#define OUTLINE_VISIBLE         2
#define OUTLINE_HIDDEN          3
#define OUTLINE_AND_SILHOUETTE  4
#define OUTLINE_SILHOUETTE      5

struct OutlineAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct OutlineVaryings
{
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

float4 OutlineClipPos(float4 positionOS, float3 normalOS, float widthPixels)
{
    float4 clipPos  = TransformObjectToHClip(positionOS.xyz);
    float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, mul((float3x3)UNITY_MATRIX_M, normalOS));
    float2 offset   = normalize(normalCS.xy) * (widthPixels / _ScreenParams.xy) * clipPos.w * 2.0;
    clipPos.xy     += offset;
    return clipPos;
}

OutlineVaryings OutlinePassVertex(OutlineAttributes input)
{
    OutlineVaryings output = (OutlineVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = OutlineClipPos(input.positionOS, input.normalOS, _OutlineWidth);
    return output;
}

half4 OutlinePassFragment(OutlineVaryings input) : SV_Target
{
    return _OutlineColor;
}

#endif

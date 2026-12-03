Shader "Custom/CarPaint"
{
    Properties
    {
        [MainColor] _PaintColor("Paint Color", Color) = (1, 0.435, 0.682, 1)
        _DarkColor("Dark Color (tyres, side glass)", Color) = (0.07, 0.075, 0.1, 1)
        _WhiteColor("White Color (windshield, lights, hubs)", Color) = (0.97, 0.97, 0.97, 1)

        _PaintSmoothness("Paint Smoothness", Range(0, 1)) = 0.62
        _GlassSmoothness("Glass Smoothness", Range(0, 1)) = 0.9
        _MatteSmoothness("Matte Smoothness", Range(0, 1)) = 0.2
        _SpecularStrength("Specular Strength", Range(0, 1)) = 0.35
        _RimStrength("Rim Strength", Range(0, 1)) = 0.18
        _AmbientBoost("Ambient Boost", Range(0, 2)) = 1.0

        [HDR] _FlashColor("Flash Color", Color) = (0, 0, 0, 0)

        [Toggle(_USE_TEXTURE)] _UseTexture("Use Texture (final art)", Float) = 0
        [MainTexture] _BaseMap("Albedo (final art)", 2D) = "white" {}
        _PaintMask("Paint Mask (R = paintable)", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _PaintColor;
            float4 _DarkColor;
            float4 _WhiteColor;
            float _PaintSmoothness;
            float _GlassSmoothness;
            float _MatteSmoothness;
            float _SpecularStrength;
            float _RimStrength;
            float _AmbientBoost;
            float4 _FlashColor;
            float4 _BaseMap_ST;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_PaintMask); SAMPLER(sampler_PaintMask);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local _USE_TEXTURE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                // Vertex color regions: R = paint, G = dark, B = white, A = glossy (glass)
                half3 regions = input.color.rgb;
                half glossy = input.color.a;

            #if defined(_USE_TEXTURE)
                half3 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half paintMask = SAMPLE_TEXTURE2D(_PaintMask, sampler_PaintMask, input.uv).r;
                half3 albedo = texColor * lerp(half3(1, 1, 1), _PaintColor.rgb, paintMask);
                half smoothness = lerp(_MatteSmoothness, _PaintSmoothness, paintMask);
            #else
                half3 albedo = regions.r * _PaintColor.rgb + regions.g * _DarkColor.rgb + regions.b * _WhiteColor.rgb;
                half smoothness = regions.r * _PaintSmoothness + (1.0h - regions.r) * _MatteSmoothness;
                smoothness = lerp(smoothness, _GlassSmoothness, glossy);
            #endif

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;

                // Soft wrapped diffuse keeps the candy look on the shadowed side
                half ndl = dot(normalWS, mainLight.direction);
                half wrapped = saturate((ndl + 0.35h) / 1.35h);
                half3 diffuse = albedo * mainLight.color * wrapped * atten;

                half3 ambient = albedo * SampleSH(normalWS) * _AmbientBoost;

                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                half specPower = exp2(10.0h * smoothness + 1.0h);
                half spec = pow(saturate(dot(normalWS, halfDir)), specPower) * smoothness * _SpecularStrength;
                half3 specular = mainLight.color * spec * atten;

                half rim = pow(1.0h - saturate(dot(normalWS, viewDirWS)), 3.0h) * _RimStrength;

                half3 color = diffuse + ambient + specular + rim.xxx + _FlashColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

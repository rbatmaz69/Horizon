// The detailed plants around the camera. See NearFieldRenderer for who draws them and when.
//
// Vertex colour is a set of masks here and not a colour, because one mesh is every tone of its species:
//   r  light that reaches this point, baked: dark under a branch and inside a crown
//   g  1 = leaf (the instance's tint), 0 = whatever the plant is made of underneath (_PlantBase)
//   b  how light this facet is against its neighbours, 0.5 being neutral
//   a  the wind mask, inverted, exactly as everywhere else
Shader "Horizon/Plant"
{
    Properties
    {
        _Smoothness("Smoothness", Range(0,1)) = 0.06
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HorizonCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Smoothness;
            float _Cull;
        CBUFFER_END

        float4 _PlantBase;

        UNITY_INSTANCING_BUFFER_START(Plants)
            UNITY_DEFINE_INSTANCED_PROP(float4, _PlantTint)
        UNITY_INSTANCING_BUFFER_END(Plants)
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 colour     : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  albedo     : TEXCOORD2; // a = leaf
                half4  light      : TEXCOORD3; // rgb = ambient, a = baked occlusion
                float  fogFactor  : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 positionWS = HorizonSway(TransformObjectToWorld(input.positionOS.xyz), input.colour.a);
                half3 tint = UNITY_ACCESS_INSTANCED_PROP(Plants, _PlantTint).rgb;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.albedo.rgb = lerp(_PlantBase.rgb, tint, input.colour.g) * (0.72 + 0.56 * input.colour.b);
                output.albedo.a = input.colour.g;
                output.light = half4(SampleSH(output.normalWS), input.colour.r);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half occlusion = input.light.a;

                SurfaceData surface = (SurfaceData)0;
                // The sun is held back a little as well as the ambient. Occlusion that only touches the
                // ambient is invisible at noon, which is when a crown most needs an inside.
                surface.albedo = input.albedo.rgb * lerp(0.7h, 1.0h, occlusion);
                surface.alpha = 1.0h;
                surface.smoothness = _Smoothness;
                // Only part of the way down, because the albedo above has already taken its share. At night the
                // ambient is all the light there is, and paying twice for it turned a wood into a cut-out.
                surface.occlusion = lerp(0.8h, 1.0h, occlusion);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = SafeNormalize(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fogFactor;
                lighting.bakedGI = input.light.rgb;
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);

                Light sun = GetMainLight(lighting.shadowCoord);

                // URP multiplies the sun by a per-object flag, and an object drawn outside the ordinary
                // renderer path can arrive with that flag at nought: every plant in the frame lit by the
                // ambient alone, next to a hillside in full sun. There is one sun and it shines on
                // everything, so what the flag took away is put back.
                colour.rgb += surface.albedo * 0.96h * sun.color
                    * (saturate(dot(lighting.normalWS, sun.direction)) * sun.shadowAttenuation
                       * (1.0h - saturate(sun.distanceAttenuation)));

                half through = saturate(dot(-lighting.viewDirectionWS, sun.direction) * 0.6h + 0.4h);
                half back = saturate(0.35h - dot(lighting.normalWS, sun.direction));
                colour.rgb += surface.albedo * sun.color
                    * (through * through * back * lerp(0.35h, 1.0h, sun.shadowAttenuation) * 0.55h
                       * input.albedo.a * step(0.5h, input.albedo.a));

                colour.rgb = MixFog(HorizonMist(colour.rgb, input.positionWS), input.fogFactor);
                return colour;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 colour     : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = HorizonSway(TransformObjectToWorld(input.positionOS.xyz), input.colour.a);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma target 3.0
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 colour     : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(
                    HorizonSway(TransformObjectToWorld(input.positionOS.xyz), input.colour.a));
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

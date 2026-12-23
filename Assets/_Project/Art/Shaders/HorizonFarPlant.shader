// The woods as they stand beyond the near field: the same light as Horizon/VertexTintLit, from a third of
// the vertices.
//
// Flat shading wants a normal per face, and a normal per vertex means that no two triangles can share one.
// Forty million vertices of that were two thirds of the app and of the memory it took. The face is worked
// out in the fragment instead, so a corner is stored once: place, colour and the way to its own trunk, in
// sixteen bytes. VegetationMeshBuffer.ToFarMesh writes them. Its places are fractions of the tile, and the
// transform it hangs on puts them back.
Shader "Horizon/FarPlant"
{
    Properties
    {
        _BaseColor("Base Colour", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.1
        _Metallic("Metallic", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0

            // The keywords that actually matter on a mobile forward renderer with one shadowed
            // directional light and baked lightmaps. Leaving them out does not make the shader smaller,
            // it makes it silently ignore the lighting the rest of the world is using.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HorizonCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 colour     : COLOR;
                float2 toTrunk    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 fromEye     : TEXCOORD1;
                float4 colour      : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);

                float3 swayed = HorizonSway(position.positionWS, input.colour.a);

                output.positionCS = HorizonNearSwap(
                    TransformWorldToHClip(swayed), position.positionWS, input.toTrunk);
                output.positionWS = swayed;
                output.fromEye = swayed - GetCameraPositionWS();
                output.colour = input.colour;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                SurfaceData surface = (SurfaceData)0;

                // The face this pixel is on, from how the position changes across it: exact, because a triangle
                // is flat. From the eye and not from the world's origin, which is thirteen kilometres off and
                // would leave millimetres of a float to take a difference of.
                float3 normal = normalize(cross(ddy(input.fromEye), ddx(input.fromEye)));

                // Which way round a derivative runs depends on the graphics API. What is drawn faces the eye.
                normal = dot(normal, input.fromEye) > 0.0 ? -normal : normal;

                // Dark underneath. The baked shade cannot carry it: two faces that share a corner share its colour.
                surface.albedo = _BaseColor.rgb * input.colour.rgb * lerp(0.72h, 1.0h, saturate(normal.y + 1.0));
                surface.alpha = 1.0h;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0h;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fogFactor;
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);

                // Leaves let light through. Only what sways is a leaf.
                half leaf = saturate((1.0h - input.colour.a) * 6.0h);
                if (leaf > 0.0h)
                {
                    Light sun = GetMainLight(lighting.shadowCoord);
                    half through = saturate(dot(-lighting.viewDirectionWS, sun.direction) * 0.6h + 0.4h);
                    half back = saturate(0.35h - dot(lighting.normalWS, sun.direction));
                    colour.rgb += surface.albedo * sun.color
                                * (through * through * back * lerp(0.35h, 1.0h, sun.shadowAttenuation) * 0.55h * leaf);
                }
                colour.rgb = MixFog(HorizonMist(colour.rgb, input.positionWS), input.fogFactor);

                return colour;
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
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "HorizonCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;


            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                // Read here only so the shadow can sway with the tree. Without it the wind moves the
                // canopy and leaves its shadow standing, which is worse than no wind at all.
                float4 colour     : COLOR;
                float2 toTrunk    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowVaryings ShadowVertex(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = HorizonSway(
                    TransformObjectToWorld(input.positionOS.xyz), input.colour.a);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif

                // ApplyShadowBias hands back a nudged *world* position, not a clip one — the bias is what
                // stops a surface shadowing itself into acne, and it is applied before the projection
                // rather than after it.
                //
                // There is no normal here to bias along, so it is all along the light.
                positionWS = ApplyShadowBias(positionWS - toLight * 0.12, toLight, toLight);
                output.positionCS = TransformWorldToHClip(positionWS);

                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = HorizonNearSwap(output.positionCS,
                    TransformObjectToWorld(input.positionOS.xyz), input.toTrunk);
                return output;
            }

            half4 ShadowFragment(ShadowVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // URP wants a depth pass for anything that might end up in the depth prepass or a depth texture.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma target 3.0
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HorizonCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            struct DepthAttributes
            {
                float4 positionOS : POSITION;

                // As in the shadow pass: depth has to agree with what was drawn.
                float4 colour     : COLOR;
                float2 toTrunk    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVaryings DepthVertex(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = HorizonSway(
                    TransformObjectToWorld(input.positionOS.xyz), input.colour.a);

                output.positionCS = HorizonNearSwap(TransformWorldToHClip(positionWS),
                    TransformObjectToWorld(input.positionOS.xyz), input.toTrunk);
                return output;
            }

            half4 DepthFragment(DepthVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}

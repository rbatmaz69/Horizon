// Car paint and car glass.
//
// Paint is a coloured base under a clear coat, and the coat is what URP/Lit could not give this project:
// it mirrors the sky, and with no reflection probes the sky reaches a Lit material only through one
// throttled cubemap. Here it comes straight from the colours the dome is drawn with (HorizonCommon.hlsl),
// so a bonnet carries the hour. Glass is the same surface with no base colour worth the name and an alpha.
Shader "Horizon/CarPaint"
{
    Properties
    {
        _BaseColor("Base Colour", Color) = (1,1,1,1)
        // Alpha is whether there is one. Which triangles are roof is in the mesh: CarModels.MarkRoof.
        _RoofColor("Roof (alpha: two-tone)", Color) = (1,1,1,0)
        _Smoothness("Smoothness", Range(0,1)) = 0.3
        _Metallic("Metallic", Range(0,1)) = 0
        _Coat("Clear Coat", Range(0,1)) = 0.8
        // What the paint turns into where it is seen from the side. Alpha is how much of it.
        _Pearl("Pearl (alpha: how much)", Color) = (1,1,1,0)
        [NoScaleOffset] _Vinyl("Vinyl", 2D) = "black" {}
        _Vinyl1("Vinyl first colour", Color) = (1,1,1,1)
        _Vinyl2("Vinyl second colour", Color) = (0,0,0,1)
        _Vinyl3("Vinyl third colour", Color) = (1,0,0,1)
        // The tail and one over the length, the sill and one over the height.
        _VinylFrame("Vinyl frame", Vector) = (-2,0.25,-0.3,0.7)
        _VinylOn("Vinyl: one over the width, or none", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination Blend", Float) = 0
        [Toggle] _ZWrite("Depth Write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HorizonCommon.hlsl"
        #include "HorizonCar.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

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
            #include "HorizonCarLit.hlsl"

            TEXTURE2D(_Vinyl);
            SAMPLER(sampler_Vinyl);

            // A vinyl is a picture of the car from the side, over a picture of it from above. It is laid on by where
            // on the car a point is, so a bumper bolted on later carries it as well. Red, green and blue are its
            // three colours, and alpha is a number: that one has to be read, so it is turned round on the left.
            half3 HorizonVinyl(half3 paint, float3 at, half3 normal)
            {
                float2 side = float2(at.z - _VinylFrame.x, at.y - _VinylFrame.z) * _VinylFrame.yw;
                float2 plan = float2(side.x, at.x * _VinylOn + 0.5);
                half3 n = abs(normal);
                bool above = n.x < max(n.y, n.z) * 0.95h;
                float2 uv = above ? plan : side;
                float2 dx = above ? ddx(plan) : ddx(side);
                float2 dy = above ? ddy(plan) : ddy(side);
                float2 half2y = float2(1.0, 0.5);
                float2 shift = float2(0.0, above ? 0.0 : 0.5);
                float2 low = float2(0.004, above ? 0.004 : 0.504);
                float2 high = float2(0.996, above ? 0.496 : 0.996);
                float2 turned = float2(!above && at.x < 0.0 ? 1.0 - uv.x : uv.x, uv.y);
                half3 mask = SAMPLE_TEXTURE2D_GRAD(_Vinyl, sampler_Vinyl, clamp(uv * half2y + shift, low, high), dx * half2y, dy * half2y).rgb;
                half number = SAMPLE_TEXTURE2D_GRAD(_Vinyl, sampler_Vinyl, clamp(turned * half2y + shift, low, high), dx * half2y, dy * half2y).a;
                mask = smoothstep(0.36h, 0.64h, mask);
                paint = lerp(paint, _Vinyl1.rgb, mask.r);
                paint = lerp(paint, _Vinyl2.rgb, mask.g);
                paint = lerp(paint, _Vinyl3.rgb, mask.b);
                return lerp(paint, _Vinyl2.rgb, smoothstep(0.36h, 0.64h, number));
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 roof       : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half3  ambient    : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float  roof       : TEXCOORD4;
                float3 positionOS : TEXCOORD5;
                half3  normalOS   : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.ambient = SampleSH(output.normalWS);
                output.roof = input.roof.x;
                output.positionOS = input.positionOS.xyz;
                output.normalOS = input.normalOS;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Half is the edge, wherever in a triangle that falls, and it is one pixel wide.
                half roof = _RoofColor.a * saturate((input.roof - 0.5) / max(fwidth(input.roof), 1e-4) + 0.5);
                half3 normal = SafeNormalize(input.normalWS);
                half3 paint = lerp(_BaseColor.rgb, _RoofColor.rgb, roof);
                half away = 1.0h - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(input.positionWS)));
                paint = lerp(paint, _Pearl.rgb, _Pearl.a * saturate(away * away * 1.6h + away * 0.25h));
                if (_VinylOn > 0.0)
                {
                    paint = HorizonVinyl(paint, input.positionOS, input.normalOS);
                }

                HorizonCarSurface surface = { paint, _Smoothness, _Metallic, _Coat };
                half4 lit = HorizonCarLit(surface, input.positionWS, normal, input.ambient);

                // What glass reflects it does not let through, so a glancing windscreen closes up.
                half alpha = saturate(_BaseColor.a + lit.a);
                return half4(MixFog(lit.rgb, input.fogFactor), alpha);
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVertex(ShadowAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight));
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
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVertex(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}

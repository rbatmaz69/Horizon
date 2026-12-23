// Still opaque and still coloured by the depth WaterTileBuilder baked, because this project has neither a
// depth nor an opaque texture on the phone. What is worked out here is the surface: ripples that lean the
// reflection, the sun broken up on them, and lines of foam walking in to the shore.
//
// uv.x is the depth in metres. Alpha is the wind mask, inverted, as everywhere else.
Shader "Horizon/Water"
{
    Properties
    {
        _BaseColor("Base Colour", Color) = (1,1,1,1)
        [NoScaleOffset] _DetailMap("Ground Detail (R broad, G fine)", 2D) = "grey" {}
        _Ripple("Ripple", Range(0,0.5)) = 0.16
        _Glitter("Sun Glitter", Range(0,20)) = 7
        _Foam("Shore Foam", Range(0,1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HorizonCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Ripple;
            float _Glitter;
            float _Foam;
        CBUFFER_END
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
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 colour     : COLOR;
                float2 depth      : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  colour     : TEXCOORD1;
                float2 depthFog   : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = HorizonSway(TransformObjectToWorld(input.positionOS.xyz), input.colour.a);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.colour = input.colour.rgb * _BaseColor.rgb;
                output.depthFog = float2(input.depth.x, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 at = input.positionWS;
                float depth = input.depthFog.x;
                float2 drift = _HorizonWind.xz * (_Time.y * 0.05) + _Time.y * 0.004;

                half3 slow = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, at.xz * 0.021 + drift).rgb;
                half3 quick = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, at.zx * 0.083 - drift.yx * 1.7).rgb;
                half2 lean = (slow.rg - 0.5h) + (quick.gr - 0.5h);

                half3 normal = normalize(half3(lean.x * _Ripple, 1.0h, lean.y * _Ripple));
                half3 view = GetWorldSpaceNormalizeViewDir(at);
                half facing = saturate(dot(normal, view));

                Light sun = GetMainLight(TransformWorldToShadowCoord(at));
                half3 light = sun.color * sun.shadowAttenuation;
                half3 lit = light * saturate(dot(normal, sun.direction)) + SampleSH(normal);

                // Patches of wind on the water, or a kilometre of it is one tone.
                half3 colour = input.colour * (0.84h + 0.32h * slow.r) * lit;

                half grazing = 1.0h - facing;
                half g2 = grazing * grazing;
                half fresnel = 0.03h + 0.62h * g2 * g2 * grazing;
                half3 bounce = reflect(-view, normal);
                bounce.y = abs(bounce.y);
                colour = lerp(colour, HorizonReflectedSky(bounce), fresnel);

                // The sun, on ripples steeper than the ones that carry the sky, so it falls to pieces.
                half3 steep = normalize(half3(lean.x * 0.55h, 1.0h, lean.y * 0.55h));
                half spark = pow(saturate(dot(steep, SafeNormalize(sun.direction + view))), 340.0h);
                colour += light * spark * _Glitter;

                // Foam: three lines of it at different depths, all moving in, all broken.
                half shore = saturate(1.0 - depth / 1.9);
                half wave = sin(depth * 5.2 + _Time.y * 0.7 + slow.r * 7.0);
                half foam = smoothstep(0.72h, 0.92h, wave) * smoothstep(0.42h, 0.56h, quick.g) * shore;
                foam = max(foam, smoothstep(0.22, 0.05, depth + (quick.r - 0.5h) * 0.3));
                colour = lerp(colour, half3(0.86h, 0.89h, 0.88h) * lit, foam * _Foam);

                return half4(MixFog(HorizonMist(colour, at), input.depthFog.y), 1.0h);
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
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma target 3.0

            float4 DepthVertex(float4 positionOS : POSITION, float4 colour : COLOR) : SV_POSITION
            {
                return TransformWorldToHClip(HorizonSway(TransformObjectToWorld(positionOS.xyz), colour.a));
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}

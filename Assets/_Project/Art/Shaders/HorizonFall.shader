// Falling water. uv.y is metres down the fall, so it runs at one speed whatever the sheet is shaped like.
// Vertex red is how fast it moves, green how white it is, blue the basin's calm.
Shader "Horizon/Fall"
{
    Properties
    {
        [NoScaleOffset] _DetailMap("Ground Detail (R broad, G fine)", 2D) = "grey" {}
        _Speed("Metres a second", Float) = 6
        _Deep("Water", Color) = (0.16, 0.33, 0.36, 1)
        _White("Foam", Color) = (0.90, 0.95, 0.97, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Name "Fall"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HorizonCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Speed;
                half4 _Deep;
                half4 _White;
            CBUFFER_END

            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  colour     : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float3 uvFog      : TEXCOORD2;
                half3  colour     : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uvFog = float3(input.uv, ComputeFogFactor(output.positionCS.z));
                output.colour = input.colour.rgb;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.uvFog.xy;
                half moving = input.colour.r;
                float time = fmod(_Time.y, 600.0);

                // Two sheets at different speeds, pulled out long in the way they fall.
                float2 down = float2(uv.x * 0.42, uv.y * 0.055 - time * _Speed * 0.055 * moving);
                half slow = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, down).r;
                half quick = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, down * float2(2.3, 1.7) + 0.37).g;
                half2 drift = half2(sin(time * 0.6 + uv.x * 1.9), cos(time * 0.5 + uv.y * 1.7)) * 0.02h;
                half ripple = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv * 0.16 + drift + time * 0.01).g;

                half threads = lerp(ripple, slow * 0.55h + quick * 0.45h, moving);
                half white = saturate(input.colour.g * 1.15h + (threads - 0.5h) * 2.4h - 0.12h);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 normal = SafeNormalize(input.normalWS);

                // Light goes through it, so its dark side is not dark.
                half3 lit = sun.color * sun.shadowAttenuation * (saturate(dot(normal, sun.direction)) * 0.7h + 0.3h)
                          + SampleSH(normal) * 1.1h;

                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 deep = lerp(_Deep.rgb * lit, HorizonReflectedSky(reflect(-view, normal)), 0.22h);
                half3 colour = lerp(deep, _White.rgb * lit, white);
                colour = HorizonMist(colour, input.positionWS);
                return half4(MixFog(colour, input.uvFog.z), 1.0h);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Speed;
                half4 _Deep;
                half4 _White;
            CBUFFER_END

            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack Off
}

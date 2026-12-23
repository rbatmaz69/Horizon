// The dark that lies under a car. The sun's shadow starts a hand's width away from a tyre, because the shadow
// map needs a bias, and at dusk there is hardly any: without this every car hangs over the road.
//
// It multiplies what is already there, so it needs no colour to match and cannot be seen at night.
Shader "Horizon/ContactShade"
{
    Properties
    {
        _BaseColor("Shade", Color) = (0.24,0.22,0.25,1)
        _Strength("Strength", Range(0,1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend Zero SrcColor
            ZWrite Off
            Offset -2, -4

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Strength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  place      : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                // Without fog, as in the garage, the fog's own answer is nought and not one.
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                half clear = ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));
                #else
                half clear = 1;
                #endif
                output.place = half3(input.uv * 2 - 1, clear);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half2 off = 1 - smoothstep(half2(0.50, 0.66), 1, abs(input.place.xy));
                return half4(lerp(half3(1, 1, 1), _BaseColor.rgb, off.x * off.y * _Strength * input.place.z), 1);
            }
            ENDHLSL
        }
    }
}

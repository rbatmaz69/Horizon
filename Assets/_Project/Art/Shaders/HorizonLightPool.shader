// Light lying on the ground: what a street lamp throws on the road, and a canopy on its forecourt.
//
// Added to whatever is under it, so it has no edge and no colour of its own to match. It used to be an
// opaque disc that wore the road's asphalt by day; the road was repainted and every lamp in four towns had
// a dark puddle under it. Vertex colour is how much light arrives, eased here so that the rim is soft.
//
// At _BaseColor black the vertices collapse, so by day a pool costs no pixel.
Shader "Horizon/LightPool"
{
    Properties
    {
        _BaseColor("Light", Color) = (0.5,0.36,0.18,1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Offset -2, -4

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 colour     : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  colour     : TEXCOORD0;
                half   air        : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                // Half an alpha is a sign's glow, which has a colour of its own and none of the lamps'.
                output.colour = half4(input.colour.rgb, step(0.3, input.colour.a) * step(input.colour.a, 0.7));
                output.air = ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));
                if (_BaseColor.r + _BaseColor.g + _BaseColor.b < 0.001)
                {
                    output.positionCS = float4(0, 0, 0, 0);
                }

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 light = input.colour.rgb;
                half3 lamp = lerp(_BaseColor.rgb, _BaseColor.r * 0.9h, input.colour.a);
                return half4(lamp * light * light * (3 - 2 * light) * input.air, 0);
            }
            ENDHLSL
        }
    }
}

// Rubber on the road and ruts beside it. See TyreMarks.
//
// Multiplied into what is under it, so a mark is a darker road and not a grey strip: it keeps the paint, the
// wet sheen and the shadow it lies in. Vertex alpha is how strong it is, x runs across it and y is when it
// was laid.
Shader "Horizon/TyreMark"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -3

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _HorizonMarkTime;
            float _HorizonMarkLife;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  colour     : COLOR;
                float2 across     : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  colour     : COLOR;
                half   across     : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);

                float age = saturate((_HorizonMarkTime - input.across.y) / max(_HorizonMarkLife, 0.01));
                half fade = (half)(1.0 - age * age);
                half air = ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));

                output.colour = half4(input.colour.rgb, input.colour.a * fade * air);
                output.across = input.across.x;
                if (output.colour.a < 0.004)
                {
                    output.positionCS = float4(0, 0, 0, 0);
                }

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half edge = 1 - smoothstep(0.55, 1.0, abs(input.across));

                // Two darker bands: a tyre stands on its shoulders.
                half band = 0.8 + 0.2 * smoothstep(0.15, 0.6, abs(input.across));
                return half4(lerp(half3(1, 1, 1), input.colour.rgb, input.colour.a * edge * band), 1);
            }
            ENDHLSL
        }
    }
}

// The windows of every building.
//
// By day a pane is a dark thing with the sky in it, and the sky comes from the colours the dome is drawn
// with (HorizonCommon.hlsl), so a tower carries the hour. After dusk TownLights swaps to a second material
// on this same shader with _Lit at one, and each pane glows in the tone on its own vertices.
//
// Vertex colour: rgb is that tone, with whatever shade was baked over it. Alpha is whether anybody lives
// behind it: nought is a window that stays dark, which is how lit and unlit glass share one draw call.
// See VegetationMeshBuffer.Glaze. Half is a neon tube, which burns in its vertices' own colour.
Shader "Horizon/Glass"
{
    Properties
    {
        _BaseColor("Light Behind The Glass", Color) = (1.5,1.3,0.9,1)
        _GlassColor("Glass", Color) = (0.055,0.070,0.085,1)
        _Lit("Lit", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        // No shadow and no depth pass: a pane stands on a closed wall that casts both.
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HorizonCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GlassColor;
                float _Lit;
            CBUFFER_END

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
                half4  colour     : TEXCOORD2;
                half3  ambient    : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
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
                output.colour = input.colour;
                output.ambient = SampleSH(output.normalWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = SafeNormalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half facing = saturate(dot(normal, view));
                half away = 1.0h - facing;
                half mirror = 0.16h + 0.62h * away * away * away;

                half3 bounce = reflect(-view, normal);
                half3 sky = HorizonReflectedSky(bounce);

                // Below the skyline a window has the street in it, and the houses across it, which are a good
                // deal lighter than the bare road a bonnet sees.
                sky = max(sky, _HorizonSkyHorizon.rgb * 0.40h * lerp(1.0h, 0.12h, saturate(_HorizonShelter)));

                Light sun = GetMainLight();
                half glint = pow(saturate(dot(bounce, sun.direction)), 220.0h) * 2.2h;

                half3 colour = _GlassColor.rgb * (input.ambient + sun.color * saturate(dot(normal, sun.direction)) * 0.5h);
                colour = lerp(colour, sky, mirror) + sun.color * glint;

                half neon = step(0.3h, input.colour.a) * step(input.colour.a, 0.7h);
                half home = _Lit * input.colour.a * (1.0h - neon);
                colour = lerp(colour, _BaseColor.rgb * input.colour.rgb, home * 0.94h);
                colour = lerp(colour, input.colour.rgb * lerp(0.55h, 1.75h, _Lit), neon);

                colour = MixFog(HorizonMist(colour, input.positionWS), input.fogFactor);
                return half4(colour, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

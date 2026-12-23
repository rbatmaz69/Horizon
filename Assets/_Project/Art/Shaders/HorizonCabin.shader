// The inside of a car, whole: one mesh, one material, one draw call.
//
// The colour of a part and the shade of the corner it stands in are in the vertex colour's rgb, as cockpit.py
// wrote them, and what it is made of is in the alpha: 1 matt, 0.75 satin, 0.5 metal, 0 lit from within. Between
// 0.80 and 0.97 it is cloth or a door card, matt, and the alpha is the shade: that is what a chosen colour goes on.
//
// The sun does not come from the shadow map. The car's own body lies between it and every seat, and at thirteen
// centimetres a texel what would arrive in here is blotches. The map is asked once, over the roof, whether the
// car stands in the shade, and every surface takes a third of the sun or none of it.
Shader "Horizon/Cabin"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "HorizonCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Unused;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            // The brow over the instruments reaches past the foot of the glass, and rain does not fall on it.
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _HorizonHeadlights;
            half4 _HorizonCabinTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  colour     : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  colour     : TEXCOORD2;
                half3  ambient    : TEXCOORD3;
                half   sun        : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.colour = input.colour;
                output.ambient = SampleSH(output.normalWS);

                half sun = 1;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    float3 over = TransformObjectToWorld(float3(0, 0, 0)) + float3(0, 2.4, 0);
                    sun = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        float3 at = over + float3(i < 2 ? -0.7 : 0.7, 0, (i & 1) ? -0.7 : 0.7);
                        sun += 0.25h * MainLightRealtimeShadow(TransformWorldToShadowCoord(at));
                    }
                #endif
                output.sun = sun;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 base = SRGBToLinear(input.colour.rgb) * 0.96h + 0.012h;
                half kind = input.colour.a;
                if (kind > 0.785h && kind < 0.985h && _HorizonCabinTint.a > 0.5h)
                {
                    base = SRGBToLinear(_HorizonCabinTint.rgb * saturate((kind - 0.80h) / 0.17h)) * 0.96h + 0.012h;
                }

                half3 normal = SafeNormalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half dark = saturate(_HorizonHeadlights);

                // What the instruments give away at night: enough to see that there is a dashboard.
                half3 light = input.ambient * 1.5h + sun.color * (0.10h * input.sun) + half3(0.050, 0.034, 0.020) * dark;
                half3 direct = sun.color * (input.sun * 0.38h);
                half3 colour = base * (light + direct * saturate(dot(normal, sun.direction)));

                if (kind < 0.25h)
                {
                    colour = base * lerp(light * 1.3h + direct * 0.5h + 0.05h, half3(1.25, 0.98, 0.66), dark);
                }
                else if (kind < 0.785h)
                {
                    half metal = kind < 0.62h ? 1.0h : 0.0h;
                    half grazing = 1.0h - saturate(dot(normal, view));
                    half3 mirrored = HorizonReflectedSky(reflect(-view, normal));
                    half3 share = lerp(0.03h + 0.25h * grazing * grazing * grazing, base * 0.55h, metal);
                    colour = colour * (1.0h - 0.5h * metal) + mirrored * share;
                    half nh = saturate(dot(normal, SafeNormalize(sun.direction + view)));
                    colour += direct * pow(nh, 60.0h) * (0.25h + metal);
                }

                return half4(colour, 1);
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
            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

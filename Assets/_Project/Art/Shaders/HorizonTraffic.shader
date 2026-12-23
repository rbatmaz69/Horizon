// An ambient car, whole: paint, glass, tyres and lamps in one mesh, one material and one draw call.
//
// What a triangle is made of is in its vertex colour's alpha, and its own colour in the rgb (see
// CarModels.TrafficBody, which writes both). What the car is doing is in the renderer's user value, one uint
// TrafficDirector sets: twelve bits of wheel angle, then brake, left and right. Whether it is dark is
// _HorizonHeadlights, which is TownLights' business and the same for every car.
Shader "Horizon/Traffic"
{
    Properties
    {
        _BaseColor("Paint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.35
        _Metallic("Metallic", Range(0,1)) = 0.1
        _Coat("Clear Coat", Range(0,1)) = 0.7

        // Unused here, and declared because the material block is shared with Horizon/CarPaint.
        [HideInInspector] _RoofColor("Roof", Color) = (1,1,1,0)
        [HideInInspector] _SrcBlend("Source Blend", Float) = 1
        [HideInInspector] _DstBlend("Destination Blend", Float) = 0
        [HideInInspector] _ZWrite("Depth Write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HorizonCommon.hlsl"
        #include "HorizonCar.hlsl"

        // CarModels.TrafficPart, in its order.
        #define PART_PAINT 0
        #define PART_MATT 1
        #define PART_METAL 2
        #define PART_GLASS 3
        #define PART_TYRE 4
        #define PART_RIM 5
        #define PART_HEAD 6
        #define PART_TAIL 7
        #define PART_LEFT 8
        #define PART_RIGHT 9
        #define PART_CARGO 10

        uint TrafficPart(half alpha)
        {
            return (uint)round(alpha * 15.0h);
        }

        // Turns a tyre or a rim about its axle, whose height and place along the car are in axle.
        void TrafficRoll(uint part, float2 axle, uint state, inout float3 position, inout float3 normal)
        {
            if (part != PART_TYRE && part != PART_RIM)
            {
                return;
            }

            float s, c;
            sincos((state & 4095u) * (6.2831853 / 4096.0), s, c);
            float2 arm = position.yz - axle;
            position.yz = axle + float2(arm.x * c - arm.y * s, arm.x * s + arm.y * c);
            normal.yz = float2(normal.y * c - normal.z * s, normal.y * s + normal.z * c);
        }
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HorizonCarLit.hlsl"

            float _HorizonHeadlights;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  colour     : COLOR;
                float2 axle       : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half3  ambient    : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                half4  base       : TEXCOORD4; // a = 1 where the colour is a light and not a surface
                half3  finish     : TEXCOORD5; // smoothness, metallic, coat
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                uint part = TrafficPart(input.colour.a);
                uint state = unity_RendererUserValue;
                float3 position = input.positionOS.xyz;
                float3 normal = input.normalOS;
                TrafficRoll(part, input.axle, state, position, normal);

                output.positionWS = TransformObjectToWorld(position);
                output.normalWS = TransformObjectToWorldNormal(normal);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.ambient = SampleSH(output.normalWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                half4 base = half4(input.colour.rgb, 0);
                half3 finish = half3(0.25, 0, 0.12);

                if (part == PART_PAINT)
                {
                    base.rgb *= _BaseColor.rgb;
                    finish = half3(_Smoothness, _Metallic, _Coat);
                }
                else if (part == PART_CARGO)
                {
                    finish = half3(0.3, 0, 0.25);
                }
                else if (part == PART_METAL || part == PART_RIM)
                {
                    finish = half3(0.55, 0.8, 0.3);
                }
                else if (part >= PART_GLASS && part != PART_TYRE)
                {
                    // Glass, and every lamp while it is out.
                    finish = half3(0.8, 0, 1);

                    bool dark = _HorizonHeadlights > 0.5;
                    if (part == PART_HEAD && dark)
                    {
                        base = half4(2.6, 2.3, 1.75, 1);
                    }
                    else if (part == PART_TAIL && (state & 4096u) != 0u)
                    {
                        base = half4(5.0, 0.07, 0.03, 1);
                    }
                    else if (part == PART_TAIL && dark)
                    {
                        base = half4(1.3, 0.02, 0.01, 1);
                    }
                    else if ((part == PART_LEFT && (state & 8192u) != 0u) || (part == PART_RIGHT && (state & 16384u) != 0u))
                    {
                        base = half4(3.2, 0.72, 0.02, 1);
                    }
                }

                output.base = base;
                output.finish = finish;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                HorizonCarSurface surface = { input.base.rgb, input.finish.x, input.finish.y, input.finish.z };
                half3 lit = HorizonCarLit(surface, input.positionWS, SafeNormalize(input.normalWS), input.ambient).rgb;
                return half4(MixFog(input.base.a > 0.5h ? input.base.rgb : HorizonMist(lit, input.positionWS), input.fogFactor), 1);
            }
            ENDHLSL
        }

        // The wheels do not turn in this one. A ten-sided tyre throws the same shadow at every angle.
        UsePass "Horizon/CarPaint/SHADOWCASTER"

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(float4 positionOS : POSITION, half4 colour : COLOR, float2 axle : TEXCOORD0) : SV_POSITION
            {
                float3 position = positionOS.xyz;
                float3 unused = 0;
                TrafficRoll(TrafficPart(colour.a), axle, unity_RendererUserValue, position, unused);
                return TransformObjectToHClip(position);
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

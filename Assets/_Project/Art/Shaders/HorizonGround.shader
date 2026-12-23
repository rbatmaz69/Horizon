// What the world is made of underfoot: soil, rock and asphalt, with the detail worked out per pixel.
//
// A hillside is triangles twelve metres across and a carriageway is a strip four vertices wide, so a
// vertex colour alone leaves both of them blank from the driver's seat. Everything finer comes out of
// one small tiling texture read in world space (T_GroundDetail: r broad, g fine, b cracks). It costs no
// vertex, no draw call and nothing on disk worth naming, and it cannot repeat every twelve metres the
// way something painted into the marking atlas would.
//
// It stays in this world's idiom on purpose: bands and patches with an edge to them, not photographed
// stone. Far away the mips average all of it to one, and what is left is the flat facet.
//
// The terrain says which triangles are rock in the vertex colour's alpha: 0 is rock, 1 is soil. Nothing
// drawn with this shader sways, so here that channel is free.
Shader "Horizon/Ground"
{
    Properties
    {
        _BaseColor("Base Colour", Color) = (1,1,1,1)
        [NoScaleOffset] _BaseMap("Markings", 2D) = "white" {}
        [NoScaleOffset] _DetailMap("Ground Detail (R broad, G fine, B cracks)", 2D) = "grey" {}
        _Smoothness("Smoothness", Range(0,1)) = 0.1
        [Toggle] _VertexTint("Coloured by its vertices", Float) = 0
        _Soil("Soil", Range(0,1)) = 0
        _Rock("Rock throughout", Range(0,1)) = 0
        _Asphalt("Asphalt", Range(0,1)) = 0
        _RibbonWidth("Carriageway width, 0 = not a marked ribbon", Float) = 0
        _Puddles("Standing water", Range(0,1)) = 0
        [Toggle] _Masonry("Laid stone, uv in metres", Float) = 0

        // The world is a strip of ground along each road, so a hill across a lake can be seen from the
        // side that has none. Drawn one-sided it was its trees and boulders hanging in the air.
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HorizonCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Smoothness;
            float _VertexTint;
            float _Soil;
            float _Rock;
            float _Asphalt;
            float _RibbonWidth;
            float _Puddles;
            float _Masonry;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #define _ENVIRONMENTREFLECTIONS_OFF 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 colour     : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half4  colour     : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                half3  ambient    : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
            };

            half3 Detail(float2 at)
            {
                return SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, at).rgb;
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                // A ribbon has no vertex colours, and what a missing one reads as is the driver's choice.
                output.colour = lerp(half4(1, 1, 1, 1), input.colour, _VertexTint);
                output.uv = input.uv;
                output.ambient = SampleSH(output.normalWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // Beds of stone, tilted and warped, with an edge between one and the next. The facets do the
            // rest: which way a bed runs is taken from the way the face looks, so it breaks at a corner.
            half RockTone(float3 at, half3 normal)
            {
                float along = abs(normal.x) > abs(normal.z) ? at.z : at.x;
                half warp = Detail(at.xz * 0.009).r;
                float height = at.y + warp * 5.0 + along * 0.09;

                half bed = Detail(float2(along * 0.0045, height * 0.038)).r;
                half tone = 0.70h + 0.24h * smoothstep(0.36h, 0.42h, bed)
                                  + 0.24h * smoothstep(0.55h, 0.61h, bed);

                half3 near = Detail(float2(along + at.y * 0.3, at.y) * 0.075);
                return tone * (0.86h + 0.28h * near.g) * (1.0h - 0.38h * near.b);
            }

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 normal = SafeNormalize(input.normalWS) * (front ? 1.0h : -1.0h);
                half3 albedo = _BaseColor.rgb * input.colour.rgb;
                half smoothness = _Smoothness;
                float3 at = input.positionWS;

                if (_Masonry > 0.5)
                {
                    // Courses of rough stone, no two the same length or quite the same colour.
                    float course = floor(input.uv.y / 0.38);
                    float run = input.uv.x / 0.85 + course * 0.37 + sin(course * 7.1) * 0.4;
                    float2 stone = float2(floor(run), course);
                    float2 within = float2(frac(run) * 0.85, frac(input.uv.y / 0.38) * 0.38);
                    float2 gap = min(within, float2(0.85, 0.38) - within);
                    half shade = frac(sin(dot(stone, float2(12.9898, 78.233))) * 43758.5453);

                    // Joints finer than a pixel would crawl, so they go before they get there.
                    half reach = saturate(1.6 - fwidth(input.uv.x) * 14.0);
                    half joint = (1.0h - smoothstep(0.015, 0.05, min(gap.x, gap.y))) * reach;
                    albedo *= lerp(1.0h, 0.76h + 0.44h * shade, reach) * (1.0h - 0.45h * joint)
                            * (0.86h + 0.28h * Detail(input.uv * 0.35).g);
                }

                half rock = front ? max(_Rock, _Soil * (1.0h - input.colour.a)) : 1.0h;
                if (rock > 0.5h)
                {
                    albedo *= RockTone(at, normal);
                }
                else if (_Soil > 0.0h)
                {
                    half3 wide = Detail(at.xz * 0.024);
                    half3 fine = Detail(at.xz * 0.16);

                    // Pale ground takes less of it. On snow and sand the same contrast reads as dirt.
                    half take = _Soil * saturate(1.45h - 1.35h * albedo.g);
                    half tone = 1.0h + take * ((wide.r - 0.5h) * 0.46h + (fine.g - 0.5h) * 0.50h);
                    albedo *= tone;
                    albedo.r *= 1.0h + take * (wide.g - 0.5h) * 0.22h;

                    if (_RibbonWidth == 0.0)
                    {
                        // The verge and nothing else has a map here, and it brings its own gravel.
                        albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                    }
                }

                if (_Asphalt > 0.0h)
                {
                    half3 markings = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                    half paint = smoothstep(0.30h, 0.50h, markings.g) * step(0.001, _RibbonWidth);

                    half3 wide = Detail(at.xz * 0.019);
                    half3 fine = Detail(at.xz * 0.21);
                    half3 crack = Detail(at.xz * 0.085 + 0.37);

                    half tone = 1.0h + (wide.r - 0.5h) * 0.62h + (fine.g - 0.5h) * 0.42h;
                    tone *= 1.0h - 0.5h * crack.b * smoothstep(0.50h, 0.62h, wide.g);

                    if (_RibbonWidth > 0.0)
                    {
                        // Two marking variants stand side by side in the map, so across the road is half
                        // of u and then half again.
                        float across = frac(input.uv.x * 2.0);

                        // Where somebody dug the road up and laid it again: a rectangle square to the
                        // road, in about one stretch in four, with a bead of tar round it.
                        float cell = floor(input.uv.y * 0.5);
                        float2 local = float2(across, frac(input.uv.y * 0.5));
                        float3 dice = frac(sin(cell * float3(12.9898, 78.233, 37.719)) * 43758.5453);
                        float2 low = float2(dice.y > 0.5 ? 0.09 : 0.54, 0.10 + 0.3 * dice.z);
                        float2 high = low + float2(0.36, 0.22 + 0.34 * dice.y);
                        float2 inside = min(local - low, high - local) * float2(_RibbonWidth, 24.0);
                        float edge = min(inside.x, inside.y);
                        half laid = step(dice.x, 0.27);
                        half patchIn = laid * smoothstep(0.0, 0.05, edge);
                        half bead = laid * (smoothstep(-0.07, -0.02, edge) - smoothstep(0.02, 0.07, edge));
                        tone *= (1.0h - 0.20h * patchIn) * (1.0h - 0.42h * bead);

                        // Dust carried in off the verge, thinner and thicker as the ground feels like it.
                        float fromEdge = min(across, 1.0 - across) * _RibbonWidth;
                        half dust = 1.0h - smoothstep(0.0, 1.5, fromEdge - (fine.r - 0.5h) * 0.7
                                                              - (fine.g - 0.5h) * 0.5);
                        markings = lerp(markings, half3(0.31h, 0.285h, 0.25h), dust * dust * 0.55h);
                    }

                    // Paint wears, it does not come up in patches.
                    tone = lerp(tone, 0.86h + 0.28h * fine.g, paint * 0.8h);
                    albedo *= markings * lerp(1.0h, tone, _Asphalt);

                    if (_Puddles > 0.0)
                    {
                        // Water stands where the road has sunk, which is a few metres here and there.
                        half pool = _Puddles * smoothstep(0.30h, 0.22h, Detail(at.xz * 0.043 + 0.19).r)
                                  * (1.0h - 0.5h * paint);
                        albedo *= 1.0h - 0.35h * pool;
                        smoothness = lerp(smoothness, 0.86h, pool);
                    }
                }

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.alpha = 1.0h;
                surface.smoothness = smoothness;
                surface.occlusion = 1.0h;

                InputData lighting = (InputData)0;
                lighting.positionWS = at;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at);
                lighting.shadowCoord = TransformWorldToShadowCoord(at);
                lighting.fogCoord = input.fogFactor;
                lighting.bakedGI = input.ambient;
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 colour = UniversalFragmentPBR(lighting, surface);

                // The sky as it is now rather than as the environment cubemap last saw it. That one is
                // rebuilt on a throttle and knows nothing about rock overhead, so a wet road at dusk was
                // blue and so was a wet road in a tunnel. URP's own arithmetic, with the probe taken out.
                half roughness = (1.0h - smoothness) * (1.0h - smoothness);
                half grazing = Pow4(1.0h - saturate(dot(normal, lighting.viewDirectionWS)));
                half reflected = lerp(0.04h, saturate(smoothness + 0.04h), grazing)
                               / (roughness * roughness + 1.0h);
                colour.rgb += reflected * (HorizonReflectedSky(reflect(-lighting.viewDirectionWS, normal))
                                         - _GlossyEnvironmentColor.rgb);
                colour.rgb = MixFog(HorizonMist(colour.rgb, at), input.fogFactor);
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
            #pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, TransformObjectToWorldNormal(normalOS), toLight));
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
            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma target 3.0

            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}

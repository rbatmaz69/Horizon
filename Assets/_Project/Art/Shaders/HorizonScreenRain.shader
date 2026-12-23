// Rain on a windscreen, from inside. The texture coordinates are metres on the glass, so a drop is as big in a van
// as in a coupe.
//
// Nothing is remembered from one frame to the next. Where a wiper is follows from its clock, so how long ago it
// passed any place on the glass does too, and that is how many drops may stand there.
Shader "Horizon/ScreenRain"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }

        Pass
        {
            Name "Rain"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Stencil { Ref 8 ReadMask 8 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HorizonCommon.hlsl"

            float4 _HorizonWiper;   // x its clock in strokes, y whether it runs, z how hard it rains, w its length
            float4 _HorizonWiperAt; // x and y where the two stand across the glass, z how high, w how far they swing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 glass      : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.glass = uv;
                return output;
            }

            float3 Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            // Strokes since the blade standing at foot last went over this place; one where it never does.
            float Since(float2 glass, float foot)
            {
                float2 arm = glass - float2(foot, _HorizonWiperAt.z);
                float reach = length(arm);
                float share = atan2(arm.y, arm.x) / _HorizonWiperAt.w;
                if (reach > _HorizonWiper.w || reach < _HorizonWiper.w * 0.14 || share < 0.03 || share > 1.0)
                {
                    return 1.0;
                }

                float up = acos(1.0 - 2.0 * share) / 6.2831853;
                return min(frac(_HorizonWiper.x - up), frac(_HorizonWiper.x + up));
            }

            half4 Drops(float2 glass, float size, float wet, float seed)
            {
                float2 cell = floor(glass / size);
                float3 h = Hash(cell + seed);
                float age = _Time.y * (0.35 + 0.4 * h.z) + h.x * 7.0;
                float3 now = Hash(cell + seed + floor(age) * 17.0);
                float2 at = (cell + 0.5 + (now.xy - 0.5) * 0.3) * size;
                float radius = size * (0.12 + 0.14 * now.z) * saturate(frac(age) * 9.0);
                float2 off = (glass - at) / max(radius, 1e-5);
                off.y *= off.y > 0.0 ? 0.75 : 1.0;
                float away = dot(off, off);
                float there = step(Hash(cell * 1.7 + seed + floor(age)).x, wet);
                return half4(off, saturate(1.0 - away), there * smoothstep(1.0, 0.7, away));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float since = 1.0;
                if (_HorizonWiper.y > 0.5)
                {
                    since = min(Since(input.glass, _HorizonWiperAt.x), Since(input.glass, _HorizonWiperAt.y));
                }

                float wet = _HorizonWiper.z * saturate(since * 1.25);
                half4 small = Drops(input.glass, 0.013, wet * 0.75, 3.0);
                half4 large = Drops(input.glass, 0.027, wet * 0.55, 71.0);
                half4 drop = large.w > 0.05h ? large : small;

                // A drop is a lens: the sky stands at its foot and the road at its head.
                half3 sky = HorizonReflectedSky(float3(0, 0.6, 0.8));
                half3 colour = sky * lerp(1.15h, 0.35h, saturate(drop.y * 0.5h + 0.5h));
                half rim = 1.0h - drop.z;
                return half4(colour, drop.w * (0.20h + 0.45h * rim));
            }
            ENDHLSL
        }
    }
}

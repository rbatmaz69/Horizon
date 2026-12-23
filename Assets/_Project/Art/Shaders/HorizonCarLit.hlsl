// The one car surface: a coloured base under a clear coat. Include after URP's Lighting.hlsl.
#ifndef HORIZON_CAR_LIT_INCLUDED
#define HORIZON_CAR_LIT_INCLUDED

struct HorizonCarSurface
{
    half3 base;
    half smoothness;
    half metallic;
    half coat;
};

// What comes back in a is what the coat adds: the part glass reflects and so does not let through.
half4 HorizonCarLit(HorizonCarSurface surface, float3 positionWS, half3 normal, half3 ambient)
{
    half3 view = GetWorldSpaceNormalizeViewDir(positionWS);
    half facing = saturate(dot(normal, view));

    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half3 light = sun.color * sun.shadowAttenuation;

    // Metallic takes the base towards a wide highlight in its own colour, and away from matt.
    half3 base = surface.base;
    half3 colour = base * (light * saturate(dot(normal, sun.direction)) + ambient)
                 * (1.0h - surface.metallic * 0.55h);

    half3 halfway = SafeNormalize(sun.direction + view);
    half nh = saturate(dot(normal, halfway));
    half lit = saturate(dot(normal, sun.direction) * 4.0h);
    half wide = pow(nh, exp2(2.0h + surface.smoothness * 7.0h));
    colour += light * base * wide * lit * (0.25h + surface.metallic * 1.6h);

    half3 mirrored = HorizonReflectedSky(reflect(-view, normal));
    colour += base * mirrored * surface.metallic * 0.7h;

    // The coat. Colourless, four per cent face on and everything at a glance.
    half grazing = 1.0h - facing;
    half g2 = grazing * grazing;
    // Over one is chrome, which is all coat.
    half fresnel = min((0.045h + 0.80h * g2 * g2 * grazing) * surface.coat, 0.92h);
    colour = colour * (1.0h - fresnel) + mirrored * fresnel;
    half tight = pow(nh, 900.0h) * lit * min(surface.coat, 1.0h);
    colour += light * tight * 2.2h;

    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
        uint count = GetAdditionalLightsCount();
        for (uint i = 0u; i < count; i++)
        {
            Light other = GetAdditionalLight(i, positionWS);
            half3 reach = other.color * (other.distanceAttenuation * other.shadowAttenuation);
            colour += base * reach * saturate(dot(normal, other.direction));
        }
    #endif

    return half4(colour, fresnel + tight);
}

#endif

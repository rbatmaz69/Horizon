// Shared by every hand-written lit shader in the project. Include after URP's Core.hlsl.
#ifndef HORIZON_COMMON_INCLUDED
#define HORIZON_COMMON_INCLUDED

// --- Wind.
//
// The sway mask is the vertex colour's alpha, inverted: 1 - a. Everything in this project writes 255, so
// the default reads as rigid and terrain, buildings and roads stay still without anyone marking them.
// See VegetationMeshBuffer.ApplySway.
//
// _HorizonWind is xyz = direction times strength, w = time scale. Written once a frame by Horizon.Game's
// WindDirector, so every plant and every pass agrees about the weather.
float4 _HorizonWind;

float3 HorizonSway(float3 positionWS, float alpha)
{
    float sway = 1.0 - alpha;
    if (sway <= 0.001)
    {
        return positionWS;
    }

    // Phase from world position, so neighbouring plants are never in step. Two frequencies that do not
    // divide into each other, or the whole wood breathes as one object.
    float phase = positionWS.x * 0.35 + positionWS.z * 0.27;
    float t = _Time.y * _HorizonWind.w;

    float gust = sin(t + phase) * 0.65 + sin(t * 1.73 + phase * 2.31) * 0.35;

    // Across the wind as well as along it, or every tree leans in one plane and the wood reads as a flag
    // rather than as foliage.
    float3 along = _HorizonWind.xyz;
    float3 across = float3(-along.z, 0.0, along.x);

    // A vertical term on its own phase, so a surface that only wants to rise and fall — open water — has
    // something to do, and a canopy gets the small lift that stops a wood reading as a row of metronomes.
    // Its length is the wind's, so one strength drives both.
    float bob = cos(t * 0.83 + phase * 0.61) * length(_HorizonWind.xyz) * 0.4;

    return positionWS + (along * gust + across * gust * 0.35 + float3(0.0, bob, 0.0)) * sway;
}

// --- Near and far.
//
// xyz = the eye, w = the radius inside which NearFieldRenderer draws detailed plants. A baked plant
// carries, on every vertex, where its own trunk stands, as a share of the tile's box. The same bits on every
// corner give the same answer on every corner, so all of it goes at once. Never work the trunk out from the
// vertex: two corners that disagree by a millimetre are a triangle across the whole screen for one frame.
// plant is nought on whatever is not one, and that never goes.
float4 _HorizonNearCentre;

float4 HorizonNearSwap(float4 positionCS, float2 trunk, float plant)
{
    float2 away = TransformObjectToWorld(float3(trunk.x, 0.0, trunk.y)).xz - _HorizonNearCentre.xz;
    bool inside = plant > 0.5 && dot(away, away) < _HorizonNearCentre.w * _HorizonNearCentre.w;

    // Every vertex of the triangle on one point outside the frustum: nothing is rasterised.
    return inside ? float4(2.0, 2.0, 2.0, 1.0) : positionCS;
}

// --- Morning mist.
//
// rgb = its colour, a = how thick, nought for most of the day. It lies on whatever is lower than the eye,
// thicker the further off, so fields fill and treetops and hillsides stand out of it. Measured from the eye
// and not from a height, because the valleys of this world are at eight hundred metres and at none.
float4 _HorizonMist;

// normalize() of nothing is not a number, and one such pixel is a flashing block once bloom has spread it.
float3 HorizonSafeNormalize(float3 v, float3 otherwise)
{
    float squared = dot(v, v);
    return squared > 1e-20 ? v * rsqrt(squared) : otherwise;
}

half3 HorizonMist(half3 colour, float3 positionWS)
{
    if (_HorizonMist.a <= 0.0)
    {
        return colour;
    }

    float3 away = positionWS - _WorldSpaceCameraPos;
    float low = saturate((3.0 - away.y) / 7.5);
    float amount = low * (1.0 - exp(-length(away.xz) * _HorizonMist.a));
    return lerp(colour, _HorizonMist.rgb, min(amount, 0.86));
}

// --- The sky, as something to reflect.
//
// There are no reflection probes in this world, and the one environment cubemap is rebuilt on a throttle.
// These are the colours the dome itself is drawn from, written every frame by TimeOfDayController, so a
// bonnet reflects the sky that is over it now.
float4 _HorizonSkyHorizon;
float4 _HorizonSkyZenith;

// 0 in the open, 1 under rock. Written by VehicleCover, so paint does not mirror a sunset inside a tunnel.
float _HorizonShelter;

half3 HorizonReflectedSky(half3 direction)
{
    half up = direction.y;
    half3 sky = lerp(_HorizonSkyHorizon.rgb, _HorizonSkyZenith.rgb, saturate(sqrt(saturate(up)) * 1.05h));

    // Below the horizon is the road and the verge: the same light, off something dark.
    half3 ground = _HorizonSkyHorizon.rgb * 0.16h;
    half3 seen = lerp(ground, sky, smoothstep(-0.06h, 0.05h, up));
    return seen * lerp(1.0h, 0.12h, saturate(_HorizonShelter));
}

#endif

// The material block of Horizon/CarPaint and Horizon/Traffic. One copy, because the second borrows the
// first one's shadow pass and the SRP batcher wants every pass of a shader to agree about this block.
#ifndef HORIZON_CAR_INCLUDED
#define HORIZON_CAR_INCLUDED

CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float4 _RoofColor;
    float _Smoothness;
    float _Metallic;
    float _Coat;
    float _SrcBlend;
    float _DstBlend;
    float _ZWrite;
    float4 _Pearl;
    float4 _Vinyl1;
    float4 _Vinyl2;
    float4 _Vinyl3;
    float4 _VinylFrame;
    float _VinylOn;
CBUFFER_END

#endif

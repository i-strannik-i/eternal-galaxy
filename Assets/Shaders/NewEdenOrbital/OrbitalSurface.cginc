#ifndef EG_ORBITAL_SURFACE_INCLUDED
#define EG_ORBITAL_SURFACE_INCLUDED
#include "UnityCG.cginc"

sampler2D _ShoreMask;
float4 _ShoreTint;
float4 _SunDirection;
float _Radius;

struct VertexInput
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 lift : TEXCOORD1;
};

struct SurfaceVaryings
{
    float4 clip : SV_POSITION;
    float3 position : TEXCOORD0;
    float3 world : TEXCOORD1;
    float3 normal : TEXCOORD2;
    float3 radial : TEXCOORD3;
    float shoreWeight : TEXCOORD4;
};

SurfaceVaryings SurfaceVertex(VertexInput input)
{
    SurfaceVaryings output;
    output.position = input.vertex.xyz;
    float3 direction = normalize(input.vertex.xyz);
    float4 opticalSurface = float4(input.vertex.xyz + direction * input.lift.x, 1);
    output.clip = UnityObjectToClipPos(opticalSurface);
    output.world = mul(unity_ObjectToWorld, opticalSurface).xyz;
    output.normal = UnityObjectToWorldNormal(input.normal);
    output.radial = UnityObjectToWorldDir(direction);
    output.shoreWeight = input.lift.y;
    return output;
}

float3 OpticalShore(float3 color, float weight, float day, float above)
{
    float3 edge = float3(0.13, 0.24, 0.22) * (0.13 + day * (0.45 + 0.52 * sqrt(saturate(above))));
    return lerp(color, edge, smoothstep(0.35, 1, weight) * 0.91);
}

float3 CandidateCoast(float3 color, float3 direction, float daylight)
{
    if (_ShoreTint.a <= 0)
        return color;

    float2 uv = float2(atan2(direction.z, direction.x) * (0.5 / UNITY_PI) + 0.5,
        asin(clamp(direction.y, -1, 1)) / UNITY_PI + 0.5);
    float weight = tex2D(_ShoreMask, uv).r;
    float width = clamp(fwidth(weight) * 0.55, 0.035, 0.24);
    float edge = 1 - smoothstep(0.035, 0.065 + width, abs(weight - 0.5));
    return lerp(color, _ShoreTint.rgb * lerp(0.65, 1.05, daylight), edge * _ShoreTint.a);
}
#endif

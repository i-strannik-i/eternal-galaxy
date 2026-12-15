#ifndef EG_ORBITAL_SURFACE_INCLUDED
#define EG_ORBITAL_SURFACE_INCLUDED
#include "UnityCG.cginc"

sampler2D _DemOptics;
sampler2D _Climate;
float4 _DemOptics_TexelSize;
float4 _DemSouthPole;
float4 _DemNorthPole;
float _ReliefContrast;

sampler2D _ShoreMask;
float4 _ShoreTint;
float4 _SunDirection;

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
};

SurfaceVaryings SurfaceVertex(VertexInput input)
{
    SurfaceVaryings output;
    output.position = input.vertex.xyz;
    float3 direction = normalize(input.vertex.xyz);
    float4 opticalSurface = input.vertex;
#if defined(EG_OPTICAL_WATER)
    opticalSurface.xyz += direction * input.lift.x;
#endif
    output.clip = UnityObjectToClipPos(opticalSurface);
    output.world = mul(unity_ObjectToWorld, opticalSurface).xyz;
    output.normal = UnityObjectToWorldNormal(input.normal);
    output.radial = UnityObjectToWorldDir(direction);
    return output;
}

float2 GeographicUv(float3 direction)
{
    return float2(atan2(direction.z, direction.x) * (0.5 / UNITY_PI) + 0.5,
        asin(clamp(direction.y, -1, 1)) / UNITY_PI + 0.5);
}

float4 SampleDemOptics(float2 uv)
{
    float2 cell = uv * _DemOptics_TexelSize.zw - 0.5;
    float2 t = frac(cell);
    // Cubic weights over the four native centres, with exactly the original value at
    // each centre. Both materials read this same continuous field through the shore.
    float2 weights = t * t * (3 - 2 * t);
    float4 field = tex2D(_DemOptics, (floor(cell) + weights + 0.5) * _DemOptics_TexelSize.xy);
    float polarWeight = smoothstep(0.9944444, 1, abs(2 * uv.y - 1));
    float4 pole = uv.y < 0.5 ? _DemSouthPole : _DemNorthPole;
    return lerp(field, pole, polarWeight);
}

float TerrainHash(float3 cell)
{
    cell = frac(cell * 0.1031);
    cell += dot(cell, cell.yzx + 33.33);
    return frac((cell.x + cell.y) * cell.z);
}

float TerrainNoise(float3 position)
{
    float3 cell = floor(position);
    float3 t = frac(position);
    t = t * t * (3 - 2 * t);
    float a = lerp(TerrainHash(cell), TerrainHash(cell + float3(1,0,0)), t.x);
    float b = lerp(TerrainHash(cell + float3(0,1,0)), TerrainHash(cell + float3(1,1,0)), t.x);
    float c = lerp(TerrainHash(cell + float3(0,0,1)), TerrainHash(cell + float3(1,0,1)), t.x);
    float d = lerp(TerrainHash(cell + float3(0,1,1)), TerrainHash(cell + float3(1,1,1)), t.x);
    return lerp(lerp(a, b, t.y), lerp(c, d, t.y), t.z);
}

float3 LandRadiance(float4 field, float3 climate, float3 local, float3 radial, float3 normal, float3 sun, float day)
{
    // Reject water samples when recovering the interpolated elevation. The scale is
    // the same as the texture encoding, not a Unity or physical radius conversion.
    float elevation = 4000 * field.g / max(field.r, 0.001);
    float agreement = saturate(dot(normal, radial));
    float3 tangentSlope = normal - radial * agreement;
    float resolvedSlope = smoothstep(0.55, 0.98, field.r);
    float3 reliefNormal = normalize(radial + tangentSlope * _ReliefContrast * resolvedSlope);
    float slope = length(tangentSlope);
    float detail = TerrainNoise(local * 51.0) * 0.74
        + TerrainNoise(local * 123.0 + 17.0) * 0.26 - 0.5;
    float humid = smoothstep(0.35, 0.74, climate.y + 0.05 * detail);
    float warm = smoothstep(0.42, 0.82, climate.x);
    float3 steppe = lerp(float3(0.29, 0.30, 0.16), float3(0.56, 0.43, 0.235), warm);
    float3 forest = lerp(float3(0.104, 0.225, 0.13), float3(0.075, 0.249, 0.114), warm);
    float3 albedo = lerp(steppe, forest, humid);
    albedo = lerp(albedo, forest * 0.89, climate.z * (1.0 - smoothstep(170, 800, elevation)) * 0.25);
    float exposed = smoothstep(0.012, 0.115, slope) * 0.48 + smoothstep(980, 2900, elevation) * 0.62;
    float3 stone = lerp(float3(0.38, 0.32, 0.255), float3(0.55, 0.54, 0.50), 1.0 - warm);
    albedo = lerp(albedo, stone, saturate(exposed) * resolvedSlope);
    float uplandFrost = smoothstep(1650, 2960, elevation) * (1.0 - smoothstep(0.26, 0.48, climate.x));
    albedo = lerp(albedo, float3(0.70, 0.76, 0.79), uplandFrost * 0.74);
    albedo *= 1 + detail * 0.075;

    float incidence = saturate(dot(reliefNormal, sun));
    float3 direct = (0.22 + 1.07 * pow(incidence, 0.94)) * float3(1.0, 0.91, 0.78);
    float3 ambient = float3(0.061, 0.082, 0.117) * (0.70 + 0.30 * day);
    return albedo * (ambient + day * direct);
}

float3 WaterRadiance(float4 field, float3 world, float3 radial, float3 sun, float above, float day)
{
    // Exclude dry centres when interpolating depths. Lakes have no modelled bed,
    // so the separate lake palette does not infer a depth from missing values.
    float depth = 6000 * field.b / max(1 - field.r, 0.001);
    float waterClass = field.a / max(1 - field.r, 0.001);
    float inland = saturate(2 * waterClass);
    float lake = saturate(2 * waterClass - 1);
    float shelf = 1 - smoothstep(180, 2380, depth);
    float3 deep = lerp(float3(0.012, 0.048, 0.105), float3(0.034, 0.104, 0.129), inland);
    float3 mid = lerp(float3(0.041, 0.173, 0.255), float3(0.052, 0.208, 0.216), inland);
    float3 shallow = lerp(float3(0.13, 0.31, 0.29), float3(0.158, 0.34, 0.28), inland);
    float3 water = lerp(lerp(deep, mid, 1 - smoothstep(1500, 5200, depth)), shallow, shelf);
    water = lerp(water, float3(0.083, 0.232, 0.219), lake);
    float3 view = normalize(_WorldSpaceCameraPos.xyz - world);
    float fresnel = pow(1 - saturate(dot(radial, view)), 3.6);
    float alignment = saturate(dot(reflect(-sun, radial), view));
    float specular = pow(alignment, 26) * 0.33 + pow(alignment, 7) * 0.06;
    return water * (0.14 + day * (0.23 + 0.83 * sqrt(saturate(above))))
        + day * specular * float3(1, 0.89, 0.72)
        + (0.03 + 0.19 * day) * fresnel * float3(0.20, 0.43, 0.63);
}

float3 CandidateCoast(float3 color, float2 uv, float daylight)
{
    if (_ShoreTint.a <= 0)
        return color;

    float weight = tex2D(_ShoreMask, uv).r;
    float width = clamp(fwidth(weight) * 0.55, 0.035, 0.24);
    float edge = 1 - smoothstep(0.035, 0.065 + width, abs(weight - 0.5));
    return lerp(color, _ShoreTint.rgb * lerp(0.65, 1.05, daylight), edge * _ShoreTint.a);
}

float4 ShadeSurface(SurfaceVaryings input) : SV_Target
{
    float3 radial = normalize(input.radial);
    float3 sun = normalize(_SunDirection.xyz);
    float3 local = normalize(input.position);
    float2 uv = GeographicUv(local);
    float above = dot(radial, sun);
    float daylight = smoothstep(-0.15, 0.22, above);
    float4 field = SampleDemOptics(uv);
    float3 climate = tex2D(_Climate, uv).rgb;
    float coverage = smoothstep(0.05, 0.95, field.r);
    float3 color;

    if (coverage >= 1)
        color = LandRadiance(field, climate, local, radial, normalize(input.normal), sun, daylight);
    else if (coverage <= 0)
        color = WaterRadiance(field, input.world, radial, sun, above, daylight);
    else
    {
        float3 water = WaterRadiance(field, input.world, radial, sun, above, daylight);
        float3 land = LandRadiance(field, climate, local, radial, normalize(input.normal), sun, daylight);
        color = lerp(water, land, coverage);
    }

    color += exp(-abs(above) * 9) * float3(0.021, 0.010, 0.005);
    return float4(CandidateCoast(color, uv, daylight), 1);
}
#endif

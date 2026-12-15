#ifndef ETERNAL_GALAXY_CELESTIAL
#define ETERNAL_GALAXY_CELESTIAL

float2 CelestialPanoramaUV(float3 direction)
{
    return float2(0.5 - atan2(direction.z, direction.x) / (2 * UNITY_PI),
        0.5 + asin(clamp(direction.y, -1, 1)) / UNITY_PI);
}

float3 CelestialRotate(float3 direction, float4 rotation)
{
    return direction + 2.0 * cross(rotation.xyz, cross(rotation.xyz, direction) + rotation.w * direction);
}

half3 GalacticRadiance(sampler2D map, float3 direction, float4 rotation)
{
    float2 uv = CelestialPanoramaUV(CelestialRotate(direction, rotation));
    half3 stars = tex2D(map, uv).rgb;
    return max(0, stars - 0.009h) * half3(0.82h, 0.89h, 1.03h);
}

half4 CelestialDisk(sampler2D map, float3 ray, float4 placement, float3 sun,
    half3 tint, half shine, half twilight, float longitude)
{
    float3 center = placement.xyz;
    float convergence = dot(ray, center);
    if (convergence < 1 - placement.w * placement.w)
        return 0;
    float3 east = normalize(cross(float3(0, 1, 0.001), center));
    float3 up = cross(center, east);
    float2 disk = float2(dot(ray, east), dot(ray, up)) / placement.w;
    float radius = dot(disk, disk);
    float front = sqrt(saturate(1 - radius));
    float3 normal = east * disk.x + up * disk.y - center * front;
    float3 materialNormal = float3(disk.x, disk.y, -front);
    float2 uv = CelestialPanoramaUV(materialNormal);
    uv.x = frac(uv.x + longitude);
    half3 albedo = tex2Dlod(map, float4(uv, 0, 2.15)).rgb * tint;
    half reflected = saturate(dot(normal, sun));
    half3 light = albedo * (twilight + shine * pow(reflected, 0.78h));
    return half4(light, (1 - smoothstep(0.86, 1.04, radius)) * smoothstep(0.01, 0.16, ray.y));
}

#endif

#ifndef ETERNAL_GALAXY_VALLEY_ATMOSPHERE
#define ETERNAL_GALAXY_VALLEY_ATMOSPHERE

half4 _ColonyFog;
half4 _ValleyMist;

half3 ApplyColonyAtmosphere(half3 color, float3 world)
{
    float3 camera = _WorldSpaceCameraPos.xyz;
    float distanceToSurface = distance(camera, world);
    half fog = 1 - exp(-max(0, distanceToSurface - 12) * _ColonyFog.a);
    color = lerp(color, _ColonyFog.rgb, fog);
    if (_ValleyMist.a > 0)
    {
        float3 middle = lerp(camera, world, 0.6);
        float river = 41 + 4 * sin(middle.z * 0.045) + sin(middle.z * 0.094 + 1);
        float lowAir = 1 - smoothstep(0, 7, middle.y);
        float riverBasin = 1 - smoothstep(3, 26, abs(middle.x - river));
        float path = min(distanceToSurface, 85) * lowAir * riverBasin;
        color = lerp(color, _ValleyMist.rgb, 1 - exp(-path * _ValleyMist.a));
    }
    return color;
}

#endif

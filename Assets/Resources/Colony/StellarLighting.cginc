#ifndef ETERNAL_GALAXY_STELLAR_LIGHTING
#define ETERNAL_GALAXY_STELLAR_LIGHTING

// Direction and exposure weight are packed together. Colors are already weighted.
float4 _StellarDirections[3];
half4 _StellarColors[3];
half _UseStellarLight;

half3 StellarDiffuse(half3 normal, half exponent)
{
    half3 direct = 0;
    [unroll] for (int star = 0; star < 3; star++)
        direct += _StellarColors[star].rgb *
            pow(saturate(dot(normal, _StellarDirections[star].xyz)), exponent);
    return direct;
}
#endif

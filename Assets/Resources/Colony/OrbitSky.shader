Shader "EternalGalaxy/OrbitSky"
{
    Properties { _GalacticMap ("Stellar panorama", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            Name "STELLAR_SKY"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "CelestialSky.cginc"
            sampler2D _GalacticMap;
            float4 _GalacticRotation, _HeliosPosition;
            float4 _SkyStars[3];
            half4 _SkyTints[3];
            float _UseSkyStars;
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            half3 Corona(float3 ray, float3 center, float radius, half3 tint, half strength)
            {
                float3 displacement = ray - center;
                float squaredOffset = dot(displacement, displacement);
                float cutoff = max(0.42, radius * 3.8);
                if (squaredOffset > cutoff * cutoff)
                    return 0;

                float angularOffset = sqrt(squaredOffset);
                float r = angularOffset / max(radius, 0.0007);
                float2 offset = float2(dot(displacement, UNITY_MATRIX_V[0].xyz),
                    dot(displacement, UNITY_MATRIX_V[1].xyz));
                float phi = atan2(offset.y, offset.x + 0.000001);
                float filaments = 0.62 + 0.21 * sin(phi * 13 + r * 2.8)
                    + 0.13 * sin(phi * 29 - r * 3.9) + 0.04 * sin(phi * 57);
                float limb = exp(-max(0, r - 1) * 4.1);
                float streamers = exp(-max(0, r - 1) * (2.8 - filaments * 1.7));
                float lensSize = clamp(radius, 0.0038, 0.026);
                float innerGlow = exp(-angularOffset / (lensSize * 2.1));
                float outerGlow = exp(-angularOffset / (0.014 + lensSize * 5.3));
                float flare = exp(-abs(offset.y) / (0.0009 + lensSize * 0.12))
                    * exp(-abs(offset.x) / (0.015 + lensSize * 4.2));
                half3 hot = lerp(tint, half3(1, 0.98, 0.92), 0.55);
                float fade = 1 - smoothstep(cutoff * 0.71, cutoff, angularOffset);
                return fade * strength * (hot * (0.61 * limb + 0.30 * streamers * filaments + 0.22 * flare)
                    + tint * (0.66 * innerGlow + 0.18 * outerGlow));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float3 galacticRay = CelestialRotate(ray, _GalacticRotation);
                half3 galaxy = GalacticRadiance(_GalacticMap, ray, _GalacticRotation);
                // Fade the polar cap, where equirectangular texels stretch into visible streaks.
                half polarBlend = smoothstep(.91, .997, abs(galacticRay.y));
                galaxy = lerp(galaxy, half3(.012, .015, .024), polarBlend);
                half3 color = galaxy * 1.28h + sqrt(galaxy) * half3(.28h, .30h, .37h);
                color += half3(.004h, .006h, .011h);
                if (_UseSkyStars > 0.5)
                {
                    [unroll] for (int star = 0; star < 3; star++)
                        color += Corona(ray, _SkyStars[star].xyz, _SkyStars[star].w,
                            _SkyTints[star].rgb, _SkyTints[star].a);
                }
                else
                {
                    float3 offset = _HeliosPosition.xyz - _WorldSpaceCameraPos;
                    float distanceToStar = max(length(offset), 0.001);
                    color += Corona(ray, offset / distanceToStar, _HeliosPosition.w / distanceToStar,
                        half3(1, 0.70, 0.44), 0.88h);
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
}

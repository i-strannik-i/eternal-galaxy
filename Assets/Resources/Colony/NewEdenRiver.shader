Shader "EternalGalaxy/NewEdenRiver"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            half3 _ColonySunDirection;
            float4 _ColonyWind;
            half _ColonyWetness;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float across : TEXCOORD1;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.across = input.texcoord.x;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float drift = input.world.z + _Time.y * (1.15 + _ColonyWind.z * 0.9)
                    + input.world.x * _ColonyWind.x * 0.16;
                half longWave = sin(drift * 2.25 + sin(input.world.x * 1.75) * 1.15);
                half crossWave = sin(input.world.x * 3.65 - drift * 1.05);
                half detailWave = sin(drift * 5.2 + input.world.x * 2.3);
                half3 normal = normalize(half3(
                    crossWave * 0.064 + detailWave * 0.018
                        + sin(input.world.x * 9.1 + drift * 7.7) * _ColonyWetness * 0.024,
                    1,
                    longWave * 0.052 + detailWave * 0.014
                        + cos(input.world.z * 8.3 - drift * 6.4) * _ColonyWetness * 0.021));

                float3 toCamera = _WorldSpaceCameraPos.xyz - input.world;
                half3 view = normalize(toCamera);
                half fresnel = 1 - saturate(dot(normal, view));
                fresnel *= fresnel;

                half edge = abs(input.across * 2 - 1);
                half shoreline = smoothstep(0.30, 0.70, edge);
                half3 deepWater = half3(0.075, 0.205, 0.235);
                half3 shallowWater = half3(0.19, 0.34, 0.30);
                half3 albedo = lerp(deepWater, shallowWater, shoreline);
                albedo *= 1 + longWave * 0.055 + crossWave * 0.028;

                // Broken, low-contrast foam at the waterline; procedural and texture-free.
                half foamPattern = sin(drift * 3.7 + sin(input.world.x * 2.1) * 2.0)
                    * sin(input.world.x * 4.1 - drift * 1.6);
                half foamBand = smoothstep(0.79, 0.96, edge)
                    * smoothstep(-0.15, 0.22, foamPattern);
                albedo = lerp(albedo, half3(0.48, 0.57, 0.52), foamBand * 0.24);

                half3 daylight = _ColonyAmbient.rgb + _ColonySunlight.rgb * 0.32;
                half3 reflectedSky = lerp(
                    _ColonyAmbient.rgb * half3(0.37, 0.56, 0.62),
                    _ColonyFog.rgb, 0.30);
                half3 halfVector = normalize(_ColonySunDirection + view);
                half broadGlint = pow(saturate(dot(normal, halfVector)), 28) * saturate(_ColonySunDirection.y);
                half sharpGlint = pow(saturate(dot(normal, halfVector)), 76) * saturate(_ColonySunDirection.y);
                half rainGlint = pow(saturate(dot(normal, halfVector)), 112)
                    * _ColonyWetness * 0.24h;
                half3 lit = lerp(albedo * daylight, reflectedSky, fresnel * 0.68)
                    + _ColonySunlight.rgb * (broadGlint * 0.20 + sharpGlint * 0.16 + rainGlint);

                float distanceToCamera = length(toCamera);
                half fog = 1 - exp(-max(0, distanceToCamera - 12) * _ColonyFog.a);
                return half4(lerp(lit, _ColonyFog.rgb, fog), 1);
            }
            ENDCG
        }
    }
}

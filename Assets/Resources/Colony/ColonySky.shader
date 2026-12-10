Shader "EternalGalaxy/ColonySky"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "gray" {}
        _GalacticMap ("Stellar panorama", 2D) = "black" {}
        _CloudMap ("New Eden cloud formations", 2D) = "gray" {}
        _SelenaMap ("Selena surface", 2D) = "gray" {}
        _GranMap ("Gran atmosphere", 2D) = "gray" {}
        _Haze ("Horizon tint", Color) = (0.58,0.63,0.68,1)
        _SunDirection ("Sun direction", Vector) = (-0.76,0.41,0.51,0)
        _Zenith ("Zenith", Color) = (0.30,0.43,0.59,1)
        _SunTint ("Sun tint", Color) = (1,0.7,0.4,1)
        _Weather ("Daylight, overcast, cloud drift, sun visibility", Vector) = (1,0,0,1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "CelestialSky.cginc"
            sampler2D _MainTex, _CloudMap, _GalacticMap, _SelenaMap, _GranMap;
            half4 _Haze, _Zenith, _SunTint;
            float3 _SunDirection;
            float4 _Weather;
            float4 _GalacticRotation, _Selena, _Gran;
            half _SkyExtinction;
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float2 uv = CelestialPanoramaUV(ray);
                half3 panorama = tex2D(_MainTex, uv).rgb;
                float2 lowerUv = float2(frac(uv.x + _Weather.z * 0.035h), saturate(uv.y));
                float2 upperUv = float2(frac(uv.x * 1.47h - _Weather.z * 0.022h),
                    saturate(uv.y * 1.18h + 0.025h));
                half lowerCloudSample = tex2D(_CloudMap, lowerUv).r;
                half upperCloudSample = tex2D(_CloudMap, upperUv).r;
                half fineCloudSample = tex2D(_CloudMap,
                    float2(frac(uv.x * 2.31h + _Weather.z * 0.012h),
                        saturate(uv.y * 1.82h - 0.018h))).r;
                half cloudSample = saturate(lowerCloudSample * 0.61h
                    + upperCloudSample * 0.25h + fineCloudSample * 0.14h);
                half cloudThreshold = lerp(0.82h, 0.39h, saturate(_Weather.y));
                half cloudShape = smoothstep(cloudThreshold, min(0.99h, cloudThreshold + 0.19h), cloudSample);
                half highCloudShape = smoothstep(0.68h, 0.91h, upperCloudSample);
                half horizonFade = smoothstep(-0.15h, 0.12h, ray.y);
                half lowerCloudAlpha = saturate(cloudShape * (0.24h + _Weather.y * 1.15h) * horizonFade);
                half upperCloudAlpha = highCloudShape * (0.08h + _Weather.y * 0.12h)
                    * smoothstep(-0.02h, 0.30h, ray.y);
                half cloudAlpha = 1 - (1 - lowerCloudAlpha) * (1 - upperCloudAlpha);
                half horizon = 1 - smoothstep(-0.08h, 0.39h, ray.y);
                float facing = saturate(dot(ray, normalize(_SunDirection)));
                half3 sky = lerp(_Zenith.rgb, _Haze.rgb, horizon);
                sky += panorama * 0.025h;
                half transmission = 1 - saturate(_SkyExtinction + cloudAlpha * 0.42h);
                half night = 1 - smoothstep(0.02h, 0.51h, _Weather.x);
                sky += GalacticRadiance(_GalacticMap, ray, _GalacticRotation)
                    * (night * transmission * smoothstep(0.012, 0.46, ray.y) * 0.83h);
                half4 moon = CelestialDisk(_SelenaMap, ray, _Selena, _SunDirection,
                    half3(0.88h, 0.94h, 1.05h), 1.17h, 0.13h, 0.22);
                half4 giant = CelestialDisk(_GranMap, ray, _Gran, _SunDirection,
                    half3(1.02h, 0.93h, 0.76h), 0.76h, 0.034h, 0.63);
                sky = lerp(sky, giant.rgb + sky * 0.56h, giant.a * transmission * night);
                sky = lerp(sky, moon.rgb + sky * 0.46h, moon.a * transmission * lerp(0.54h, 1, night));
                half daylight = saturate(_Weather.x * 0.94h + 0.06h);
                half3 cloudColor = lerp(half3(0.024h, 0.032h, 0.052h),
                    half3(0.86h, 0.90h, 0.95h), daylight);
                half cloudBodyShade = lerp(0.68h, 1.06h, saturate(lowerCloudSample * 0.82h + daylight * 0.18h));
                half sunlitEdge = pow(facing, 5) * _Weather.w;
                half3 cloudLighting = cloudColor * cloudBodyShade
                    + _SunTint.rgb * sunlitEdge * (0.10h + _Weather.y * 0.12h);
                half3 upperCloudColor = lerp(half3(0.08h, 0.095h, 0.13h),
                    half3(0.91h, 0.93h, 0.97h), daylight);
                sky = lerp(sky, cloudLighting, lowerCloudAlpha * lerp(0.82h, 1.0h, _Weather.x));
                sky = lerp(sky, upperCloudColor, upperCloudAlpha * 0.72h);
                sky += pow(facing, 35) * _SunTint.rgb * _Weather.w * 0.26h;
                sky += smoothstep(0.99951, 0.99972, facing) * _SunTint.rgb * _Weather.w * 1.25h;
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}

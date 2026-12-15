Shader "EternalGalaxy/ColonySky"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "gray" {}
        _GalacticMap ("Stellar panorama", 2D) = "black" {}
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
            sampler2D _MainTex, _GalacticMap, _SelenaMap, _GranMap;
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
                half3 light = tex2D(_MainTex, float2(frac(uv.x + _Weather.z), uv.y)).rgb * 0.47h;
                half3 clouds = light / (0.65h + light);
                half horizon = 1 - smoothstep(-0.08h, 0.39h, ray.y);
                float facing = saturate(dot(ray, normalize(_SunDirection)));
                half3 sky = lerp(_Zenith.rgb, _Haze.rgb, horizon);
                half patch = smoothstep(0.17h, 0.47h, dot(clouds, half3(0.2126h, 0.7152h, 0.0722h)));
                half transmission = (1 - saturate(_SkyExtinction + patch * _Weather.y * 0.47h));
                half night = 1 - smoothstep(0.02h, 0.51h, _Weather.x);
                sky += GalacticRadiance(_GalacticMap, ray, _GalacticRotation)
                    * (night * transmission * smoothstep(0.012, 0.46, ray.y) * 0.83h);
                half4 moon = CelestialDisk(_SelenaMap, ray, _Selena, _SunDirection,
                    half3(0.88h, 0.94h, 1.05h), 1.17h, 0.13h, 0.22);
                half4 giant = CelestialDisk(_GranMap, ray, _Gran, _SunDirection,
                    half3(1.02h, 0.93h, 0.76h), 0.76h, 0.034h, 0.63);
                sky = lerp(sky, giant.rgb + sky * 0.56h, giant.a * transmission * night);
                sky = lerp(sky, moon.rgb + sky * 0.46h, moon.a * transmission * lerp(0.54h, 1, night));
                sky += clouds * lerp(0.041h, 0.44h, _Weather.x) * lerp(0.67h, 1.12h, _Weather.y);
                sky += pow(facing, 35) * _SunTint.rgb * _Weather.w * 0.26h;
                sky += smoothstep(0.99951, 0.99972, facing) * _SunTint.rgb * _Weather.w * 1.25h;
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}

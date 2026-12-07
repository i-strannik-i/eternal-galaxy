Shader "EternalGalaxy/ColonySky"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "gray" {}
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
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Haze, _Zenith, _SunTint;
            float3 _SunDirection;
            float4 _Weather;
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
                float2 uv = float2(0.5 - atan2(ray.z, ray.x) / (2 * UNITY_PI),
                    0.5 + asin(clamp(ray.y, -1, 1)) / UNITY_PI);
                half3 light = tex2D(_MainTex, float2(frac(uv.x + _Weather.z), uv.y)).rgb * 0.31h;
                half3 clouds = light / (0.80h + light);
                half horizon = 1 - smoothstep(-0.08h, 0.39h, ray.y);
                float facing = saturate(dot(ray, normalize(_SunDirection)));
                half3 sky = lerp(_Zenith.rgb, _Haze.rgb, horizon);
                sky += clouds * lerp(0.025h, 0.32h, _Weather.x) * lerp(1, 0.43h, _Weather.y);
                sky += pow(facing, 35) * _SunTint.rgb * _Weather.w * 0.26h;
                sky += smoothstep(0.99951, 0.99972, facing) * _SunTint.rgb * _Weather.w * 1.25h;
                float2 cell = floor(uv * float2(1072, 536));
                float star = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
                sky += smoothstep(0.997, 1, star) * (1 - _Weather.x) * (1 - _Weather.y)
                    * smoothstep(0.02, 0.55, ray.y) * 0.53h;
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}

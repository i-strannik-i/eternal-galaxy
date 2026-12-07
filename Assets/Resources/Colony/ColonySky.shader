Shader "EternalGalaxy/ColonySky"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "gray" {}
        _Haze ("Horizon tint", Color) = (0.58,0.63,0.68,1)
        _DawnDirection ("Dawn direction", Vector) = (-0.76,0.41,0.51,0)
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
            half4 _Haze;
            float3 _DawnDirection;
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
                half3 light = tex2D(_MainTex, uv).rgb * 0.31h;
                half3 clouds = light / (0.80h + light);
                half horizon = 1 - smoothstep(-0.08h, 0.39h, ray.y);
                half facing = saturate(dot(ray, normalize(_DawnDirection)));
                half3 sky = lerp(half3(0.30h, 0.43h, 0.59h), _Haze.rgb, horizon);
                sky += clouds * half3(0.23h, 0.25h, 0.28h);
                sky += pow(facing, 7) * half3(0.35h, 0.19h, 0.09h);
                sky += pow(facing, 175) * half3(0.39h, 0.22h, 0.09h);
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}

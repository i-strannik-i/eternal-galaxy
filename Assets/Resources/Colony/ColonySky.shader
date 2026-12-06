Shader "EternalGalaxy/ColonySky"
{
    Properties { _MainTex ("Panorama", 2D) = "gray" {} }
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
                half3 light = tex2D(_MainTex, uv).rgb * 0.36h;
                half3 sky = light / (0.75h + light);
                half haze = 1 - smoothstep(-0.13, 0.33, ray.y);
                return half4(lerp(sky, half3(0.57h, 0.68h, 0.72h), haze * 0.55h), 1);
            }
            ENDCG
        }
    }
}

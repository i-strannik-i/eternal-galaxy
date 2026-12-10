Shader "EternalGalaxy/OrbitalAtmosphere"
{
    Properties { _Atmosphere ("Atmosphere tint", Color) = (0.24,0.50,1,1) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Front ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            half4 _Atmosphere;
            float3 _LightDirection;
            float _GroundRadiusRatio;
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 center = unity_ObjectToWorld._m03_m13_m23;
                float3 normal = normalize(i.world - center);
                float3 ray = normalize(i.world - _WorldSpaceCameraPos);
                half optical = abs(dot(normal, ray));
                half tangent = sqrt(saturate(1 - _GroundRadiusRatio * _GroundRadiusRatio));
                half heightResponse = pow(saturate(optical / max(tangent, 0.01h)), 2.25h);
                half3 tangentNormal = normalize(normal - ray * dot(normal, ray));
                half light = smoothstep(-0.22h, 0.43h, dot(tangentNormal, normalize(_LightDirection)));
                return half4(_Atmosphere.rgb * _Atmosphere.a * heightResponse * light * 0.68h, 0);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/OrbitSky"
{
    Properties { _GalacticMap ("Stellar panorama", 2D) = "black" {} }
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
            sampler2D _GalacticMap;
            float4 _GalacticRotation, _HeliosPosition;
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
                float3 towardSun = _HeliosPosition.xyz - _WorldSpaceCameraPos;
                float distanceSquared = dot(towardSun, towardSun);
                float facing = dot(ray, normalize(towardSun));
                float radiusSquared = _HeliosPosition.w * _HeliosPosition.w / distanceSquared;
                float angularOffset = max(0, 1 - facing) * 2 / radiusSquared;
                half scatter = exp(-angularOffset * 0.47) * 0.25h + exp(-angularOffset * 0.091) * 0.059h;
                half3 color = GalacticRadiance(_GalacticMap, ray, _GalacticRotation) * 0.88h;
                color *= 1 - saturate(scatter * 2.1h);
                color += scatter * half3(1.0h, 0.66h, 0.39h);
                return half4(color + half3(0.002h, 0.003h, 0.006h), 1);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/ColonyRain"
{
    Properties { _RainStrength ("Rain strength", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float _RainStrength;
            float4 _ColonyWind;
            struct Varyings { float4 position : SV_POSITION; half alpha : TEXCOORD0; };
            Varyings Vert(appdata_full v)
            {
                Varyings o;
                float3 p = v.vertex.xyz;
                p.y = frac((p.y - _Time.y * 17) / 16) * 16;
                p += float3(0.13, 0.64, 0.042) * v.texcoord.x;
                p.xz += normalize(_ColonyWind.xy + float2(0.001, 0.001))
                    * _ColonyWind.z * (1 - v.texcoord.x) * 0.28;
                o.position = UnityObjectToClipPos(float4(p, 1));
                o.alpha = _RainStrength * lerp(0.39h, 0.025h, v.texcoord.x)
                    * (1 - smoothstep(7, 18, length(p.xz)));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(0.68h, 0.82h, 0.95h, i.alpha); }
            ENDCG
        }
    }
}

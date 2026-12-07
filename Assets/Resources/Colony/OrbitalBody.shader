Shader "EternalGalaxy/OrbitalBody"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.3,0.35,0.45,1)
        _HighColor ("Highlights", Color) = (0.8,0.8,0.85,1)
        _Style ("Style", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float _Style, _Seed;
            half4 _BaseColor, _HighColor;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.local = input.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                if (_Style > 3.5) return half4(0.68h, 0.76h, 0.91h, 1);
                float3 p = i.local + _Seed;
                half detail = 0.5h + 0.5h * (sin(p.x * 26 + cos(p.z * 14)) * sin(p.z * 19 + p.y * 19));
                half grain = 0.5h + 0.5h * sin(p.x * 233 + sin(p.y * 99) * 2) * sin(p.z * 174 - p.y * 73);
                half3 normal = normalize(i.normal);
                half facing = saturate(dot(normal, normalize(_WorldSpaceCameraPos.xyz - i.world)));
                half day = saturate(dot(normal, normalize(half3(-0.75h, 0.49h, -0.37h))) * 0.83h + 0.16h);
                half3 tint = lerp(_BaseColor.rgb, _HighColor.rgb, detail * 0.79h + grain * 0.19h);
                if (_Style > 2.5) return half4(tint * lerp(0.75h, 1.58h, facing), 1);
                if (_Style > 1.5)
                {
                    half belts = 0.5h + 0.5h * sin(i.local.y * 83 + sin(i.local.z * 19) * 0.6 + detail);
                    tint = lerp(_BaseColor.rgb, _HighColor.rgb * 0.70h, belts);
                }
                if (_Style > 0.5 && _Style < 1.5)
                {
                    half land = smoothstep(0.37h, 0.68h, detail * 0.78h + grain * 0.22h);
                    half cloud = smoothstep(0.72h, 0.97h, detail * grain + abs(i.local.y) * 0.65h);
                    tint = lerp(lerp(_BaseColor.rgb, _HighColor.rgb, land), half3(0.65h, 0.78h, 0.87h), cloud);
                    tint += pow(1 - facing, 3) * half3(0.13h, 0.37h, 0.71h) * day;
                }
                return half4(tint * (0.085h + day * 1.11h), 1);
            }
            ENDCG
        }
    }
}

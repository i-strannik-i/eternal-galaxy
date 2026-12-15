Shader "EternalGalaxy/Meridian Hull"
{
    Properties
    {
        _Sun ("Station key direction", Vector) = (-0.55,0.70,-0.45,0)
        _Fill ("Fill intensity", Range(0,1)) = 0.30
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "StellarLighting.cginc"

            float3 _Sun;
            half _Fill;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half2 surface : TEXCOORD3;
                half3 baseTone : COLOR;
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xyz;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.surface = v.texcoord.xy;
                o.baseTone = v.color.rgb;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 sun = normalize(_Sun);
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half ndl = saturate(dot(n, sun));
                half glancing = 1 - saturate(dot(n, eye));
                half metal = i.surface.x;
                half specular = pow(saturate(dot(n, normalize(sun + eye))), lerp(12, 86, metal));
                half bounce = 0.66h + 0.34h * saturate(dot(n, half3(0.42h, -0.70h, 0.60h)));
                float pixelSize = length(fwidth(i.local));
                half grain = (Hash(floor(i.local * 89.0)) - 0.5) * (1 - smoothstep(0.004, 0.045, pixelSize));
                half wear = sin(dot(i.local, float3(1.75, 4.3, 0.61)) + sin(dot(i.local, float3(-0.88, 1.23, -2.63)))) *
                    (1 - smoothstep(0.10, 0.69, pixelSize));
                half3 albedo = i.baseTone * (1 + grain * 0.13h + wear * 0.018h);
                half3 fill = _Fill * bounce * half3(0.72h, 0.86h, 1);
                half3 direct = ndl * half3(0.99h, 0.94h, 0.86h);
                half3 reflection = specular * ndl;
                if (_UseStellarLight > 0.5h)
                {
                    fill *= 0.60h;
                    direct = StellarDiffuse(n, 1);
                    reflection = 0;
                    [unroll] for (int star = 0; star < 3; star++)
                    {
                        half3 direction = _StellarDirections[star].xyz;
                        half shine = pow(saturate(dot(n, normalize(direction + eye))), lerp(12, 86, metal));
                        reflection += _StellarColors[star].rgb * shine * saturate(dot(n, direction));
                    }
                }
                half3 lit = albedo * (fill + direct) + reflection * (0.036h + metal * 0.19h);
                lit += glancing * glancing * half3(0.065h, 0.085h, 0.11h) * (0.35h + metal * 0.65h);
                lit = lerp(lit, albedo * 1.25h, saturate(i.surface.y));
                return half4(lit, 1);
            }
            ENDCG
        }
    }
}

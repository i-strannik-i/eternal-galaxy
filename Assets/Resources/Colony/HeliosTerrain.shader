Shader "EternalGalaxy/HeliosTerrain"
{
    Properties
    {
        _Color ("Terrain", Color) = (0.36,0.28,0.21,1)
        _Secondary ("Secondary surface", Color) = (0.62,0.49,0.35,1)
        _Style ("Rock 0, ice 1, gas 2, regolith 3", Float) = 0
        _Seed ("Terrain seed", Float) = 1
        _Sun ("Illumination", Vector) = (-0.4,0.6,-0.5,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _Color, _Secondary, _Sun;
            float _Style, _Seed;
            struct V { float4 clip:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; };
            V Vert(appdata_base input)
            {
                V o;
                o.clip = UnityObjectToClipPos(input.vertex);
                o.local = input.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return o;
            }
            float Hash(float3 v)
            {
                v = frac(v * 0.1031);
                v += dot(v, v.yxz + 31.32);
                return frac((v.x + v.y) * v.z);
            }
            float Noise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f*f*(3-2*f);
                float a = lerp(Hash(i), Hash(i+float3(1,0,0)), f.x);
                float b = lerp(Hash(i+float3(0,1,0)), Hash(i+float3(1,1,0)), f.x);
                float c = lerp(Hash(i+float3(0,0,1)), Hash(i+float3(1,0,1)), f.x);
                float d = lerp(Hash(i+float3(0,1,1)), Hash(i+float3(1,1,1)), f.x);
                return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
            }
            float Fractal(float3 p)
            {
                return 0.55*Noise(p) + 0.27*Noise(p*2.13) + 0.13*Noise(p*4.29) + 0.05*Noise(p*8.83);
            }
            float4 Frag(V i):SV_Target
            {
                float3 local = normalize(i.local);
                float3 p = local + float3(_Seed, _Seed*1.7, _Seed*0.36);
                float coarse = Fractal(p*5.3);
                float fine = Fractal(p*54.0);
                float tone = smoothstep(0.27,0.73,coarse);
                float3 color = lerp(_Color.rgb,_Secondary.rgb,tone);
                if (_Style > 1.5 && _Style < 2.5)
                {
                    float turbulence = Fractal(p*13 + coarse*2.8);
                    float bands = sin(local.y*46.0 + 1.65*turbulence + 1.4*coarse);
                    color = lerp(_Color.rgb, _Secondary.rgb, smoothstep(-0.65,0.75,bands)) * (0.62+0.65*turbulence);
                    color += 0.14*smoothstep(0.55,0.84,Fractal(p*float3(17,89,17)));
                }
                else
                {
                    float strata = abs(2.0*Fractal(p*14.0)-1.0);
                    color *= 0.72 + fine*0.52 - 0.28*(1.0-smoothstep(0.01,0.11,strata));
                    if (_Style > 0.5 && _Style < 1.5)
                    {
                        float frost = smoothstep(0.42,0.82,abs(local.y)*0.63+coarse*0.42);
                        color = lerp(color,_Secondary.rgb*1.1,frost);
                    }
                }
                float3 normal = normalize(i.normal);
                float3 eye = normalize(_WorldSpaceCameraPos.xyz-i.world);
                float incidence = saturate(dot(normal,normalize(_Sun.xyz)));
                float cap = pow(1-saturate(dot(normal,eye)),4);
                float atmosphere = (_Style > 0.5 && _Style < 2.5) ? 0.42 : 0.07;
                float3 radiance = color*(0.14+1.02*pow(incidence,0.61));
                radiance += _Secondary.rgb*cap*atmosphere*smoothstep(0.0,0.5,incidence);
                return float4(radiance,1);
            }
            ENDCG
        }
    }
}

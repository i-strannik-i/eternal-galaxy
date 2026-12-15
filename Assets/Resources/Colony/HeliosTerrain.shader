Shader "EternalGalaxy/HeliosTerrain"
{
    Properties
    {
        _Color ("Terrain", Color) = (0.36,0.28,0.21,1)
        _Secondary ("Secondary surface", Color) = (0.62,0.49,0.35,1)
        _Style ("Rock 0, ice 1, gas 2, regolith 3, Eden 4", Float) = 0
        _SurfaceMap ("Mapped terrain", 2D) = "gray" {}
        _CloudMap ("Mapped clouds", 2D) = "black" {}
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
            #include "CelestialSky.cginc"
            #include "StellarLighting.cginc"
            sampler2D _SurfaceMap, _CloudMap;
            float4 _Color, _Secondary, _Sun;
            float _Style, _Seed;
            float4 _StellarPositions[3];
            half _UseStellarPositions;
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
            float Cyclone(float2 delta, float2 size)
            {
                float2 ellipse = delta / size;
                float r = length(ellipse);
                float phi = atan2(ellipse.y, ellipse.x + .00001);
                return (1 - smoothstep(.08, 1.0, r)) * sin(14.5 * r + 2.0 * phi);
            }

            float3 BeltIllumination(float3 world, float3 normal)
            {
                float3 direct = 0;
                float incidentFlux = 0;
                [unroll] for (int star = 0; star < 3; star++)
                {
                    float3 offset = _StellarPositions[star].xyz - world;
                    float reciprocalDistance = rsqrt(max(dot(offset, offset), 1e-8));
                    float flux = _StellarPositions[star].w * reciprocalDistance * reciprocalDistance;
                    float cosine = saturate(dot(normal, offset * reciprocalDistance));
                    direct += _StellarColors[star].rgb * (flux * pow(cosine, .68));
                    incidentFlux += flux;
                }
                return direct * (1.43 / max(incidentFlux, 1e-8));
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
                    float longitude = atan2(local.z, local.x);
                    float2 jet = float2(longitude, local.y);
                    float storms = Cyclone(float2(atan2(sin(jet.x - 0.82), cos(jet.x - 0.82)), jet.y + .23),
                        float2(.42,.18));
                    storms += Cyclone(float2(atan2(sin(jet.x + 2.52), cos(jet.x + 2.52)), jet.y - .30),
                        float2(.32,.13));
                    float wind = Fractal(p * float3(5, 23, 5) + coarse * 2.3);
                    float flow = local.y + (wind - .5) * .12 + storms * .068;
                    float bands = .60 * sin(flow * 33) + .27 * sin(flow * 72 + 2.4 * coarse)
                        + .13 * sin(flow * 177 + 4.8 * wind);
                    color = lerp(_Color.rgb, _Secondary.rgb, smoothstep(-.67, .65, bands));
                    float warmer = smoothstep(.34, .70, coarse) * (1 - smoothstep(-.68, -.1, bands));
                    color += warmer * float3(.19, .035, .003) + .10 * smoothstep(.48, .82, fine);
                }
                else if (_Style > 3.5)
                {
                    float2 uv = CelestialPanoramaUV(local);
                    half3 terrain = tex2D(_SurfaceMap, uv).rgb;
                    uv.x = frac(uv.x + _Time.y * .0008);
                    half cloud = tex2D(_CloudMap, uv).r;
                    color = lerp(terrain, half3(.81, .89, .95), cloud * .87);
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
                float incidence = saturate(dot(normal, normalize(_Sun.xyz)));
                float3 illumination = pow(incidence, .68);
                if (_UseStellarLight > .5h)
                    illumination = StellarDiffuse(normal, .68h);
                if (_UseStellarPositions > .5h)
                    illumination = BeltIllumination(i.world, normal);
                float cap = pow(1 - saturate(dot(normal, eye)), 3.6);
                bool hasAir = (_Style > 1.5 && _Style < 2.5) || _Style > 3.5;
                float3 scatter = _Style > 3.5 ? float3(.18, .45, .90) : float3(.28, .50, .72);
                float3 radiance = color * (float3(.025, .034, .051) + illumination);
                if (hasAir)
                {
                    float3 twilight = 0;
                    [unroll] for (int star = 0; star < 3; star++)
                    {
                        float elevation = dot(normal, _StellarDirections[star].xyz);
                        twilight += _StellarColors[star].rgb * smoothstep(-.18, .28, elevation);
                    }
                    radiance += cap * (scatter * (illumination * .36 + .045) + twilight * float3(.23, .15, .09));
                }
                return float4(radiance,1);
            }
            ENDCG
        }
    }
}

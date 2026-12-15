Shader "EternalGalaxy/NewEden/Regional Surface"
{
    Properties
    {
        _SurfaceAtlas ("Aerial material atlas", 2D) = "gray" {}
        _UseAtlas ("Use aerial material atlas", Float) = 0
        _Mode ("Surface mode", Float) = 0
        _SunDirection ("Sun direction", Vector) = (-0.54,0.62,-0.57,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _SurfaceAtlas;
            float _Mode, _UseAtlas;
            float3 _SunDirection;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 weights : COLOR;
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.weights = v.color;
                return o;
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5453);
                float b = frac(sin(dot(i + float2(1,0), float2(127.1,311.7))) * 43758.5453);
                float c = frac(sin(dot(i + float2(0,1), float2(127.1,311.7))) * 43758.5453);
                float d = frac(sin(dot(i + 1, float2(127.1,311.7))) * 43758.5453);
                return lerp(lerp(a,b,f.x), lerp(c,d,f.x), f.y);
            }

            float3 MaterialSample(float2 p, float2 offset, float3 fallback)
            {
                if (_UseAtlas < 0.5)
                    return fallback * lerp(0.60, 1.36, Noise(p * 22));
                float2 scaled = p * 3.2;
                scaled += float2(Noise(p * 1.13 + offset * 37), Noise(p.yx * 1.39 + 4 + offset * 23)) * 1.52;
                // Mirrored repeat within each tile prevents seams without crossing the other materials.
                float2 tile = 1 - abs(frac(scaled * 0.5) * 2 - 1);
                float2 uv = offset + 0.014 + tile * 0.472;
                return tex2D(_SurfaceAtlas, uv).rgb;
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float3 n = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float3 haze = float3(0.51, 0.66, 0.76);
                float3 colour;
                if (_Mode > 1.5)
                {
                    float waveA = sin(dot(p, float2(148, 51)) + _Time.y * 1.2);
                    float waveB = sin(dot(p, float2(57, -176)) - _Time.y * 0.8);
                    float ripple = Noise(p * 21 - _Time.y * 0.043) * 0.65 + Noise(p * 93) * 0.35;
                    n = normalize(n + float3(waveA * 0.083, 0, waveB * 0.068) * ripple);
                    float fresnel = 0.19 + 0.65 * pow(1 - saturate(dot(n, view)), 3.8);
                    float glint = pow(saturate(dot(reflect(-_SunDirection, n), view)), 64);
                    float3 deep = lerp(float3(0.039, 0.185, 0.16), float3(0.12, 0.31, 0.245), ripple);
                    float shore = smoothstep(0.77, 1, abs(2 * i.weights.r - 1)) * i.weights.g;
                    float3 shallow = lerp(float3(0.252, 0.305, 0.213), float3(0.20, 0.38, 0.29), ripple);
                    colour = lerp(lerp(deep, shallow, shore), haze, fresnel) + glint * 0.33;
                }
                else
                {
                    float variation = Noise(p * 9.5) * 0.6 + Noise(p * 83.0) * 0.4;
                    if (_Mode > 0.5)
                        colour = i.weights.rgb * lerp(0.82, 1.1, variation);
                    else
                    {
                        float3 dry = MaterialSample(p, float2(0.5, 0.5), float3(0.46, 0.41, 0.28));
                        float3 forest = MaterialSample(p, float2(0, 0.5), float3(0.23, 0.34, 0.21));
                        float3 rock = MaterialSample(p, float2(0, 0), float3(0.45, 0.44, 0.40));
                        float wetWeight = saturate(i.weights.b);
                        float forestWeight = saturate(i.weights.r + (variation - 0.49) * 0.31);
                        float rockWeight = saturate(i.weights.g + (variation - 0.48) * 0.32);
                        float3 green = MaterialSample(p, float2(0.5, 0), float3(0.30, 0.43, 0.25));
                        colour = lerp(lerp(lerp(dry, forest, forestWeight), rock, rockWeight), green, wetWeight);
                        colour = lerp(colour, float3(0.82, 0.86, 0.86), saturate(i.weights.a));
                        colour *= lerp(0.76, 1.08, variation);
                    }
                    float sunlight = saturate(dot(n, _SunDirection));
                    colour *= float3(0.49, 0.54, 0.61) + sunlight * float3(0.75, 0.69, 0.57);
                }
                float range = distance(i.world, _WorldSpaceCameraPos);
                float fog = 1 - exp(-range * (0.013 + 0.018 * (1 - saturate(view.y))));
                return fixed4(lerp(colour, haze, fog), 1);
            }
            ENDCG
        }
    }
}

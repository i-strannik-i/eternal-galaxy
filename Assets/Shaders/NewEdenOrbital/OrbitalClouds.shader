Shader "EternalGalaxy/NewEden/Orbital Clouds"
{
    Properties
    {
        _Strength ("Cloud opacity", Range(0, 1)) = 0.78
        _SunDirection ("World sun direction", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShellVertex
            #pragma fragment Fragment
            #include "OrbitalShell.cginc"

            float Hash(float3 v)
            {
                v = frac(v * 0.1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }

            float Noise(float3 position)
            {
                float3 cell = floor(position);
                float3 t = frac(position);
                t = t * t * (3 - 2 * t);
                float a = lerp(Hash(cell), Hash(cell + float3(1,0,0)), t.x);
                float b = lerp(Hash(cell + float3(0,1,0)), Hash(cell + float3(1,1,0)), t.x);
                float c = lerp(Hash(cell + float3(0,0,1)), Hash(cell + float3(1,0,1)), t.x);
                float d = lerp(Hash(cell + float3(0,1,1)), Hash(cell + float3(1,1,1)), t.x);
                return lerp(lerp(a, b, t.y), lerp(c, d, t.y), t.z);
            }

            float4 Fragment(ShellVaryings input) : SV_Target
            {
                float3 p = normalize(input.local);
                float3 q = p * 6.8 + float3(11.9, 3.4, 17.3);
                float3 warp = float3(Noise(q * 0.51), Noise(q * 0.53 + 7.1),
                    Noise(q * 0.56 + 18.3)) - 0.5;
                q = (q + warp * 1.85) * float3(1.0, 1.6, 1.15);
                float cover = Noise(q) * 0.54 + Noise(q * 2.12 + 19.2) * 0.26
                    + Noise(q * 4.31 - 17.8) * 0.13 + Noise(q * 8.63 + 13.2) * 0.07;
                float density = smoothstep(0.46, 0.73, cover);
                float filament = smoothstep(0.40, 0.60, cover) * 0.13;
                float above = dot(normalize(UnityObjectToWorldDir(p)), normalize(_SunDirection.xyz));
                float illumination = smoothstep(-0.19, 0.48, above);
                float twilight = exp(-abs(above - 0.04) * 8);
                float alpha = (density * 0.79 + filament) * _Strength;
                float3 shade = lerp(float3(0.064, 0.086, 0.15), float3(0.87, 0.92, 1), illumination);
                shade *= 0.75 + 0.25 * smoothstep(0.48, 0.76, cover);
                shade += float3(0.24, 0.10, 0.04) * twilight;
                return float4(shade * alpha, alpha);
            }
            ENDCG
        }
    }
}

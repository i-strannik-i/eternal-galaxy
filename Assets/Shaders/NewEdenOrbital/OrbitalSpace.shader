Shader "EternalGalaxy/NewEden/Orbital Space"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vertex(float4 vertex : POSITION)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float3 n = normalize(input.direction);
                float2 uv = float2(atan2(n.z, n.x) * (0.5 / UNITY_PI) + 0.5,
                    asin(clamp(n.y, -1, 1)) / UNITY_PI + 0.5);
                float2 field = uv * float2(760, 380);
                float2 cell = floor(field);
                float seed = Hash(cell);
                float2 offset = 0.25 + float2(Hash(cell + 17.2), Hash(cell - 13.4)) * 0.5;
                float radius = length(frac(field) - offset);
                float star = (1 - smoothstep(0.045, 0.19, radius)) * smoothstep(0.985, 0.9998, seed);
                float band = pow(1 - abs(dot(n, normalize(float3(0.18, 0.87, -0.43)))), 8);
                float3 sky = float3(0.013, 0.021, 0.039) + band * float3(0.019, 0.023, 0.042);
                sky += star * lerp(float3(0.45, 0.56, 0.70), float3(0.71, 0.57, 0.42), Hash(cell + 5.7));
                return float4(sky, 1);
            }
            ENDCG
        }
    }
}

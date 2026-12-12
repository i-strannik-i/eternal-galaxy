Shader "EternalGalaxy/NewEden/Orbital Land"
{
    Properties
    {
        _Radius ("Reference radius", Float) = 100
        _ShoreMask ("Candidate land classes", 2D) = "black" {}
        _ShoreTint ("Candidate outline", Color) = (0,0,0,0)
        _SunDirection ("World sun direction", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SurfaceVertex
            #pragma fragment Fragment
            #include "OrbitalSurface.cginc"

            float4 Fragment(SurfaceVaryings input) : SV_Target
            {
                float3 n = normalize(input.normal);
                float3 sphere = normalize(input.radial);
                float3 pos = normalize(input.position);
                float3 sun = normalize(_SunDirection.xyz);
                float height = max(0, length(input.position) - _Radius);
                float slope = 1 - saturate(dot(n, sphere));
                float3 low = float3(0.22, 0.32, 0.25);
                float3 mineral = float3(0.55, 0.48, 0.35);
                float3 ridge = float3(0.62, 0.61, 0.55);
                float3 albedo = lerp(low, mineral, smoothstep(0.08, 1.45, height));
                albedo = lerp(albedo, ridge, smoothstep(1.05, 2.85, height) * 0.74);
                albedo *= 1 + 0.17 * smoothstep(0.004, 0.075, slope);
                // Sub-pixel surface grain only. It never changes slope, type, or position.
                float grain = cos(dot(pos, float3(428.1, 133.6, 279.7)))
                    * cos(dot(pos, float3(117.3, -341.7, 181.2)));
                albedo *= 1 + 0.025 * grain;
                float above = dot(sphere, sun);
                float day = smoothstep(-0.15, 0.21, above);
                float irradiance = pow(saturate(dot(normalize(lerp(n, sphere, 0.23)), sun)), 0.62);
                float3 light = float3(0.034, 0.051, 0.081)
                    + day * (0.20 + 0.91 * irradiance) * float3(1.0, 0.91, 0.76);
                float twilight = exp(-abs(above - 0.005) * 9) * 0.13;
                float3 color = albedo * light + twilight * float3(0.19, 0.082, 0.047);
                color = OpticalShore(color, input.shoreWeight, day, above);
                return float4(CandidateCoast(color, pos, day), 1);
            }
            ENDCG
        }
    }
}

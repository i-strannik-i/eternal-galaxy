Shader "EternalGalaxy/NewEden/Orbital Ocean"
{
    Properties
    {
        _Radius ("Reference radius", Float) = 100
        _WaterLevel ("Relative surface offset", Float) = 0
        _Shallow ("Shallow water", Color) = (0.07,0.42,0.39,1)
        _Deep ("Deep water", Color) = (0.009,0.055,0.12,1)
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

            float _WaterLevel;
            float4 _Shallow;
            float4 _Deep;

            float4 Fragment(SurfaceVaryings input) : SV_Target
            {
                float3 pos = normalize(input.position);
                float3 radial = normalize(input.radial);
                float3 bed = normalize(input.normal);
                float3 sun = normalize(_SunDirection.xyz);
                float3 view = normalize(_WorldSpaceCameraPos.xyz - input.world);
                float depth = max(0, (_Radius + _WaterLevel) - length(input.position));
                float shelf = 1 - smoothstep(0.08, 2.15, depth);
                float slope = 1 - saturate(dot(radial, bed));
                float3 water = lerp(_Deep.rgb, _Shallow.rgb, shelf * 0.9);
                water *= 1 + shelf * slope * 1.45;
                float light = dot(radial, sun);
                float day = smoothstep(-0.13, 0.22, light);
                float fresnel = pow(1 - saturate(dot(radial, view)), 3.6);
                float roughGlint = pow(saturate(dot(reflect(-sun, radial), view)), 25);
                float broadGlint = pow(saturate(dot(reflect(-sun, radial), view)), 7);
                float3 color = water * (0.13 + day * (0.31 + 0.83 * sqrt(saturate(light))));
                color += day * (roughGlint * 0.37 + broadGlint * 0.045) * float3(1, 0.90, 0.74);
                color += (0.03 + 0.22 * day) * fresnel * float3(0.20, 0.43, 0.63);
                color = OpticalShore(color, input.shoreWeight, day, light);
                return float4(CandidateCoast(color, pos, day), 1);
            }
            ENDCG
        }
    }
}

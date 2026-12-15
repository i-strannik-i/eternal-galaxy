Shader "EternalGalaxy/NewEden/Orbital Atmosphere"
{
    Properties
    {
        _Strength ("Atmospheric density", Range(0, 1)) = 0.85
        _SunDirection ("World sun direction", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" }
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

            float4 Fragment(ShellVaryings input) : SV_Target
            {
                float3 n = normalize(UnityObjectToWorldDir(input.local));
                float3 v = normalize(_WorldSpaceCameraPos.xyz - input.world);
                float above = dot(n, normalize(_SunDirection.xyz));
                float grazing = 1 - saturate(dot(n, v));
                float day = smoothstep(-0.49, 0.36, above);
                float limb = pow(grazing, 4.7);
                float twilight = exp(-abs(above + 0.10) * 8.5);
                float density = _Strength * (0.028 + 0.55 * limb) * (0.24 + 0.76 * day);
                float3 light = lerp(float3(0.13, 0.31, 0.62), float3(0.23, 0.56, 1.0), day);
                light = lerp(light, float3(0.92, 0.35, 0.20), twilight * (0.23 + 0.35 * limb));
                return float4(light * density, density);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/NewEdenRiver"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            half3 _ColonySunDirection;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float across : TEXCOORD1;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.across = input.texcoord.x;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float drift = input.world.z + _Time.y * 1.15;
                half longitudinal = sin(drift * 3.1 + sin(input.world.x * 2.6) * 1.1);
                half crossWave = sin(input.world.x * 4.7 - drift * 1.3);
                half3 normal = normalize(half3(crossWave * 0.072, 1, longitudinal * 0.057));
                float3 toCamera = _WorldSpaceCameraPos.xyz - input.world;
                half3 view = normalize(toCamera);
                half fresnel = 1 - saturate(dot(normal, view));
                fresnel *= fresnel;
                half shoreline = smoothstep(0.30, 0.67, abs(input.across * 2 - 1));
                half3 albedo = lerp(half3(0.12, 0.27, 0.30), half3(0.24, 0.39, 0.32), shoreline);
                albedo *= 1 + longitudinal * 0.07 + crossWave * 0.035;
                half3 daylight = _ColonyAmbient.rgb + _ColonySunlight.rgb * 0.32;
                half3 reflectedSky = lerp(_ColonyAmbient.rgb * half3(0.37, 0.56, 0.62), _ColonyFog.rgb, 0.30);
                half3 sun = _ColonySunDirection;
                half glare = pow(saturate(dot(normal, normalize(sun + view))), 32) * saturate(sun.y);
                half3 lit = lerp(albedo * daylight, reflectedSky, fresnel * 0.68) + _ColonySunlight.rgb * glare * 0.33;
                half fog = 1 - exp(-max(0, length(toCamera) - 12) * _ColonyFog.a);
                return half4(lerp(lit, _ColonyFog.rgb, fog), 1);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/RiversideGlass"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _ColonyAmbient, _ColonyFog, _ColonySunlight;
            float3 _ColonySunDirection;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings Vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.normal = UnityObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 cameraDelta = _WorldSpaceCameraPos.xyz - input.world;
                half3 view = normalize(cameraDelta);
                half3 normal = normalize(input.normal);
                half fresnel = 1 - saturate(dot(normal, view));
                fresnel *= fresnel;
                half glint = pow(saturate(dot(reflect(-_ColonySunDirection, normal), view)), 52);
                half3 tint = lerp(half3(.09,.23,.22), _ColonyFog.rgb, .16 + .58 * fresnel);
                tint = tint * (.37 + .63 * _ColonyAmbient.rgb) + glint * _ColonySunlight.rgb * .55;
                half fog = 1 - exp(-max(0, length(cameraDelta) - 12) * _ColonyFog.a);
                return half4(lerp(tint, _ColonyFog.rgb, fog), saturate(.20 + .56 * fresnel + .25 * glint + .18 * fog));
            }
            ENDCG
        }
    }
}

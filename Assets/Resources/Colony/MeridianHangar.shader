Shader "EternalGalaxy/Meridian Hangar"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half2 surface : TEXCOORD2;
                half3 tone : COLOR;
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xyz;
                o.normal = v.normal;
                o.surface = v.texcoord.xy;
                o.tone = v.color.rgb;
                return o;
            }

            half3 Lamp(float3 samplePosition, half3 normal, float3 source, half3 colour, half strength)
            {
                float3 toLamp = source - samplePosition;
                float rangeSq = dot(toLamp, toLamp);
                return colour * (saturate(dot(normal, normalize(toLamp))) * strength / (1 + rangeSq * 0.045));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float3 location = i.local;
                float deckMask = 1 - smoothstep(-1.85, -.6, location.y);
                half contact = 1 - exp(-dot(location.xz * float2(.56,.28), location.xz * float2(.56,.28)));
                float3 coarse = location * 1.74;
                half relief = sin(coarse.x + cos(coarse.y * .83)) * cos(coarse.z - coarse.y * .47);
                half surface = (1 + relief * .036h * (1 - smoothstep(.06,.32,length(fwidth(location)))));
                half3 light = half3(.28,.35,.41) * (.79 + .21 * max(0, n.y));
                light += Lamp(location, n, float3(-3.3,5.1,-3.9), half3(1.0,.69,.38), 1.8);
                light += Lamp(location, n, float3(2.9,-.35f,3.5), half3(1.0,.51,.19), .95) * deckMask;
                light += Lamp(location, n, float3(5.7,7.7,5.8), half3(.44,.81,1.0), 2.5);
                light += Lamp(location, n, float3(0,11.3,-17), half3(.54,.91,1.0), 1.4);
                light += Lamp(location, n, float3(0,8.5,22), half3(.65,.83,1.0), 1.42);
                light *= lerp(1, lerp(.55, 1, contact), deckMask);
                half3 lit = i.tone * surface * light;
                half3 eye = normalize(mul(unity_WorldToObject, float4(_WorldSpaceCameraPos.xyz, 1)).xyz - location);
                half3 l = normalize(float3(-3.3,5.1,-3.9) - location);
                lit += pow(saturate(dot(n, normalize(l + eye))), 27) * i.surface.x * half3(.25,.155,.091);
                half3 emitted = i.tone * 1.27h;
                half haze = saturate((length(location.xz) - 13) * .014);
                return half4(lerp(lerp(lit, emitted, i.surface.y), half3(.064,.102,.127), haze), 1);
            }
            ENDCG
        }
    }
}

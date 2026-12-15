Shader "EternalGalaxy/KernSafetyField"
{
    Properties
    {
        _Strength ("Visibility", Range(0,1)) = 0.6
        _Contact ("Contact direction and strength", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Back
        ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            half _Strength;
            float4 _Contact;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };

            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xyz;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half rim = pow(1 - saturate(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos.xyz - i.world))), 2.8h);
                float ripple = sin(i.local.y * 22 + dot(i.local.xz, float2(9, -7)) - _Time.y * 2.7);
                half sweep = smoothstep(.55h, .99h, ripple);
                float2 direction = i.local.xz / max(.05, length(i.local.xz));
                half contact = pow(saturate(dot(direction, _Contact.xz)), 14) * _Contact.w;
                half trail = contact * (.4h + .6h * sweep);
                half fade = smoothstep(-.93h, -.64h, i.local.y);
                half3 light = lerp(half3(.16h, .70h, 1), half3(.44h, .38h, 1), sweep * .75h);
                return half4(light, (_Strength * (.014h + .19h * rim + .045h * sweep) + .36h * trail) * fade);
            }
            ENDCG
        }
    }
}

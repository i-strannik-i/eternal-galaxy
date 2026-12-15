Shader "EternalGalaxy/ValleyFoliage"
{
    Properties
    {
        _BranchAtlas ("Branches and bark", 2D) = "white" {}
        _Cutoff ("Silhouette cutoff", Range(0,1)) = 0.38
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _BranchAtlas;
            half _Cutoff;
            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            half3 _ColonySunDirection;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 tint : COLOR;
                SHADOW_COORDS(3)
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                float3 anchor = mul(unity_ObjectToWorld, v.vertex).xyz;
                float wind = sin(_Time.y * 1.43 + anchor.x * .38 + anchor.z * .16);
                v.vertex.x += wind * v.color.a * .045;
                v.vertex.z += wind * v.color.a * .025;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = anchor;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 albedo = tex2D(_BranchAtlas, i.uv);
                clip(albedo.a - _Cutoff);
                half3 n = normalize(i.normal);
                half3 sun = normalize(_ColonySunDirection);
                half shadow = SHADOW_ATTENUATION(i);
                half diffuse = saturate(dot(n, sun));
                half transmission = saturate(dot(-n, sun)) * i.tint.a * .29h;
                half3 lit = albedo.rgb * i.tint.rgb *
                    (_ColonyAmbient.rgb * lerp(.62h, 1.06h, saturate(n.y))
                    + _ColonySunlight.rgb * (diffuse * .76h + transmission) * shadow);
                half fog = 1 - exp(-max(0, distance(_WorldSpaceCameraPos.xyz,i.world) - 12) * _ColonyFog.a);
                return half4(lerp(lit, _ColonyFog.rgb, fog),1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _BranchAtlas;
            half _Cutoff;

            struct ShadowVaryings { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            ShadowVaryings ShadowVertex(appdata_base v)
            {
                ShadowVaryings o;
                o.uv = v.texcoord;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 ShadowFragment(ShadowVaryings i) : SV_Target
            {
                clip(tex2D(_BranchAtlas, i.uv).a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}

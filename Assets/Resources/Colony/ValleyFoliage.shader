Shader "EternalGalaxy/ValleyFoliage"
{
    Properties
    {
        _BranchAtlas ("Branches and bark", 2D) = "white" {}
        _Cutoff ("Silhouette cutoff", Range(0,1)) = 0.38
        _WoodlandVisibility ("Stream visibility", Range(0,1)) = 1
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    half _WoodlandVisibility;

    void ClipStreamVisibility(float2 screenPosition)
    {
        if (_WoodlandVisibility < .999h)
        {
            float noise = frac(52.9829189 * frac(dot(floor(screenPosition), float2(.06711056, .00583715))));
            clip(_WoodlandVisibility - noise - .0001);
        }
    }

    float4 WoodlandWind(float4 vertex, float2 tree)
    {
        float phase = _Time.y * 1.43 + tree.x;
        float gust = sin(phase) * .75 + sin(phase * 2.1) * .25;
        vertex.xz += float2(.032, .018) * (gust * tree.y);
        return vertex;
    }
    ENDCG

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
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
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
                v.vertex = WoodlandWind(v.vertex, v.texcoord1.xy);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);
                ClipStreamVisibility(i.pos.xy);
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
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_shadowcaster
            sampler2D _BranchAtlas;
            half _Cutoff;

            struct ShadowVaryings { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            ShadowVaryings ShadowVertex(appdata_full v)
            {
                ShadowVaryings o;
                o.uv = v.texcoord.xy;
                v.vertex = WoodlandWind(v.vertex, v.texcoord1.xy);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 ShadowFragment(ShadowVaryings i) : SV_Target
            {
                UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);
                ClipStreamVisibility(i.pos.xy);
                clip(tex2D(_BranchAtlas, i.uv).a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}

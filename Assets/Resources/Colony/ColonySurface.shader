Shader "EternalGalaxy/ColonySurface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _SkinTex ("Face", 2D) = "white" {}
        _SkinTint ("Complexion", Color) = (1,1,1,1)
        _Bottom ("Boot height", Float) = 0
        _Clothing ("Uniform", Float) = 0
        _WorldTile ("World tiling", Float) = 0
        _Gloss ("Specular", Range(0, 1)) = 0.06
        _Glow ("Emission", Range(0, 1)) = 0
        _VertexTint ("Vertex tint", Float) = 0
        _HullDetail ("Hull surface detail", Float) = 0
        _WindWeight ("Wind response", Range(0, 1)) = 0
        _SeasonWeight ("Seasonal ground response", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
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
            sampler2D _MainTex, _SkinTex;
            half4 _Color, _SkinTint;
            float _Bottom, _Clothing, _WorldTile;
            half _Gloss, _Glow;
            half _VertexTint, _HullDetail, _WindWeight, _SeasonWeight;
            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            float4 _ColonyWind;
            half _ColonyWetness;
            float _ColonySeason;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                fixed4 tint : COLOR;
                SHADOW_COORDS(3)
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float heightWeight = saturate(v.vertex.y * 0.55);
                float windWave = sin(_Time.y * 1.6 + world.x * 0.19 + world.z * 0.15);
                float2 windDirection = normalize(_ColonyWind.xy + float2(0.001, 0.001));
                world.xz += windDirection * windWave * _ColonyWind.z * _WindWeight * heightWeight * 0.16;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.world = world;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 textureColor;
                if (_WorldTile > 0)
                {
                    half3 blend = abs(n);
                    blend *= blend;
                    blend /= dot(blend, half3(1, 1, 1));
                    float3 tiled = i.world * _WorldTile;
                    textureColor = tex2D(_MainTex, tiled.zy).rgb * blend.x
                        + tex2D(_MainTex, tiled.xz).rgb * blend.y
                        + tex2D(_MainTex, tiled.xy).rgb * blend.z;
                }
                else
                    textureColor = tex2D(_MainTex, i.uv).rgb;
                half3 albedo = textureColor * _Color.rgb * lerp(1, i.tint.rgb, _VertexTint);
                half autumn = saturate(1 - abs(_ColonySeason - 2));
                half winter = saturate(1 - abs(_ColonySeason - 3));
                half seasonalFoliage = _WindWeight * autumn * 0.72h;
                albedo = lerp(albedo, albedo * half3(1.08h, 0.77h, 0.49h), seasonalFoliage);
                albedo = lerp(albedo, albedo * half3(0.72h, 0.81h, 0.77h),
                    _WindWeight * winter * 0.52h);
                half snow = _SeasonWeight * winter * smoothstep(13, 31, i.world.y);
                albedo = lerp(albedo, half3(0.78h, 0.84h, 0.88h), snow * 0.86h);
                albedo *= lerp(1.0h, 0.91h, _ColonyWetness);
                if (_HullDetail > 0.5h)
                {
                    float2 panels = i.uv * float2(4, 3);
                    float2 edges = min(frac(panels), 1 - frac(panels));
                    half seam = smoothstep(0.018, 0.036 + max(fwidth(panels.x), fwidth(panels.y)), min(edges.x, edges.y));
                    half brushed = 0.956h + 0.044h * sin(i.uv.y * 910 + sin(i.uv.x * 69));
                    half tile = 0.92h + 0.12h * frac(sin(dot(floor(panels), float2(23.61, 93.57))) * 7159.67);
                    albedo *= (0.75h + seam * 0.25h) * brushed * tile;
                }

                if (_Clothing > 0.5)
                {
                    float height = i.world.y - _Bottom;
                    half3 face = tex2D(_SkinTex, i.uv).rgb * _SkinTint.rgb;
                    half3 suitColor = lerp(_Color.rgb * 0.55h, _Color.rgb, smoothstep(0.65, 1.15, height));
                    half band = step(0.88, height) * (1 - step(0.94, height));
                    half collar = step(1.40, height) * (1 - step(1.48, height));
                    suitColor = lerp(suitColor, half3(0.075h, 0.10h, 0.13h), saturate(band + collar + (1 - step(0.2, height))));
                    float3 weave = abs(frac(i.world * 110) - 0.5);
                    suitColor *= 0.93h + 0.07h * (weave.x + weave.y + weave.z);
                    albedo = lerp(suitColor, face, smoothstep(1.485, 1.51, height));
                }

                half3 sun = normalize(_WorldSpaceLightPos0.xyz);
                half diffuse = saturate(dot(n, sun));
                half sky = saturate(n.y * 0.5h + 0.5h);
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half rim = pow(1 - saturate(dot(n, eye)), 3) * sky;
                half shadow = SHADOW_ATTENUATION(i);
                half3 ambient = _ColonyAmbient.rgb * lerp(0.56h, 1.0h, sky);
                half3 lit = albedo * (ambient + diffuse * shadow * _ColonySunlight.rgb);
                half surfaceGloss = saturate(_Gloss + _ColonyWetness * 0.52h);
                half glint = pow(saturate(dot(n, normalize(eye + sun))), lerp(12, 72, surfaceGloss));
                lit += (surfaceGloss * glint * shadow * _ColonySunlight.rgb
                    + rim * _ColonyAmbient.rgb * 0.24h) * (surfaceGloss + 0.10h);
                lit += albedo * _Glow;
                half fog = 1 - exp(-max(0, distance(_WorldSpaceCameraPos.xyz, i.world) - 12) * _ColonyFog.a);
                return half4(lerp(lit, _ColonyFog.rgb, fog), 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}

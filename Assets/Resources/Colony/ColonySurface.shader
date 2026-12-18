Shader "EternalGalaxy/ColonySurface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _SkinTex ("Face", 2D) = "white" {}
        _PhotoNormal ("Photographic normal", 2D) = "gray" {}
        _PhotoNormalStrength ("Photographic relief", Range(0, 1)) = 0
        _SkinTint ("Complexion", Color) = (1,1,1,1)
        _Bottom ("Boot height", Float) = 0
        _BodyScale ("Character scale", Float) = 1
        _Clothing ("Uniform", Float) = 0
        _WorldTile ("World tiling", Float) = 0
        _Gloss ("Specular", Range(0, 1)) = 0.06
        _Glow ("Emission", Range(0, 1)) = 0
        _VertexTint ("Vertex tint", Float) = 0
        _SurveyLight ("Fixed space illumination", Range(0, 1)) = 0
        _HullDetail ("Hull surface detail", Float) = 0
        _TerrainDetail ("Valley surface detail", Float) = 0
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
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex, _SkinTex, _PhotoNormal;
            half _PhotoNormalStrength;
            half4 _Color, _SkinTint;
            float _Bottom, _BodyScale, _Clothing, _WorldTile;
            half _Gloss, _Glow, _SurveyLight;
            half _VertexTint, _HullDetail, _TerrainDetail;
            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            float4 _ColonyLamps[12];
            half _ColonyLampStrength;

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
                if (_HullDetail > 0.5h)
                {
                    float2 panels = i.uv * float2(4, 3);
                    float2 edges = min(frac(panels), 1 - frac(panels));
                    half seam = smoothstep(0.018, 0.036 + max(fwidth(panels.x), fwidth(panels.y)), min(edges.x, edges.y));
                    half brushed = 0.956h + 0.044h * sin(i.uv.y * 910 + sin(i.uv.x * 69));
                    half tile = 0.92h + 0.12h * frac(sin(dot(floor(panels), float2(23.61, 93.57))) * 7159.67);
                    albedo *= (0.75h + seam * 0.25h) * brushed * tile;
                }

                if (_TerrainDetail > 2.5h)
                {
                    albedo = lerp(albedo, i.tint.rgb, .22h + i.tint.a * .70h);
                }
                else if (_TerrainDetail > .5h)
                {
                    float2 p = i.world.xz;
                    float warp = sin(p.x * .118 + sin(p.y * .211) * 1.9) * sin(p.y * .191 + p.x * .074);
                    float flecks = tex2D(_MainTex, p * 1.83 + warp * .19).g;
                    float fine = lerp(.68, 1.20, flecks);
                    float exposed = 1 - smoothstep(.47, .83, n.y);
                    half3 sod = lerp(half3(.83,.86,.78), half3(1.11,1.17,.92), warp * .5 + .5);
                    float strata = sin(i.world.y * 1.7 + p.x * .62 + warp * 1.4);
                    half3 rock = half3(.91,.97,1.04) * (.92 + strata * .11);
                    albedo *= lerp(lerp(sod, rock, exposed), rock, step(1.5, _TerrainDetail) * .68) * fine;
                }

                if (_Clothing > 0.5)
                {
                    float height = (i.world.y - _Bottom) / max(.001, _BodyScale);
                    half3 face = tex2D(_SkinTex, i.uv).rgb * _SkinTint.rgb;
                    half3 suitColor = lerp(_Color.rgb * 0.55h, _Color.rgb, smoothstep(0.65, 1.15, height));
                    half band = step(0.88, height) * (1 - step(0.94, height));
                    half collar = step(1.40, height) * (1 - step(1.48, height));
                    suitColor = lerp(suitColor, half3(0.075h, 0.10h, 0.13h), saturate(band + collar + (1 - step(0.2, height))));
                    float3 weave = abs(frac(i.world * 110) - 0.5);
                    suitColor *= 0.93h + 0.07h * (weave.x + weave.y + weave.z);
                    albedo = lerp(suitColor, face, smoothstep(1.485, 1.51, height));
                }

                // Keep relief on the foreground surfaces and fade into geometric normals in the distance.
                float range = distance(_WorldSpaceCameraPos.xyz, i.world);
                float2 normalUV = _WorldTile > 0 ? i.world.xz * _WorldTile : i.uv;
                float2 uvX = ddx(normalUV);
                float2 uvY = ddy(normalUV);
                float3 worldX = ddx(i.world);
                float3 worldY = ddy(i.world);
                UNITY_BRANCH
                if (_PhotoNormalStrength > 0 && range < 58)
                {
                    float3 tanX = cross(worldY, n) * uvX.x + cross(n, worldX) * uvY.x;
                    float3 tanY = cross(worldY, n) * uvX.y + cross(n, worldX) * uvY.y;
                    float normalization = rsqrt(max(.00000001, max(dot(tanX, tanX), dot(tanY, tanY))));
                    half planar = _WorldTile > 0 ? smoothstep(.40h, .74h, n.y) : 1;
                    half strength = _PhotoNormalStrength * (1 - smoothstep(25, 58, range)) * planar;
                    half2 detail = (tex2Dgrad(_PhotoNormal, normalUV, uvX, uvY).rg * 2 - 1) * strength;
                    n = normalize(n + (tanX * detail.x + tanY * detail.y) * normalization);
                }

                half3 sun = normalize(_WorldSpaceLightPos0.xyz);
                half diffuse = saturate(dot(n, sun));
                half sky = saturate(n.y * 0.5h + 0.5h);
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half rim = pow(1 - saturate(dot(n, eye)), 3) * sky;
                half shadow = SHADOW_ATTENUATION(i);
                half3 ambient = lerp(_ColonyAmbient.rgb, half3(0.43h, 0.48h, 0.55h), _SurveyLight) * lerp(0.56h, 1.0h, sky);
                half3 sunlight = lerp(_ColonySunlight.rgb, half3(1.0h, 0.93h, 0.82h), _SurveyLight);
                half3 lit = albedo * (ambient + diffuse * shadow * sunlight);
                UNITY_BRANCH
                if (_ColonyLampStrength > 0 && _SurveyLight < .5h && range < 85 &&
                    abs(i.world.x) < 27 && abs(i.world.y) < 11 && abs(i.world.z) < 27)
                {
                    half lamps = 0;
                    [unroll]
                    for (int lamp = 0; lamp < 12; ++lamp)
                    {
                        float3 offset = _ColonyLamps[lamp].xyz - i.world;
                        float distanceSquared = dot(offset, offset);
                        half falloff = saturate(1 - distanceSquared * _ColonyLamps[lamp].w);
                        half facing = saturate(dot(n, offset) * rsqrt(max(distanceSquared, .05)));
                        lamps += falloff * falloff * lerp(.28h, 1.12h, facing);
                    }
                    lit += albedo * half3(1.0h, .88h, .70h) * saturate(lamps) * _ColonyLampStrength;
                }
                half glint = pow(saturate(dot(n, normalize(eye + sun))), lerp(12, 72, _Gloss));
                lit += (_Gloss * glint * shadow * sunlight + rim * _ColonyAmbient.rgb * 0.24h) * (_Gloss + 0.10h);
                lit += albedo * _Glow;
                half elevation = lerp(1, .53, smoothstep(5, 65, i.world.y) * step(.5, _TerrainDetail));
                half fog = 1 - exp(-max(0, range - 12)
                    * _ColonyFog.a * elevation * (1 - _SurveyLight));
                return half4(lerp(lit, _ColonyFog.rgb, fog), 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}

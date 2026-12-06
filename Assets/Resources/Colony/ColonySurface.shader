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
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _SkinTex;
            half4 _Color, _SkinTint;
            float _Bottom, _Clothing, _WorldTile;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.uv = input.texcoord.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float2 uv = _WorldTile > 0 ? i.world.xz * _WorldTile : i.uv;
                half3 albedo = tex2D(_MainTex, uv).rgb * _Color.rgb;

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

                half diffuse = saturate(dot(n, normalize(half3(-0.45h, 0.78h, -0.5h))));
                half sky = saturate(n.y * 0.5h + 0.5h);
                half3 view = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half rim = pow(1 - saturate(dot(n, view)), 3) * sky;
                half3 lit = albedo * (half3(0.43h, 0.53h, 0.68h) + diffuse * half3(0.73h, 0.64h, 0.50h)) + rim * 0.09h;
                half fog = smoothstep(30, 95, distance(_WorldSpaceCameraPos.xyz, i.world));
                return half4(lerp(lit, half3(0.57h, 0.68h, 0.72h), fog), 1);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/New Eden Planet Flight"
{
    Properties { _MainTex ("Ground detail", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _ColonyAmbient, _ColonySunlight, _ColonyFog, _ColonySunDirection;
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 tint : COLOR; };
            struct Output { float4 vertex : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; fixed4 tint : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.tint;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half distance = length(i.world - _WorldSpaceCameraPos) * .1;
                half water = 1 - i.tint.a;
                half groundDetail = tex2D(_MainTex, i.world.xz * .19).r;
                half ripples = sin(dot(i.world.xz, float2(.94, .71)) + _Time.y * 1.3) *
                    sin(dot(i.world.xz, float2(-.43, 1.37)) - _Time.y * .81);
                half textureBlend = exp2(-distance * .11);
                half textureGain = lerp(1, lerp(.75 + groundDetail * .54, .97 + ripples * .075, water), textureBlend);
                half sun = saturate(dot(normalize(i.normal), normalize(_ColonySunDirection.xyz)));
                half3 lit = i.tint.rgb * textureGain * (_ColonyAmbient.rgb * .87 + _ColonySunlight.rgb * (.13 + sun * .71));
                half haze = 1 - exp2(-distance * (.009 + _ColonyFog.a * .25));
                return fixed4(lerp(lit, _ColonyFog.rgb, haze), 1);
            }
            ENDCG
        }
    }
}

Shader "EternalGalaxy/New Eden Planet Flight"
{
    Properties
    {
        _MainTex ("Ground detail", 2D) = "white" {}
        _ForestTex ("Forest canopy", 2D) = "white" {}
        _ShipContact ("Ship contact", Vector) = (0,0,1,0)
        _PilotContact ("Pilot contact", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _ForestTex;
            float4 _ColonyAmbient, _ColonySunlight, _ColonyFog, _ColonySunDirection;
            float4 _ShipContact, _PilotContact;
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 tint : COLOR; float2 uv : TEXCOORD0; float2 cover : TEXCOORD1; };
            struct Output { float4 vertex : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half canopy : TEXCOORD3; fixed4 tint : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.tint;
                o.uv = v.uv;
                o.canopy = v.cover.x;
                return o;
            }
            half Contact(float2 p, float4 source)
            {
                float2 delta = (p - source.xy) / max(.001, source.z);
                return exp2(-dot(delta, delta) * 2.4) * source.w;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half distance = length(i.world - _WorldSpaceCameraPos) * .1;
                half water = 1 - i.tint.a;
                half3 soil = tex2D(_MainTex, i.uv * 124.0).rgb;
                half broadDetail = tex2D(_MainTex, i.uv * .87).r;
                half groundDetail = lerp(broadDetail, soil.r, exp2(-distance * 9));
                half ripples = sin(dot(i.uv, float2(.94, .71)) + _Time.y * 1.3) *
                    sin(dot(i.uv, float2(-.43, 1.37)) - _Time.y * .81);
                half textureBlend = exp2(-distance * .11);
                half textureGain = lerp(1, lerp(.75 + groundDetail * .54, .97 + ripples * .075, water), textureBlend);
                half3 normal = normalize(i.normal);
                half3 sunlight = normalize(_ColonySunDirection.xyz);
                half sun = saturate(dot(normal, sunlight));
                half3 view = normalize(_WorldSpaceCameraPos - i.world);
                half scree = (1 - smoothstep(.60, .91, normal.y)) * (1 - water);
                half3 earth = lerp(i.tint.rgb, half3(.39,.375,.34) * (.65 + groundDetail * .61), scree * .71);
                float uvGradient = dot(abs(ddx(i.uv)) + abs(ddy(i.uv)), float2(1,1));
                half useSoil = step(.0000001, uvGradient) * (1 - smoothstep(.015,.39,distance)) * (1 - water);
                half3 naturalSoil = soil * lerp(half3(1.27, 1.39, 1.17), half3(1.36, 1.36, 1.34), scree) *
                    lerp(half3(.85,.89,.76), half3(1.1,1.11,1.05), saturate(i.tint.g * 2.4));
                earth = lerp(earth, naturalSoil, .79 * useSoil);
                // The terrain texture represents continuous canopy beyond the modeled tree stands.
                half canopies = tex2D(_MainTex, i.uv * 21.3).g;
                half clearings = smoothstep(.33, .72, broadDetail * .69 + canopies * .31);
                half woodland = smoothstep(.16, .69, i.canopy + (clearings - .5h) * .30h) *
                    smoothstep(.08, .68, distance) * (1 - water) * (1 - .7h * scree);
                half crownDetail = (1 - smoothstep(.35h, 2.4h, distance)) * woodland;
                half3 leafCover = lerp(earth * .74h, half3(.13h, .24h, .15h), .47h + clearings * .21h);
                UNITY_BRANCH
                if (crownDetail > .01h)
                {
                    float2 crownUv = i.uv * 2.0;
                    half3 crowns = tex2D(_ForestTex, crownUv).rgb;
                    float2 rotated = float2(dot(crownUv, float2(.80,.60)), dot(crownUv, float2(-.60,.80)));
                    half3 alternate = tex2D(_ForestTex, rotated * .81 + .31).rgb;
                    half3 nearCanopy = lerp(crowns, alternate, smoothstep(.24h, .76h, broadDetail)) * 1.38h;
                    leafCover = lerp(leafCover, nearCanopy, crownDetail * .65h);
                }
                earth = lerp(earth, leafCover, woodland * .81h);
                half3 lit = earth * textureGain * (_ColonyAmbient.rgb * .87 + _ColonySunlight.rgb * (.13 + sun * .71));
                half3 waveNormal = normalize(half3(ripples * .035, 1, sin(i.uv.y * 10 + _Time.y * .83) * .035));
                half fresnel = pow(1 - saturate(dot(waveNormal, view)), 3.2);
                half specular = pow(saturate(dot(reflect(-sunlight, waveNormal), view)), 24);
                half3 reflection = lerp(half3(.28,.46,.54), _ColonyFog.rgb, .4);
                half3 river = lerp(i.tint.rgb * (.63 + .09 * ripples), reflection, fresnel * .77) +
                    _ColonySunlight.rgb * specular * .72;
                lit = lerp(lit, river * (.43 + _ColonySunlight.r * .51), water);
                lit *= 1 - saturate(Contact(i.world.xz, _ShipContact) + Contact(i.world.xz, _PilotContact));
                half haze = 1 - exp2(-distance * (.009 + _ColonyFog.a * .25));
                return fixed4(lerp(lit, _ColonyFog.rgb, haze), 1);
            }
            ENDCG
        }
    }
}

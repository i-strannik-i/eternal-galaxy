Shader "EternalGalaxy/OrbitalBody"
{
    Properties
    {
        _MainTex ("Surface albedo", 2D) = "gray" {}
        _Clouds ("Cloud cover", 2D) = "black" {}
        _Atmosphere ("Atmosphere tint", Color) = (0,0,0,0)
        _StarTint ("Stellar tint", Color) = (1,1,1,1)
        _Style ("Body type", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "CelestialSky.cginc"
            sampler2D _MainTex, _Clouds;
            half4 _Atmosphere, _StarTint;
            float _Style, _Longitude;
            float3 _LightDirection;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
            };
            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.local = input.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return o;
            }

            float SolarNoise(float3 subpoint)
            {
                float3 index = floor(subpoint);
                float3 position = frac(subpoint);
                position *= position * (3 - 2 * position);
                float number = dot(index, float3(1, 53, 137));
                float4 lower = frac(sin(number + float4(0, 1, 53, 54)) * 43758.5453);
                float4 upper = frac(sin(number + float4(137, 138, 190, 191)) * 43758.5453);
                float4 slice = lerp(lower, upper, position.z);
                return lerp(lerp(slice.x, slice.y, position.x), lerp(slice.z, slice.w, position.x), position.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 local = normalize(i.local);
                half3 normal = normalize(i.normal);
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - i.world);
                half facing = saturate(dot(normal, eye));
                if (_Style > 2.5)
                {
                    float3 convection = local + _Longitude * 17;
                    float activity = SolarNoise(convection * 4.7);
                    float drift = SolarNoise(convection * 12 + _Time.y * .022);
                    float3 granulePosition = convection * 64 + float3(drift, activity, drift * activity) * 3.8;
                    float granules = SolarNoise(granulePosition);
                    float pores = SolarNoise(granulePosition * 2.71);
                    half cell = smoothstep(.27, .73, granules * .83 + pores * .17);
                    half activeRegion = smoothstep(.4, .85, drift * .55 + activity * .45);
                    half spots = smoothstep(.38, .77, activity) * smoothstep(.53, .88, drift);
                    half limb = pow(facing, .43h);
                    half3 bright = lerp(_StarTint.rgb, half3(1, .99, .94), limb * .7h);
                    half plasma = (.66h + .45h * limb) * (.83h + cell * .19h + activeRegion * .15h - spots * .36h);
                    half3 surface = bright * plasma;
                    surface += (1 - smoothstep(.0h, .19h, facing)) * bright * .21h;
                    return half4(surface, 1);
                }

                float2 uv = CelestialPanoramaUV(local);
                uv.x = frac(uv.x + _Longitude);
                half3 albedo = tex2D(_MainTex, uv).rgb;
                half sunElevation = dot(normal, normalize(_LightDirection));
                half softness = _Style > 0.5h ? 0.12h : 0.026h;
                half day = smoothstep(-softness, softness, sunElevation);
                half shade = pow(saturate(sunElevation), 0.61h);
                half3 light = half3(1.0h, 0.94h, 0.83h) * (shade * 1.16h + day * softness);
                half limbScatter = pow(1 - facing, 3.1h) * smoothstep(-0.2h, 0.41h, sunElevation);
                half3 color = albedo * light + albedo * half3(0.021h, 0.029h, 0.045h);

                if (_Style > 0.5h && _Style < 1.5h)
                {
                    float2 movingClouds = uv;
                    movingClouds.x = frac(uv.x + _Time.y * 0.0016);
                    half cloud = tex2D(_Clouds, movingClouds).r;
                    half cloudShadow = tex2D(_Clouds, float2(frac(movingClouds.x - 0.007), movingClouds.y + 0.003)).r;
                    half3 reflection = normalize(normalize(_LightDirection) + eye);
                    half water = saturate((albedo.b - albedo.r) * 4.2h);
                    color *= 1 - cloudShadow * 0.26h * day;
                    color += water * pow(saturate(dot(normal, reflection)), 58.0h) * day * (1 - cloud) * 0.54h;
                    color = lerp(color, half3(0.74h, 0.83h, 0.91h) * (0.038h + light), cloud * 0.83h);
                }
                color += _Atmosphere.rgb * _Atmosphere.a * (limbScatter * 0.76h + day * 0.034h);
                return half4(color / (1 + color * 0.22h), 1);
            }
            ENDCG
        }
    }
}

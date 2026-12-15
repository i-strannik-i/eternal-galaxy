Shader "EternalGalaxy/NewEdenRiver"
{
    Properties
    {
        _CloudReflection ("Reflected sky", 2D) = "gray" {}
        _RiverReflection ("Valley reflection", 2D) = "black" {}
        _ReflectValley ("Use valley reflection", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CelestialSky.cginc"
            sampler2D _CloudReflection, _RiverReflection;
            half _ReflectValley;
            float4 _EdenWaterWeather;

            half4 _ColonyAmbient, _ColonySunlight, _ColonyFog;
            half3 _ColonySunDirection;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float across : TEXCOORD1;
                float4 screen : TEXCOORD2;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.across = input.texcoord.x;
                output.screen = ComputeScreenPos(output.position);
                return output;
            }

            float NoiseHash(float2 v)
            {
                float3 p = frac(v.xyx * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f *= f * (3 - 2 * f);
                return lerp(lerp(NoiseHash(i), NoiseHash(i + float2(1,0)), f.x),
                    lerp(NoiseHash(i + float2(0,1)), NoiseHash(i + 1), f.x), f.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float drift = p.y + _Time.y * 1.06;
                float2 flow = float2(p.x * 1.21, drift * 2.8);
                float2 micro = float2(p.x * 5.37, drift * 7.83);
                half broad = Noise(flow);
                half fine = Noise(micro);
                half2 wave = half2(Noise(flow + float2(.32,0)) - broad, Noise(flow + float2(0,.37)) - broad);
                half2 choppy = half2(Noise(micro + float2(.41,0)) - fine, Noise(micro + float2(0,.42)) - fine);
                half rain = _EdenWaterWeather.y * (Noise(micro * 2.9 + _Time.y * 1.8) - .5);
                half2 slope = wave * .19h + choppy * .093h + rain * .034h;
                half3 normal = normalize(half3(slope.x, 1, slope.y));

                float3 toCamera = _WorldSpaceCameraPos.xyz - input.world;
                half3 view = normalize(toCamera);
                half fresnel = pow(1 - saturate(dot(normal, view)), 3.4h);
                half edge = abs(input.across * 2 - 1);
                half shallow = smoothstep(.26h, .79h, edge);
                half bedNoise = sin(p.x * 5.43 + sin(p.y * 6.1)) * sin(p.y * 3.61 + p.x);
                half3 bed = half3(.28,.28,.16) * (.79 + .21 * bedNoise);
                half3 albedo = lerp(half3(.048,.15,.168), bed, shallow * .78);
                half3 direction = reflect(-view, normal);
                float2 uv = CelestialPanoramaUV(direction);
                half3 clouds = tex2D(_CloudReflection, float2(frac(uv.x + _EdenWaterWeather.x),uv.y)).rgb;
                clouds = clouds / (1 + clouds);
                half horizon = 1 - saturate(direction.y * 2.4h);
                half3 reflection = lerp(_ColonyAmbient.rgb * half3(.32,.54,.73),_ColonyFog.rgb,horizon);
                reflection += clouds * (.19h + .16h * horizon) * _EdenWaterWeather.z;
                if (_ReflectValley > .5h)
                {
                    float2 screen = input.screen.xy / input.screen.w;
                    float2 waterUV = saturate(screen + slope * float2(.17, .091));
                    half3 valley = tex2D(_RiverReflection, waterUV).rgb;
                    reflection = lerp(reflection, valley, .88h);
                }
                half3 halfVector = normalize(_ColonySunDirection + view);
                half glint = pow(saturate(dot(normal,halfVector)), 31.0h)
                    + pow(saturate(dot(normal,halfVector)), 91.0h) * 1.1h;
                half foam = smoothstep(.49h,.61h,edge) * (1-smoothstep(.63h,.76h,edge))
                    * smoothstep(.48h,.82h,Noise(flow * 1.9));
                half3 daylight = _ColonyAmbient.rgb + _ColonySunlight.rgb * .33h;
                half3 lit = lerp(albedo * daylight, reflection, .07h + .82h * fresnel)
                    + _ColonySunlight.rgb * glint * .60h + foam * daylight * half3(.24,.31,.29);

                float distanceToCamera = length(toCamera);
                half fog = 1 - exp(-max(0, distanceToCamera - 12) * _ColonyFog.a);
                return half4(lerp(lit, _ColonyFog.rgb, fog), 1);
            }
            ENDCG
        }
    }
}

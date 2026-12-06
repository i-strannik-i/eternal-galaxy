Shader "EternalGalaxy/PrototypeFlat"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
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

            fixed4 _Color;

            struct Varyings
            {
                float4 position : SV_POSITION;
                half shade : TEXCOORD0;
            };

            Varyings Vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                half3 normal = UnityObjectToWorldNormal(input.normal);
                output.shade = 0.45h + 0.55h * saturate(dot(normal, half3(-0.4h, 0.8h, -0.44h)));
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                return fixed4(_Color.rgb * input.shade, _Color.a);
            }
            ENDCG
        }
    }
}

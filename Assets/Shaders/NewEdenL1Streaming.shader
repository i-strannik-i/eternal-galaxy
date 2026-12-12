Shader "Eternal Galaxy/New Eden/L1 Streaming Diagnostic"
{
    Properties
    {
        _Color ("Color", Color) = (0.32, 0.45, 0.25, 1)
        _Morph ("Child morph", Range(0,1)) = 0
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

            float4 _Color;
            float _Morph;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float3 targetPosition : TEXCOORD1;
                float3 targetNormal : TEXCOORD2;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 position = lerp(input.position.xyz, input.targetPosition, _Morph);
                float3 normal = lerp(input.normal, input.targetNormal, _Morph);
                output.position = UnityObjectToClipPos(float4(position, 1));
                // Interpolate the same unnormalised normal field in L0 and L1.
                output.normal = mul(normal, (float3x3)unity_WorldToObject);
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float3 light = normalize(float3(0.05, 0.83, 0.48));
                float amount = saturate(dot(normalize(input.normal), light));
                return fixed4(_Color.rgb * (0.27 + 0.73 * amount), 1);
            }
            ENDCG
        }
    }
}

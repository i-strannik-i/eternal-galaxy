Shader "EternalGalaxy/RouteMarkers"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 vert(float4 vertex : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(vertex);
            }

            fixed4 frag() : SV_Target
            {
                return fixed4(0.35, 1.0, 0.83, 0.83);
            }
            ENDCG
        }
    }
}

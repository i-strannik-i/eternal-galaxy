#ifndef EG_ORBITAL_SHELL_INCLUDED
#define EG_ORBITAL_SHELL_INCLUDED
#include "UnityCG.cginc"

float4 _SunDirection;
float _Strength;

struct ShellVaryings
{
    float4 clip : SV_POSITION;
    float3 world : TEXCOORD0;
    float3 local : TEXCOORD1;
};

ShellVaryings ShellVertex(float4 vertex : POSITION)
{
    ShellVaryings output;
    output.clip = UnityObjectToClipPos(vertex);
    output.world = mul(unity_ObjectToWorld, vertex).xyz;
    output.local = vertex.xyz;
    return output;
}
#endif

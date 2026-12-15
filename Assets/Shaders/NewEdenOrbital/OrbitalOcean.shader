Shader "EternalGalaxy/NewEden/Orbital Ocean"
{
    Properties
    {
        _Climate ("Climate model", 2D) = "gray" {}
        _DemOptics ("DEM optical field", 2D) = "black" {}
        _DemSouthPole ("Southern optical field", Vector) = (0,0,0,0)
        _DemNorthPole ("Northern optical field", Vector) = (0,0,0,0)
        _ReliefContrast ("Visual slope lighting gain", Range(0, 3)) = 1.85
        _ShoreMask ("Candidate land classes", 2D) = "black" {}
        _ShoreTint ("Candidate outline", Color) = (0,0,0,0)
        _SunDirection ("World sun direction", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SurfaceVertex
            #pragma fragment ShadeSurface
            #define EG_OPTICAL_WATER 1
            #include "OrbitalSurface.cginc"
            ENDCG
        }
    }
}

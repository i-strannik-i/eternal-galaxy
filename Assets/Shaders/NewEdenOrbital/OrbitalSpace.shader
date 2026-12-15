Shader "EternalGalaxy/NewEden/Orbital Space"
{
    Properties { _GalacticMap ("Stellar panorama", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        UsePass "EternalGalaxy/OrbitSky/STELLAR_SKY"
    }
}

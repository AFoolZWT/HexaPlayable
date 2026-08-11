Shader "HexaSort/BeltVertexColor"
{
    Properties
    {
        _Metallic ("Metallic", Range(0,1)) = 0.55
        _Glossiness ("Smoothness", Range(0,1)) = 0.35
        _AmbientBoost ("Ambient Boost", Range(0,2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 150

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        struct Input
        {
            float4 vertexColor : COLOR;
        };

        half _Metallic;
        half _Glossiness;
        half _AmbientBoost;

        void vert(inout appdata_full v)
        {
            // pass through vertex color
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = IN.vertexColor;
            o.Albedo = c.rgb;
            o.Emission = c.rgb * _AmbientBoost;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

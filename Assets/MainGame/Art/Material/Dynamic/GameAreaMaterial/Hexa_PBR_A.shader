Shader "Custom/Hexa_PBR_A"
{
    Properties
    {
        [Header(Base Settings)]
        _Color ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Albedo Map", 2D) = "white" {}

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,0)

        [Header(Specular Highlight)]
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0.01, 1)) = 0.5
        _SpecularIntensity ("Specular Intensity", Range(0, 5)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300

        CGPROGRAM
        // Use custom lighting model 'MatCap'
        // fullforwardshadows: Enable shadows for all light types
        // keepalpha: Keep alpha channel for transparency if needed (though we are opaque)
        #pragma surface surf CustomSpecular fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldNormal;
        };

        fixed4 _Color;
        
        fixed4 _EmissionColor;

        fixed4 _SpecularColor;
        half _Glossiness;
        half _SpecularIntensity;

        // Custom Surface Output Structure
        struct SurfaceOutputCustom
        {
            fixed3 Albedo;
            fixed3 Normal;
            fixed3 Emission;
            half Specular;
            half Gloss;
            half Alpha;
        };

        // Custom Lighting Model
        // Handles Diffuse (Real Lights) + Shadows (Atten) + Static Highlight
        half4 LightingCustomSpecular(SurfaceOutputCustom s, half3 lightDir, half atten)
        {
            // 1. Standard Diffuse (Lambert)
            half NdotL = saturate(dot(s.Normal, lightDir));
            half3 diffuse = s.Albedo * _LightColor0.rgb * NdotL * atten;

            // 2. View-Independent Specular (Light-Locked Highlight)
            // Replaces Blinn-Phong to ensure highlight does not move with camera
            // Uses a high power of NdotL to create a sharp "hotspot" facing the light
            float specPower = exp2(10.0 * s.Gloss + 1.0);
            float specTerm = pow(NdotL, specPower);
            
            half3 specular = _SpecularColor.rgb * _LightColor0.rgb * specTerm * s.Specular * atten;

            // Combine
            half4 c;
            c.rgb = diffuse + specular;
            c.a = s.Alpha;
            return c;
        }

        void surf (Input IN, inout SurfaceOutputCustom o)
        {
            // 1. Base Albedo
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;

            // Pass Specular parameters to lighting function
            o.Gloss = _Glossiness;
            o.Specular = _SpecularIntensity;

            // 2. Emission (Self-Illumination)
            // Use _EmissionColor directly (HDR handles intensity)
            o.Emission = _EmissionColor.rgb;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

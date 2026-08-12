Shader "Custom/GradientLit"
{
    Properties
    {
        _Color1 ("Color 1", Color) = (1, 0, 0, 1)
        _Color2 ("Color 2", Color) = (0, 0, 1, 1)
        _GradientStart ("Gradient Start", Float) = -0.5
        _GradientEnd ("Gradient End", Float) = 0.5
        _Sharpness ("Sharpness", Range(0.1, 10)) = 1
        _Direction ("Gradient Direction", Vector) = (1, 0, 0, 0)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _LightDir ("Light Direction", Vector) = (0.5, 1, 0.5, 0)
        _LightIntensity ("Light Intensity", Range(0, 2)) = 1
        _Ambient ("Ambient", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color1;
            fixed4 _Color2;
            float _GradientStart;
            float _GradientEnd;
            float _Sharpness;
            float3 _Direction;
            float3 _LightDir;
            float _LightIntensity;
            float _Ambient;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 localPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.localPos = v.vertex.xyz;
                // 法线转到世界空间
                o.worldNormal = normalize(UnityObjectToWorldNormal(v.normal));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // === 渐变计算（对象空间） ===
                float3 localDir = normalize(mul((float3x3)unity_WorldToObject, _Direction));
                float proj = dot(i.localPos, localDir);
                float t = saturate((proj - _GradientStart) / (_GradientEnd - _GradientStart));
                t = saturate(pow(t, _Sharpness));
                fixed4 gradColor = lerp(_Color1, _Color2, t);

                // === 虚拟光照（Lambert） ===
                float3 lightDir = normalize(_LightDir);
                float NdotL = saturate(dot(i.worldNormal, lightDir));
                float lighting = _Ambient + NdotL * _LightIntensity;

                // === 纹理 ===
                fixed4 tex = tex2D(_MainTex, i.uv);

                // === 输出 ===
                fixed4 col;
                col.rgb = gradColor.rgb * tex.rgb * lighting;
                col.a = gradColor.a * tex.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}

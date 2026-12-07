// A tiny unlit shader with built-in face shading (top bright, sides darker), so flat-coloured blocks
// look 3D without any lights. Works in the Built-in pipeline and in URP.
// It lives in Resources so it is always included in builds (including WebGL).
Shader "Cafe/Block"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _Shade ("Face shading amount", Range(0,1)) = 1
        _Glow ("Highlight glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Shade;
            float _Glow;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float shade : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                // In this game "up" is -Z. Light comes from above, a bit from the front-left.
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float3 toLight = normalize(float3(-0.35, -0.45, -0.82));
                float d = saturate(dot(n, toLight));
                float lit = 0.58 + 0.5 * d;
                o.shade = lerp(1.0, lit, _Shade);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                clip(c.a - 0.5);
                c.rgb *= i.shade;
                c.rgb += _Glow * fixed3(1.0, 0.9, 0.45);
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
}

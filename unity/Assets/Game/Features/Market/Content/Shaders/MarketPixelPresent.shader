// Shows the low-resolution world render on screen with hard pixels and a limited, dithered palette.
Shader "Market/PixelPresent"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Levels ("Levels per channel", Float) = 7
        _Dither ("Dither", Float) = 0.6
        _Saturation ("Saturation", Float) = 1.12
        _TexelSize ("Low-res size (w, h, 1/w, 1/h)", Vector) = (480, 270, 0.00208, 0.0037)
        _GammaOut ("Write display values (VR eye pictures)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Levels, _Dither, _Saturation, _GammaOut;
            float4 _TexelSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float Bayer(float2 p)
            {
                int2 q = int2(fmod(floor(p), 4.0));
                static const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[q.y * 4 + q.x] + 0.5) / 16.0 - 0.5;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Sample the centre of the low-res texel so every screen pixel of it gets one colour.
                float2 texel = floor(i.uv * _TexelSize.xy);
                float2 uv = (texel + 0.5) * _TexelSize.zw;
                // Quantise in display (gamma) space so the dark night keeps its steps.
                float3 c = LinearToGammaSpace(tex2D(_MainTex, uv).rgb);
                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = max(0, lerp(l.xxx, c, _Saturation));
                float n = max(2, _Levels) - 1;
                c = floor(c * n + 0.5 + Bayer(texel) * _Dither) / n;
                return fixed4(_GammaOut > 0.5 ? saturate(c) : GammaToLinearSpace(saturate(c)), 1);
            }
            ENDCG
        }
    }
}

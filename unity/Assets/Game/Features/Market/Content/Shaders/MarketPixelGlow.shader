// Additive light halos and wet-street reflections, faded by distance fog.
Shader "Market/PixelGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CameraFade ("Foreground visibility", Range(0, 1)) = 1
        _Cut ("Cut away near player", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "MarketPixelCommon.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _CameraFade, _Cut;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 wpos : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                // Halos of rooftop and overhead pieces go with them in the cutaway.
                if (_Cut > 1.5 && -i.wpos.z > MkCutHeight(i.wpos.xy) + 0.05) discard;
                float d = distance(_WorldSpaceCameraPos.xyz, i.wpos);
                float f = saturate((d - _MkFog.x) / max(0.001, _MkFog.y - _MkFog.x)) * _MkFogColor.a;
                c.a *= (1 - f) * _CameraFade * MkNearFade(i.wpos);
                return c;
            }
            ENDCG
        }
    }
}

// Things drawn over each eye's finished picture in VR: the floating UI panel, controller rays, reticles, the teleport
// mark, the comfort vignette and fades. The eye picture stores display (gamma) values, so this writes them too.
Shader "Market/XrOverlay"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Unpremultiply ("UI render: undo the transparent clear's double alpha", Float) = 0
        _Lit ("Vertex colour shading (controllers)", Float) = 0
        _Out ("Write linear values (the screen's spectator view)", Float) = 0
        _NearFade ("Fade out within this distance of the eye (rays)", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
        _ZWrite ("Depth write", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite [_ZWrite]
        ZTest [_ZTest]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Unpremultiply, _Lit, _Out, _NearFade;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 wpos : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Lit > 0.5)
                {
                    // Up is −z in the market; a soft key light from above and a little ambient.
                    float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                    o.color.rgb *= 0.55 + 0.45 * saturate(-n.z * 0.8 + 0.3);
                }
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                if (_Unpremultiply > 0.5)
                {
                    // The UI drew straight-alpha onto a clear target, leaving colour × a and alpha × a.
                    float a = sqrt(saturate(c.a));
                    c.rgb = a > 0.001 ? c.rgb / a : 0;
                    c.a = a;
                }
                if (_Out > 0.5) return fixed4(GammaToLinearSpace(saturate(c.rgb)), 1);
                c *= _Color * i.color;
                // A ray passing right by one eye would draw as a wedge in that eye only.
                if (_NearFade > 0) c.a *= saturate((distance(_WorldSpaceCameraPos.xyz, i.wpos) - _NearFade) / _NearFade);
                return fixed4(LinearToGammaSpace(saturate(c.rgb)), saturate(c.a));
            }
            ENDCG
        }
    }
}

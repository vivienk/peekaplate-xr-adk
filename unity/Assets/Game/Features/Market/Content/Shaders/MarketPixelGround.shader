// The wet street: lit like the rest of the market, mirroring the neon above it in its dark, rain-rippled stones.
Shader "Market/PixelGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Emissive ("Art glow", Float) = 0.8
        _Wrap ("Light wrap", Float) = 0.45
        _Cut ("Cut away near player", Float) = 0
        _MeshNormals ("Use mesh normals", Float) = 0
        _ViewPush ("Pull toward camera", Float) = 0
        _WetBoost ("Wetness boost", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "MarketPixelCommon.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Emissive, _Wrap, _Cut, _MeshNormals, _ViewPush;
            sampler2D _MkReflTex;
            float _MkWet, _WetBoost;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 wpos : TEXCOORD1;
                float3 nrm : TEXCOORD2;
                float4 spos : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                // Cutaway blocks in the foreground sink to their plinth.
                if (_Cut > 0.5 && _Cut < 1.5) w.z = max(w.z, -MkCutHeight(w.xy));
                // People draw a little nearer the camera, so a counter or a bench never swallows them.
                w += normalize(_WorldSpaceCameraPos.xyz - w) * _ViewPush;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                o.wpos = w;
                float3 spriteN = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 0, -1)));
                o.nrm = _MeshNormals > 0.5 ? UnityObjectToWorldNormal(v.normal) : spriteN;
                o.spos = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                float a = tex.a * i.color.a;
                float2 pixel = i.pos.xy;
                clip(a - MkBayer(pixel) * 0.98 - 0.01);
                // Rooftop pieces in the cutaway are left out rather than squashed.
                if (_Cut > 1.5 && -i.wpos.z > MkCutHeight(i.wpos.xy) + 0.05) discard;
                float3 albedo = tex.rgb * i.color.rgb;
                float3 col = MkShade(albedo, i.wpos, normalize(i.nrm), _Wrap, _Emissive);
                // Wet stones mirror what stands above them; dark gaps and puddles hold the most water.
                float2 suv = i.spos.xy / i.spos.w;
                float t = _Time.y;
                float2 rip = float2(sin(i.wpos.y * 11.0 + t * 2.7) + sin(i.wpos.x * 5.0 - t * 1.3), cos(i.wpos.x * 9.0 + t * 2.1)) * 0.0022;
                // Light smears down the wet stones in long broken streaks; only the bright lights carry far.
                float3 refl = 0;
                float wsum = 0;
                for (int k = 0; k < 7; k++)
                {
                    float fk = k;
                    float2 o = float2(sin(fk * 2.3 + i.wpos.y * 3.0) * 0.0015, fk * 0.011);
                    float3 r = tex2D(_MkReflTex, suv + rip + o).rgb;
                    float wk = 1.0 / (1.0 + fk * 0.6);
                    // Rough stones pick up bright sign strokes and lanterns. Midtones from the
                    // buildings fade before they read as a second row of storefronts on the street.
                    r = max(r - (k == 0 ? 0.24 : 0.42), 0);
                    refl += r * wk;
                    wsum += wk;
                }
                refl /= wsum;
                float pool = saturate((_WetBoost - 1) * 1.7);
                float3 waterReflection = tex2D(_MkReflTex, suv + rip * 0.35).rgb;
                refl = lerp(refl * 1.24, max(waterReflection - 0.12, 0) * 0.82, pool);
                float lum = dot(albedo, float3(0.3, 0.59, 0.11));
                float wet = saturate(_MkWet * _WetBoost) * saturate(1.15 - lum * 1.8 / _WetBoost);
                col += refl * wet;
                return fixed4(MkFog(col, i.wpos), 1);
            }
            ENDCG
        }
    }
}

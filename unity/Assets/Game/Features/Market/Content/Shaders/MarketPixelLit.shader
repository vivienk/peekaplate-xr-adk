// Opaque-cut sprites and meshes of the 3D market, lit by the point lights, with screen-door fades.
Shader "Market/PixelLit"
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
        _NearKeep ("Never dissolve near the eyes (VR controllers)", Float) = 0
        _SurfaceGrain ("Tile-space pixel grain", Float) = 0
        _CameraFade ("Foreground visibility", Range(0, 1)) = 1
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
            float _Emissive, _Wrap, _Cut, _MeshNormals, _ViewPush, _SurfaceGrain, _CameraFade, _NearKeep;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 wpos : TEXCOORD1;
                float3 nrm : TEXCOORD2;
                half plinth : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.plinth = 0;
                if (_Cut > 0.5 && _Cut < 1.5)
                {
                    float originalHeight = w.z;
                    w.z = max(w.z, -MkCutHeight(w.xy));
                    o.plinth = saturate((w.z - originalHeight) * 1.75);
                }
                // People draw a little nearer the camera, so a counter or a bench never swallows them.
                w += normalize(_WorldSpaceCameraPos.xyz - w) * _ViewPush;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                o.wpos = w;
                float3 spriteN = normalize(mul((float3x3)unity_ObjectToWorld, float3(0, 0, -1)));
                o.nrm = _MeshNormals > 0.5 ? UnityObjectToWorldNormal(v.normal) : spriteN;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.nrm);
                float2 uv = i.uv;
                if (_SurfaceGrain > 0.5)
                {
                    float3 facing = abs(n);
                    uv = (facing.z >= max(facing.x, facing.y) ? i.wpos.xy :
                        facing.y >= facing.x ? i.wpos.xz : i.wpos.yz) * 0.25;
                }
                fixed4 tex = tex2D(_MainTex, uv);
                float a = tex.a * i.color.a * _CameraFade * (_NearKeep > 0.5 ? 1 : MkNearFade(i.wpos));
                float2 pixel = i.pos.xy;
                clip(a - MkBayer(pixel) * 0.98 - 0.01);
                // Rooftop pieces in the cutaway are left out rather than squashed.
                if (_Cut > 1.5 && -i.wpos.z > MkCutHeight(i.wpos.xy) + 0.05) discard;
                float3 albedo = tex.rgb * i.color.rgb;
                float3 plinthColor = float3(0.028, 0.024, 0.052) + dot(albedo, float3(0.3, 0.59, 0.11)) * 0.2;
                albedo = lerp(albedo, plinthColor, i.plinth * 0.7);
                float3 col = MkShade(albedo, i.wpos, n, _Wrap, _Emissive);
                return fixed4(MkFog(col, i.wpos), 1);
            }
            ENDCG
        }
    }
}

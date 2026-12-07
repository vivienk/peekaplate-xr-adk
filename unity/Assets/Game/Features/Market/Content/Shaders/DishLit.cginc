// The AR Portal's painted lighting (no real-time lights): warm key from front-right-above, cyan rim from back-left,
// magenta rim from back-right, indigo/plum sky-ground ambient and a weak front fill. Computed in view space, so the
// dish keeps the hero target's lighting from every orbit angle. Nimble Fox.
#include "UnityCG.cginc"

fixed4 _Color;
half _Gloss;     // Ns / 250
half _Spec;      // Ks (grey)
half _Emission;  // 0 = lit, > 0 = glowing holo parts
half _Alpha;     // fade multiplier
half _HoloTint;  // 0 in the portal, ~0.35 for the order holograms

sampler2D _MainTex;
float4 _MainTex_ST;
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
struct v2f
{
    float4 pos : SV_POSITION;
    float3 vn : TEXCOORD0;
    float3 vp : TEXCOORD1;
    float4 sp : TEXCOORD2;
    float2 uv : TEXCOORD3;
};

v2f vert(appdata v)
{
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.vn = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
    o.vp = UnityObjectToViewPos(v.vertex);
    o.sp = ComputeScreenPos(o.pos);
    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    return o;
}

half3 DishLight(v2f i, half3 baseCol, out half fres)
{
    float3 n = normalize(i.vn);
    float3 v = unity_OrthoParams.w > 0.5 ? float3(0, 0, 1) : normalize(-i.vp);
    if (dot(n, v) < 0) n = -n; // thin open shells (leaves, paper) light from both sides
    const float3 keyDir = normalize(float3(0.55, 0.7, 0.55));
    const half3 keyCol = half3(1.0, 0.9, 0.78) * 1.05;
    const float3 fillDir = normalize(float3(-0.5, 0.15, 0.85));
    const half3 fillCol = half3(0.30, 0.32, 0.55) * 0.35;
    const float3 cyanDir = normalize(float3(-0.75, 0.35, -0.55));
    const float3 magDir = normalize(float3(0.75, 0.35, -0.55));
    const half3 cyan = half3(0.18, 0.90, 1.0);
    const half3 magenta = half3(1.0, 0.25, 0.71);
    half3 ambient = lerp(half3(0.16, 0.08, 0.17), half3(0.20, 0.22, 0.42), saturate(n.y * 0.5 + 0.5));

    half nk = saturate(dot(n, keyDir));
    half3 diffuse = baseCol * (ambient + keyCol * nk + fillCol * saturate(dot(n, fillDir)));

    float ns = max(4.0, _Gloss * 250.0);
    float3 h = normalize(keyDir + v);
    half spec = pow(saturate(dot(n, h)), ns) * _Spec * (0.35 + ns / 160.0) * (nk > 0 ? 1 : 0);

    fres = pow(1.0 - saturate(dot(n, v)), 3.0);
    half3 rim = cyan * saturate(dot(n, cyanDir) * 0.8 + 0.25) * fres + magenta * saturate(dot(n, magDir) * 0.8 + 0.25) * fres;
    rim += cyan * saturate(dot(n, cyanDir)) * 0.18 + magenta * saturate(dot(n, magDir)) * 0.18;

    half3 lit = diffuse + keyCol * spec + rim * 0.75;
    return lerp(lit, baseCol * 1.35, saturate(_Emission));
}

Shader "Game/DishHologram"
{
    Properties
    {
        _Color ("Colour (Kd, alpha d)", Color) = (1,1,1,1)
        _Gloss ("Ns / 250", Range(0,1)) = 0.16
        _Spec ("Ks", Range(0,1)) = 0.4
        _Emission ("Emission", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 0.9
        _HoloTint ("Holo tint", Range(0,1)) = 0.3
        _MainTex ("Base Color", 2D) = "white" {}
    }
    SubShader
    {
        // A served dish floating over the Order Portal in the 2D street: depth first so the model hides its own back,
        // then a see-through, cyan-tinted colour pass with faint scan rows. Sorted with the sprites by sorting order.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite On ColorMask 0 Cull Back
        }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DishLit.cginc"
            fixed4 frag(v2f i) : SV_Target
            {
                half fres;
                half3 c = DishLight(i, _Color.rgb * tex2D(_MainTex, i.uv).rgb, fres);
                c = lerp(c, half3(0.45, 0.95, 1.0) * (0.35 + Luminance(c)), _HoloTint);
                float row = frac(i.sp.y / max(i.sp.w, 1e-4) * _ScreenParams.y * 0.25);
                c *= row < 0.5 ? 1.0 : 0.82;
                c += half3(0.18, 0.9, 1.0) * fres * 0.6;
                return fixed4(c, _Alpha * min(1.0, _Color.a + 0.3));
            }
            ENDCG
        }
    }
}

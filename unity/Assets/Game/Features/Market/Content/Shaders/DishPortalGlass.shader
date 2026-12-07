Shader "Game/DishPortalGlass"
{
    Properties
    {
        _Color ("Colour (Kd, alpha d)", Color) = (1,1,1,0.4)
        _Gloss ("Ns / 250", Range(0,1)) = 0.8
        _Spec ("Ks", Range(0,1)) = 0.9
        _Emission ("Emission", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _HoloTint ("Holo tint", Range(0,1)) = 0
    }
    SubShader
    {
        // See-through parts (glass, cups, lids, ice, light broths) draw after the dish's opaque parts.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Back ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DishLit.cginc"
            fixed4 frag(v2f i) : SV_Target
            {
                half fres;
                half3 c = DishLight(i, _Color.rgb, fres);
                return fixed4(c, saturate(_Color.a + fres * 0.5) * _Alpha);
            }
            ENDCG
        }
    }
}

Shader "Game/DishPortal"
{
    Properties
    {
        _Color ("Colour (Kd, alpha d)", Color) = (1,1,1,1)
        _Gloss ("Ns / 250", Range(0,1)) = 0.16
        _Spec ("Ks", Range(0,1)) = 0.4
        _Emission ("Emission", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _HoloTint ("Holo tint", Range(0,1)) = 0
        _MainTex ("Base Color", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "DishLit.cginc"
            fixed4 frag(v2f i) : SV_Target
            {
                half fres;
                return fixed4(DishLight(i, _Color.rgb * tex2D(_MainTex, i.uv).rgb, fres), 1);
            }
            ENDCG
        }
    }
}

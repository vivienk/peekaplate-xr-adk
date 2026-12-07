// Copies a finished VR eye picture onto the installed app's headset eye buffer (DeviceXr.cs). The picture is
// gamma-encoded for the browser's layer; a linear project's eye buffers take linear colour, so it is decoded there.
Shader "Market/Xr/XrDevicePresent"
{
    Properties
    {
        _MainTex ("Eye", 2D) = "black" {}
        _Decode ("Decode gamma", Float) = 1
    }
    SubShader
    {
        ZTest Always Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Decode;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                c.rgb = _Decode > 0.5 ? GammaToLinearSpace(c.rgb) : c.rgb;
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
}

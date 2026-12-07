// Shared point lights, night ambient, distance fog and the camera's foreground cutaway.
#ifndef MARKET_PIXEL_COMMON
#define MARKET_PIXEL_COMMON

#define MK_MAX_LIGHTS 64
float4 _MkLightPos[MK_MAX_LIGHTS];   // xyz world position, w range
float4 _MkLightCol[MK_MAX_LIGHTS];   // rgb colour × intensity
float _MkLightCount;
float4 _MkAmbient;                   // rgb ambient, a sky-from-above strength
float4 _MkFogColor;                  // rgb, a max amount
float4 _MkFog;                       // x start distance, y end distance
float4 _MkPlayer;                    // xyz player chest
float4 _MkViewForward;               // xy street direction the camera faces
float4 _MkCutParams;                 // plinth height, corridor width, far fade start, far fade end
float4 _MkNear;                      // VR: x distance from the eye where things start to dissolve, y the width of the fade (0: off)

// In VR, whatever comes within a hand's breadth of the eyes dissolves instead of filling the view.
float MkNearFade(float3 wpos)
{
    if (_MkNear.y <= 0) return 1;
    return saturate((distance(_WorldSpaceCameraPos.xyz, wpos) - _MkNear.x) / _MkNear.y);
}

// Generic foreground blocks sink to plinths along the current camera-to-player corridor.
float MkCutHeight(float2 tile)
{
    if (_MkCutParams.x <= 0) return 1000;
    float2 delta = _MkPlayer.xy - tile;
    float along = dot(delta, _MkViewForward.xy);
    float across = abs(dot(delta, float2(_MkViewForward.y, -_MkViewForward.x)));
    float nearSide = smoothstep(-0.75, -0.10, along);
    float farSide = 1 - smoothstep(_MkCutParams.z, _MkCutParams.w, along);
    float width = _MkCutParams.y + max(0, along) * 0.24;
    float sides = 1 - smoothstep(width, width + 2.2, across);
    float inCut = nearSide * farSide * sides;
    return _MkCutParams.x + (1 - inCut) * 14.0;
}

float MkBayer(float2 pixel)
{
    int2 p = int2(fmod(floor(pixel), 4.0));
    static const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

float3 MkLights(float3 wpos, float3 n, float wrap)
{
    float3 sum = 0;
    int count = (int)_MkLightCount;
    for (int i = 0; i < MK_MAX_LIGHTS; i++)
    {
        if (i >= count) break;
        float3 L = _MkLightPos[i].xyz - wpos;
        float d = length(L);
        float r = _MkLightPos[i].w;
        float att = saturate(1.0 - d / r);
        att *= att;
        float ndl = saturate(dot(n, L / max(d, 0.001)) * (1.0 - wrap) + wrap);
        sum += _MkLightCol[i].rgb * att * ndl;
    }
    return sum;
}

float3 MkShade(float3 albedo, float3 wpos, float3 n, float wrap, float emissive)
{
    // Up is −z in this world; a little cold sky light falls on surfaces that face up.
    float sky = saturate(-n.z) * _MkAmbient.a;
    float3 light = _MkAmbient.rgb + sky * float3(0.35, 0.4, 0.75) + MkLights(wpos, n, wrap);
    float3 lit = albedo * light;
    // Bright, saturated pixels of the art (lit windows, neon, lanterns) keep their own glow.
    float peak = max(albedo.r, max(albedo.g, albedo.b));
    float glow = saturate((peak - 0.55) * 3.0) * emissive;
    return lerp(lit, albedo * 1.08, glow);
}

float3 MkFog(float3 col, float3 wpos)
{
    float d = distance(_WorldSpaceCameraPos.xyz, wpos);
    float f = saturate((d - _MkFog.x) / max(0.001, _MkFog.y - _MkFog.x)) * _MkFogColor.a;
    // Height mist: low air is a little denser.
    return lerp(col, _MkFogColor.rgb, f);
}

#endif

// Gradient sky with a sun disc, sun glow and a hint of high cloud bands.
Shader "Highway/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.25,0.5,0.9,1)
        _Horizon ("Horizon", Color) = (0.75,0.85,0.95,1)
        _Ground ("Ground", Color) = (0.35,0.4,0.35,1)
        _SunDir ("Sun direction", Vector) = (0.3,0.5,0.8,0)
        _SunColor ("Sun colour", Color) = (1,0.95,0.85,1)
        _Stars ("Stars", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Horizon, _Ground, _SunColor;
            float4 _SunDir;
            half _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col = h > 0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(h), 0.55)) : lerp(_Horizon.rgb, _Ground.rgb, saturate(-h * 6.0));
                float3 sd = normalize(_SunDir.xyz);
                float s = saturate(dot(d, sd));
                col += _SunColor.rgb * (pow(s, 900.0) * 6.0 + pow(s, 40.0) * 0.35 + pow(s, 6.0) * 0.12);
                // faint high cloud streaks
                float band = sin(d.x * 9.0 + d.z * 3.0) * sin(d.z * 7.0 - d.x * 2.0);
                col = lerp(col, lerp(col, _Horizon.rgb * 1.15, 0.35), saturate(band * 0.6) * saturate(h * 3.0) * (1.0 - _Stars));
                // stars at night
                float3 g = floor(d * 220.0);
                float st = step(0.997, hash(g)) * saturate(h * 4.0) * _Stars;
                col += st;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}

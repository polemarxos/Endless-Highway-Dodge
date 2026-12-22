// Distant hills: unlit, fades into the horizon colour (no fog, they sit beyond the fog).
Shader "Highway/Far"
{
    Properties { _Haze ("Haze", Color) = (0.7,0.8,0.9,1) _K ("Haze amount", Range(0,1)) = 0.6 _Tint ("Tint", Color) = (1,1,1,1) _Thick ("Thick fog", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Haze, _Tint; half _K; half _HW_Light; half _Thick;
            struct a2v { float4 vertex : POSITION; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 c = lerp(i.color.rgb * _Tint.rgb * (0.35 + 0.65 * _HW_Light), _Haze.rgb, saturate(_K * i.color.a + _Thick));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}

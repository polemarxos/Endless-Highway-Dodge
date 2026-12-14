// Physically based look for everything solid. Per-vertex colour = albedo (alpha < 1 glows: lamps),
// UV1 = (smoothness, metallic, asphalt detail, grass detail). Detail noise is sampled in object space.
Shader "Highway/PBR"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Detail ("Detail noise", 2D) = "gray" {}
        _Wet ("Wet road", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0

        sampler2D _Detail;
        fixed4 _Color;
        half _Wet;
        half _HW_LightsOn; // global: 0 day .. 1 night

        struct Input
        {
            float4 color : COLOR;
            float4 mat;
            float3 opos;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.mat = v.texcoord1;
            o.opos = v.vertex.xyz;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 c = IN.color.rgb * _Color.rgb;
            half asph = IN.mat.z, grass = IN.mat.w;
            fixed4 d1 = tex2D(_Detail, IN.opos.xz * float2(0.55, 0.55));
            fixed4 d2 = tex2D(_Detail, IN.opos.xz * float2(0.045, 0.045));
            // asphalt grain + large-scale patches, grass colour variation
            c *= lerp(1.0, (0.72 + d1.r * 0.56) * (0.9 + d2.b * 0.2), asph);
            c *= lerp(1.0, 0.72 + d2.g * 0.55 + d1.g * 0.12, grass);
            half wet = _Wet * saturate(asph + grass * 0.3);
            c *= 1.0 - wet * 0.38;
            o.Albedo = c;
            o.Smoothness = saturate(IN.mat.x - asph * d1.r * 0.12 + wet * (0.62 - d2.b * 0.25));
            o.Metallic = IN.mat.y;
            half glow = 1.0 - IN.color.a;
            o.Emission = c * glow * (0.6 + 3.0 * _HW_LightsOn);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}

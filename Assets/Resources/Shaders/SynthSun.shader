Shader "NeonRush3D/SynthSun"
{
    Properties
    {
        _TopColor ("Top Cyan", Color) = (0.28, 0.98, 1.0, 1)
        _BottomColor ("Bottom Blue", Color) = (0.04, 0.46, 1.0, 1)
        _HaloColor ("Halo Color", Color) = (0.08, 0.72, 1.0, 1)
        _StripeColor ("Stripe Cut Color", Color) = (0.04, 0.14, 0.42, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Background+20" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _TopColor;
            fixed4 _BottomColor;
            fixed4 _HaloColor;
            fixed4 _StripeColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);

                // Sun disc radius = 0.56 inside quad so halo has room around it
                float disc = 1.0 - smoothstep(0.54, 0.565, r);

                // Vertical gradient across disc
                float t = saturate((p.y + 0.56) / 1.12);
                float3 sunCol = lerp(_BottomColor.rgb, _TopColor.rgb, pow(t, 0.85));

                // Horizontal retro synthwave cut-out stripes in lower half (p.y < 0.02)
                float cut = 0.0;
                if (p.y < 0.02 && p.y > -0.56)
                {
                    float ny = (0.02 - p.y) / 0.58; // 0 near center, 1 at bottom
                    float freq = 5.5;
                    float band = frac(ny * freq);
                    float thickness = lerp(0.18, 0.44, ny);
                    cut = smoothstep(0.0, 0.04, band) * (1.0 - smoothstep(thickness - 0.04, thickness, band));
                }

                // Soft atmospheric outer glow
                float halo = exp(-max(0.0, r - 0.48) * 4.2) * (1.0 - smoothstep(0.88, 1.0, r));
                float3 col = _HaloColor.rgb * halo * 0.65;

                // Blend disc with cut-out stripes
                float discAlpha = disc * (1.0 - cut * 0.88);
                col = lerp(col, sunCol * 1.2, discAlpha);
                // Inside cut stripes show faint atmospheric glow
                col = lerp(col, _StripeColor.rgb, disc * cut * 0.82);

                float alpha = saturate(max(disc, halo * 0.62));
                // Fade out smoothly below horizon line
                alpha *= smoothstep(-0.68, -0.45, p.y);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}

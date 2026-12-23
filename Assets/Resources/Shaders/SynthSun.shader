Shader "NeonRush3D/SynthSun"
{
    Properties
    {
        _TopColor ("Top Cyan", Color) = (0.24, 0.96, 1.0, 1)
        _BottomColor ("Bottom Blue", Color) = (0.04, 0.50, 1.0, 1)
        _HaloColor ("Halo Color", Color) = (0.08, 0.68, 1.0, 1)
        _StripeColor ("Stripe Cut Color", Color) = (0.04, 0.14, 0.46, 1)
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

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            fixed4 _TopColor, _BottomColor, _HaloColor, _StripeColor;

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

                float disc = 1.0 - smoothstep(0.545, 0.568, r);
                float t = saturate((p.y + 0.56) / 1.12);
                float3 sunCol = lerp(_BottomColor.rgb, _TopColor.rgb, pow(t, 0.78));

                // 6 crisp horizontal dark cut-out stripes across lower half (p.y < -0.02)
                float cut = 0.0;
                if (p.y < -0.02 && p.y > -0.56)
                {
                    float ny = (-0.02 - p.y) / 0.54; // 0 near equator, 1 at bottom
                    float band = frac(ny * 5.8);
                    float thickness = lerp(0.18, 0.48, ny);
                    cut = smoothstep(0.0, 0.035, band) * (1.0 - smoothstep(thickness - 0.035, thickness, band));
                }

                float halo = exp(-max(0.0, r - 0.50) * 4.5) * (1.0 - smoothstep(0.88, 1.0, r));
                float3 col = _HaloColor.rgb * halo * 0.68;

                float discVis = disc * (1.0 - cut * 0.94);
                col = lerp(col, sunCol * 1.18, discVis);
                col = lerp(col, _StripeColor.rgb, disc * cut * 0.88);

                float alpha = saturate(max(disc, halo * 0.62));
                alpha *= smoothstep(-0.62, -0.44, p.y);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}

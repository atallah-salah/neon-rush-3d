Shader "NeonRush3D/SynthSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.01, 0.035, 0.19, 1)
        _MidColor ("Mid Sky Color", Color) = (0.03, 0.10, 0.39, 1)
        _HorizonColor ("Horizon Color", Color) = (0.07, 0.24, 0.62, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" }
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            fixed4 _ZenithColor, _MidColor, _HorizonColor;

            float hash31(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = saturate(d.y);

                float3 col = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.24, h));
                col = lerp(col, _ZenithColor.rgb, smoothstep(0.20, 0.72, h));

                float hGlow = exp(-abs(d.y) * 8.5) * 0.22;
                col += float3(0.08, 0.52, 0.96) * hGlow;

                if (d.y > 0.06)
                {
                    float3 scaled = d * 125.0;
                    float3 cell = floor(scaled);
                    float3 local = frac(scaled) - 0.5;
                    float rnd = hash31(cell);
                    if (rnd > 0.988)
                    {
                        float dist = length(local);
                        float pinpoint = smoothstep(0.18, 0.03, dist) * smoothstep(0.988, 0.998, rnd);
                        col += float3(0.70, 0.88, 1.0) * pinpoint * smoothstep(0.06, 0.24, d.y) * 0.75;
                    }
                }
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

Shader "NeonRush3D/SynthWetRoad"
{
    Properties
    {
        _BaseColor ("Base Asphalt", Color) = (0.04, 0.08, 0.24, 1)
        _WetColor ("Wet Sheen Color", Color) = (0.08, 0.22, 0.56, 1)
        _CenterLineColor ("Center Line", Color) = (1.0, 0.82, 0.18, 1)
        _LaneColor ("Lane Dash", Color) = (0.92, 0.96, 1.0, 1)
        _CurbColor ("Curb Cyan", Color) = (0.05, 0.86, 1.0, 1)
        _PalmReflectColor ("Palm Reflect", Color) = (0.95, 0.12, 0.85, 1)
        _TaillightColor ("Taillight Reflect", Color) = (1.0, 0.52, 0.08, 1)
        _FogColor ("Fog Color", Color) = (0.03, 0.11, 0.36, 1)
        _FogStart ("Fog Start", Float) = 95.0
        _FogEnd ("Fog End", Float) = 270.0
        _CarRoadPos ("Car Road Pos (u, dist, glow, edgeWarn)", Vector) = (0, 0, 1, 0)
        _TimeScroll ("Time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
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
                float3 worldPos : TEXCOORD1;
            };

            fixed4 _BaseColor;
            fixed4 _WetColor;
            fixed4 _CenterLineColor;
            fixed4 _LaneColor;
            fixed4 _CurbColor;
            fixed4 _PalmReflectColor;
            fixed4 _TaillightColor;
            fixed4 _FogColor;
            float _FogStart;
            float _FogEnd;
            float4 _CarRoadPos;
            float _TimeScroll;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // u in [-1, 1] across road width; z = distance in meters
                float u = i.uv.x * 2.0 - 1.0;
                float au = abs(u);
                float z = i.uv.y;
                float camDist = length(i.worldPos - _WorldSpaceCameraPos);

                // Wet surface ripple / puddle streaks stretched longitudinally
                float n1 = vnoise(float2(u * 9.0, z * 0.22));
                float n2 = vnoise(float2(u * 22.0 + 3.1, z * 0.65));
                float puddle = smoothstep(0.32, 0.78, n1 * 0.65 + n2 * 0.35);
                float streak = 0.55 + 0.45 * vnoise(float2(u * 38.0, z * 0.14));

                // Base dark navy wet asphalt
                float3 col = lerp(_BaseColor.rgb, _WetColor.rgb, puddle * 0.58 + 0.15);

                // Sun reflection shimmering down the center of the wet highway
                float sunBand = exp(-pow(u * 2.1, 2.0)) * (0.45 + 0.55 * puddle) * streak;
                float distShimmer = smoothstep(10.0, 140.0, camDist);
                col += float3(0.06, 0.38, 0.75) * sunBand * (0.35 + 0.65 * distShimmer);

                // Wet reflections of cyan side curbs bleeding onto outer lanes
                float edgeRefl = exp(-pow((1.0 - au) * 4.2, 1.8)) * (0.45 + 0.55 * puddle);
                col += _CurbColor.rgb * edgeRefl * 0.48;

                // Subtle magenta palm reflections near road edges
                float palmPulse = 0.5 + 0.5 * sin(z * 0.28);
                float palmRefl = exp(-pow((0.88 - au) * 4.5, 2.0)) * puddle * (0.4 + 0.6 * palmPulse);
                col += _PalmReflectColor.rgb * palmRefl * 0.24;

                // Double yellow center line
                float innerGap = smoothstep(0.011, 0.016, au);
                float outerLine = 1.0 - smoothstep(0.036, 0.043, au);
                float doubleYellow = innerGap * outerLine;
                float yellowGlow = exp(-pow(au * 14.0, 2.0)) * (0.28 + 0.32 * puddle);
                col += _CenterLineColor.rgb * yellowGlow * 0.32;
                col = lerp(col, _CenterLineColor.rgb * 1.15, doubleYellow);

                // White dashed lane dividers at |u| = 0.50
                float laneDist = abs(au - 0.50);
                float laneLine = 1.0 - smoothstep(0.010, 0.018, laneDist);
                float dash = smoothstep(0.02, 0.06, frac(z * 0.075)) * (1.0 - smoothstep(0.42, 0.47, frac(z * 0.075)));
                float laneMask = laneLine * dash;
                float laneGlow = exp(-pow(laneDist * 26.0, 2.0)) * dash * (0.2 + 0.3 * puddle);
                col += _LaneColor.rgb * laneGlow * 0.28;
                col = lerp(col, _LaneColor.rgb * 1.1, laneMask);

                // Bright glowing cyan road edge rails
                float curbCore = smoothstep(0.945, 0.968, au);
                float curbHalo = smoothstep(0.84, 0.97, au) * (0.65 + 0.35 * puddle);
                float3 curbCol = _CurbColor.rgb;

                // Edge danger warning pulse (red/amber tint on the side the car is close to)
                float edgeWarn = _CarRoadPos.w;
                if (edgeWarn > 0.01 && sign(u) == sign(_CarRoadPos.x))
                {
                    float pulse = 0.5 + 0.5 * sin(_TimeScroll * 16.0);
                    curbCol = lerp(curbCol, float3(1.0, 0.2, 0.15), edgeWarn * (0.55 + 0.45 * pulse));
                }
                col += curbCol * curbHalo * 0.72;
                col = lerp(col, curbCol * 1.45 + float3(0.25, 0.3, 0.35), curbCore);

                // Dynamic amber wet-road taillight reflections behind the DeLorean!
                float carU = _CarRoadPos.x;
                float carZ = _CarRoadPos.y;
                float behind = carZ - z;
                if (behind > -1.2 && behind < 20.0)
                {
                    float tailFade = smoothstep(-1.2, 0.6, behind) * exp(-max(0.0, behind) * 0.16);
                    float leftTail = exp(-pow((u - (carU - 0.10)) * 12.5, 2.0));
                    float rightTail = exp(-pow((u - (carU + 0.10)) * 12.5, 2.0));
                    float underGlow = exp(-pow((u - carU) * 6.0, 2.0)) * exp(-max(0.0, behind) * 0.35);
                    float wetBoost = 0.62 + 0.55 * puddle * streak;
                    col += _TaillightColor.rgb * (leftTail + rightTail) * tailFade * wetBoost * 1.25 * _CarRoadPos.z;
                    col += float3(1.0, 0.35, 0.05) * underGlow * tailFade * 0.45 * _CarRoadPos.z;
                }

                // Distance horizon fog
                float fog = saturate((camDist - _FogStart) / max(1.0, _FogEnd - _FogStart));
                fog = fog * fog;
                col = lerp(col, _FogColor.rgb, fog);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

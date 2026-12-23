Shader "NeonRush3D/SynthWetRoad"
{
    Properties
    {
        _BaseColor ("Base Asphalt", Color) = (0.025, 0.065, 0.22, 1)
        _WetColor ("Wet Sheen Color", Color) = (0.09, 0.24, 0.62, 1)
        _CenterLineColor ("Center Line", Color) = (1.0, 0.84, 0.20, 1)
        _LaneColor ("Lane White", Color) = (0.95, 0.98, 1.0, 1)
        _CurbColor ("Curb Cyan", Color) = (0.05, 0.82, 1.0, 1)
        _PalmReflectColor ("Palm Reflect", Color) = (0.78, 0.10, 0.72, 1)
        _TaillightColor ("Taillight Reflect", Color) = (1.0, 0.56, 0.08, 1)
        _FogColor ("Fog Color", Color) = (0.04, 0.13, 0.42, 1)
        _FogStart ("Fog Start", Float) = 115.0
        _FogEnd ("Fog End", Float) = 310.0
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

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 worldPos : TEXCOORD1; };

            fixed4 _BaseColor, _WetColor, _CenterLineColor, _LaneColor, _CurbColor, _PalmReflectColor, _TaillightColor, _FogColor;
            float _FogStart, _FogEnd, _TimeScroll;
            float4 _CarRoadPos;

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
                return lerp(
                    lerp(hash21(i), hash21(i + float2(1.0, 0.0)), f.x),
                    lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), f.x),
                    f.y
                );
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
                float u = i.uv.x * 2.0 - 1.0;
                float au = abs(u);
                float z = i.uv.y;
                float camDist = length(i.worldPos - _WorldSpaceCameraPos);

                // Realistic wet asphalt puddle & longitudinal ripple texture
                float n1 = vnoise(float2(u * 11.0, z * 0.20));
                float n2 = vnoise(float2(u * 28.0 + 4.3, z * 0.58));
                float n3 = vnoise(float2(u * 56.0, z * 1.40));
                float puddle = smoothstep(0.28, 0.80, n1 * 0.55 + n2 * 0.30 + n3 * 0.15);
                float ripple = 0.72 + 0.28 * vnoise(float2(u * 42.0, z * 0.32));

                // Deep glossy mirror-wet dark navy asphalt (darker toward outer shoulders, brighter blue-wet center)
                float centerMirror = exp(-pow(au * 1.65, 2.0));
                float3 col = lerp(_BaseColor.rgb, _WetColor.rgb, (puddle * 0.48 + 0.16) * (0.55 + 0.75 * centerMirror));

                // Horizon cyan-blue sun reflection shimmering down the wet center highway
                float sunTrack = exp(-pow(au * 2.4, 2.0)) * (0.50 + 0.50 * puddle) * ripple;
                float farBoost = smoothstep(8.0, 120.0, camDist);
                col += float3(0.08, 0.42, 0.88) * sunTrack * (0.38 + 0.65 * farBoost);

                // Soft dark-magenta/purple wet reflections of roadside palms on outer lanes
                float palmWave = 0.45 + 0.55 * sin(z * 0.42);
                float palmRefl = exp(-pow((au - 0.68) * 5.2, 2.0)) * puddle * palmWave;
                col += _PalmReflectColor.rgb * palmRefl * 0.22;

                // Subtle cyan curb reflection along the wet outer shoulder (tight, controlled, NOT a giant wash!)
                float curbRefl = exp(-pow((0.96 - au) * 11.0, 2.0)) * (0.45 + 0.55 * puddle);
                col += _CurbColor.rgb * curbRefl * 0.32;

                // 1. Crisp THIN double yellow center line
                float yellowInner = smoothstep(0.007, 0.011, au);
                float yellowOuter = 1.0 - smoothstep(0.022, 0.027, au);
                float doubleYellow = yellowInner * yellowOuter;
                float yellowSheen = exp(-pow(au * 26.0, 2.0)) * (0.18 + 0.22 * puddle);
                col += _CenterLineColor.rgb * yellowSheen * 0.22;
                col = lerp(col, _CenterLineColor.rgb * 1.18, doubleYellow);

                // 2. Thin crisp white dashed lane dividers at |u| = 0.44
                float laneDist = abs(au - 0.44);
                float laneLine = 1.0 - smoothstep(0.006, 0.012, laneDist);
                float dashPhase = frac(z * 0.072);
                float dash = smoothstep(0.02, 0.05, dashPhase) * (1.0 - smoothstep(0.38, 0.42, dashPhase));
                col = lerp(col, _LaneColor.rgb * 1.08, laneLine * dash);

                // 3. Crisp continuous SOLID white outer shoulder lines at |u| = 0.85 (matches reference!)
                float shoulderDist = abs(au - 0.85);
                float shoulderLine = 1.0 - smoothstep(0.006, 0.012, shoulderDist);
                float shoulderSheen = exp(-pow(shoulderDist * 45.0, 2.0)) * (0.16 + 0.20 * puddle);
                col += _LaneColor.rgb * shoulderSheen * 0.20;
                col = lerp(col, _LaneColor.rgb * 1.08, shoulderLine);

                // 4. Dark charcoal roadside shoulder outside |u| > 0.89 + thin razor-sharp electric-cyan neon strip at |u| > 0.955
                float outerShoulder = smoothstep(0.89, 0.93, au);
                col = lerp(col, float3(0.02, 0.04, 0.12), outerShoulder * 0.65);

                float3 curbCol = _CurbColor.rgb;
                float edgeWarn = _CarRoadPos.w;
                if (edgeWarn > 0.01 && sign(u) == sign(_CarRoadPos.x))
                {
                    float pulse = 0.5 + 0.5 * sin(_TimeScroll * 16.0);
                    curbCol = lerp(curbCol, float3(1.0, 0.2, 0.15), edgeWarn * (0.55 + 0.45 * pulse));
                }
                float neonRail = smoothstep(0.950, 0.972, au) * (1.0 - smoothstep(0.985, 1.0, au));
                float neonRailHalo = exp(-pow((au - 0.968) * 18.0, 2.0)) * 0.62;
                col += curbCol * neonRailHalo;
                col = lerp(col, curbCol * 1.55 + float3(0.22, 0.35, 0.42), neonRail);

                // 5. Diffused dual amber/orange wet-road taillight reflection plumes behind the DeLorean!
                float carU = _CarRoadPos.x;
                float carZ = _CarRoadPos.y;
                float behind = carZ - z;
                if (behind > -0.6 && behind < 21.0)
                {
                    float fade = smoothstep(-0.5, 0.85, behind) * exp(-max(0.0, behind) * 0.155);
                    float spread = 1.0 + max(0.0, behind) * 0.048; // twin diffused amber cones stretching back on wet asphalt
                    float leftPlume  = exp(-pow((u - (carU - 0.068)) * (18.5 / spread), 2.0));
                    float rightPlume = exp(-pow((u - (carU + 0.068)) * (18.5 / spread), 2.0));
                    float wetTex = (0.62 + 0.55 * puddle) * ripple;
                    float3 warmTail = lerp(float3(1.0, 0.34, 0.04), float3(1.0, 0.78, 0.18), exp(-max(0.0, behind) * 0.24));
                    col += warmTail * (leftPlume + rightPlume) * fade * wetTex * 1.80 * _CarRoadPos.z;
                }

                // Horizon fog
                float fog = saturate((camDist - _FogStart) / max(1.0, _FogEnd - _FogStart));
                fog = fog * fog;
                col = lerp(col, _FogColor.rgb, fog);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

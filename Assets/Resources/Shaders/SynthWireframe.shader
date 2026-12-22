Shader "NeonRush3D/SynthWireframe"
{
    Properties
    {
        _FillColor ("Fill Color", Color) = (0.02, 0.04, 0.14, 1)
        _WireColor ("Wire Color", Color) = (0.08, 0.82, 1.0, 1)
        _WireWidth ("Wire Width", Float) = 1.45
        _HaloWidth ("Halo Width", Float) = 4.2
        _HaloIntensity ("Halo Intensity", Float) = 0.45
        _FogColor ("Fog Color", Color) = (0.03, 0.11, 0.36, 1)
        _FogStart ("Fog Start", Float) = 90.0
        _FogEnd ("Fog End", Float) = 280.0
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
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 bary : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float heightFade : TEXCOORD2;
            };

            fixed4 _FillColor;
            fixed4 _WireColor;
            float _WireWidth;
            float _HaloWidth;
            float _HaloIntensity;
            fixed4 _FogColor;
            float _FogStart;
            float _FogEnd;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.bary = v.color.rgb;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.heightFade = saturate(v.uv.y);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 b = i.bary;
                float3 d = max(fwidth(b), float3(0.0005, 0.0005, 0.0005));
                float3 core3 = smoothstep(float3(0,0,0), d * _WireWidth, b);
                float core = 1.0 - min(min(core3.x, core3.y), core3.z);

                float3 halo3 = smoothstep(float3(0,0,0), d * _HaloWidth, b);
                float halo = 1.0 - min(min(halo3.x, halo3.y), halo3.z);

                float3 col = _FillColor.rgb;
                // Subtle height highlight on wire
                float3 wireCol = _WireColor.rgb * (0.85 + 0.45 * i.heightFade);
                col += wireCol * halo * _HaloIntensity;
                col = lerp(col, wireCol * 1.35 + float3(0.15, 0.12, 0.18), core);

                float camDist = length(i.worldPos - _WorldSpaceCameraPos);
                float fog = saturate((camDist - _FogStart) / max(1.0, _FogEnd - _FogStart));
                fog = fog * fog;
                col = lerp(col, _FogColor.rgb, fog);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

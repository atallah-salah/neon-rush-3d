Shader "NeonRush3D/SynthWireframe"
{
    Properties
    {
        _FillColor ("Fill Color", Color) = (0.012, 0.025, 0.09, 1)
        _WireColor ("Wire Top Color", Color) = (0.14, 0.84, 1.0, 1)
        _WireColorBottom ("Wire Bottom Color", Color) = (0.06, 0.44, 0.92, 1)
        _WireWidth ("Wire Width", Float) = 1.25
        _HaloWidth ("Halo Width", Float) = 3.4
        _HaloIntensity ("Halo Intensity", Float) = 0.42
        _FogColor ("Fog Color", Color) = (0.04, 0.13, 0.42, 1)
        _FogStart ("Fog Start", Float) = 110.0
        _FogEnd ("Fog End", Float) = 320.0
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

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 bary : TEXCOORD0; float3 worldPos : TEXCOORD1; float heightFade : TEXCOORD2; };

            fixed4 _FillColor, _WireColor, _WireColorBottom, _FogColor;
            float _WireWidth, _HaloWidth, _HaloIntensity, _FogStart, _FogEnd;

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

                float3 wireCol = lerp(_WireColorBottom.rgb, _WireColor.rgb, i.heightFade);
                float3 col = _FillColor.rgb;
                col += wireCol * halo * _HaloIntensity;
                col = lerp(col, wireCol * 1.32 + float3(0.10, 0.10, 0.14) * i.heightFade, core);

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

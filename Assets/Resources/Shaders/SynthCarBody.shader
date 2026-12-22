Shader "NeonRush3D/SynthCarBody"
{
    Properties
    {
        _BodyColor ("Body Color", Color) = (0.38, 0.28, 0.54, 1)
        _RimColor ("Rim Neon Color", Color) = (1.0, 0.32, 0.92, 1)
        _TopSpecColor ("Top Specular", Color) = (0.35, 0.92, 1.0, 1)
        _Emissive ("Emissive Boost", Float) = 0.22
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            fixed4 _BodyColor;
            fixed4 _RimColor;
            fixed4 _TopSpecColor;
            float _Emissive;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 L = normalize(float3(0.15, 0.65, 0.75));
                float3 H = normalize(L + V);

                float ndl = saturate(dot(N, L) * 0.5 + 0.5);
                float spec = pow(saturate(dot(N, H)), 24.0);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 2.2);

                // Side neon reflection from magenta palms & cyan sky
                float upMask = saturate(N.y * 0.7 + 0.3);
                float3 col = _BodyColor.rgb * (0.45 + 0.65 * ndl + _Emissive);
                col += _TopSpecColor.rgb * (spec * 0.85 + upMask * 0.22);
                col += _RimColor.rgb * fresnel * 0.95;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

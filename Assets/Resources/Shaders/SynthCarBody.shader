Shader "NeonRush3D/SynthCarBody"
{
    Properties
    {
        _BodyColor ("Body Color", Color) = (0.34, 0.30, 0.44, 1)
        _RimColor ("Rim Neon Color", Color) = (0.88, 0.42, 0.96, 1)
        _TopSpecColor ("Top Specular", Color) = (0.82, 0.94, 1.0, 1)
        _Emissive ("Emissive Boost", Float) = 0.08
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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 worldNormal : TEXCOORD0; float3 worldPos : TEXCOORD1; };

            fixed4 _BodyColor, _RimColor, _TopSpecColor;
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
                float3 L = normalize(float3(0.0, 0.72, 0.68)); // horizon sun & sky light from ahead-above
                float3 H = normalize(L + V);

                float ndl = saturate(dot(N, L));
                float upMask = saturate(N.y);
                float spec = pow(saturate(dot(N, H)), 36.0);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 2.8);

                // Grounded dark rear / underside, bright metallic silver-cool roof & top shoulder
                float3 col = _BodyColor.rgb * (0.34 + 0.58 * ndl + _Emissive);
                col += _TopSpecColor.rgb * (upMask * 0.46 + spec * 0.65);
                col += _RimColor.rgb * fresnel * (0.45 + 0.30 * abs(N.x));

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

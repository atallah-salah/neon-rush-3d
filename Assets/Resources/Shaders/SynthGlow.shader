Shader "NeonRush3D/SynthGlow"
{
    Properties
    {
        _Color ("Glow Color", Color) = (1.0, 0.65, 0.1, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Softness ("Softness", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend One One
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
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            fixed4 _Color;
            float _Intensity;
            float _Softness;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float g = pow(saturate(1.0 - r), _Softness);
                float3 col = _Color.rgb * i.color.rgb * g * _Intensity * _Color.a * i.color.a;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

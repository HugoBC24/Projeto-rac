Shader "UI/PortraitChromaKey"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Threshold ("Key Threshold", Range(0.05, 0.8)) = 0.24
        _Smoothness ("Edge Smoothness", Range(0.01, 0.4)) = 0.14
        _Despill ("Green Despill", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Threshold;
            float _Smoothness;
            float _Despill;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.texcoord);

                // Measure pure chroma green excess over red & blue
                float rbMax = max(col.r, col.b);
                float greenExcess = col.g - rbMax;

                // Smoothly key out green background -> alpha = 0
                float alphaMask = 1.0 - smoothstep(_Threshold, _Threshold + _Smoothness, greenExcess);

                // Despill subtle green fringe along character silhouette
                if (greenExcess > 0.02)
                {
                    col.g = lerp(col.g, rbMax, saturate(greenExcess * 3.0) * _Despill);
                }

                col *= i.color;
                col.a *= alphaMask;
                return col;
            }
            ENDCG
        }
    }
}

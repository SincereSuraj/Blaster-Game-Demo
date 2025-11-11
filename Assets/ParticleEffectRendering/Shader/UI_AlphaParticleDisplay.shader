Shader "UI/SoftSolidParticleDisplay"
{
    Properties
    {
        _MainTex ("Render Texture", 2D) = "white" {}
        _Brightness ("Brightness", Range(0, 15)) = 4
        _MinAlpha ("Minimum Alpha", Range(0, 1)) = 0.3
        _AlphaScale ("Alpha Scale", Range(0, 5)) = 2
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

        Lighting Off
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Brightness;
            float _MinAlpha;
            float _AlphaScale;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                
                // Calculate intensity
                float intensity = length(col.rgb);
                
                // Create enhanced alpha that's always visible
                col.a = saturate(intensity * _AlphaScale + _MinAlpha);
                
                // Boost color
                col.rgb *= _Brightness;
                
                // Apply UI color
                col *= i.color;
                
                return col;
            }
            ENDCG
        }
    }
}
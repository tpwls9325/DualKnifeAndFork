Shader "Custom/UIFieldOfView_Manual"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Darkness Color", Color) = (0,0,0,1)
        _Center ("Center Offset", Vector) = (0.5, 0.5, 0, 0) // 중앙 위치 변수
        _Radius ("Radius", Range(0, 1)) = 0.2
        _Smoothness ("Smoothness", Range(0, 0.5)) = 0.05
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        ZWrite Off Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Center; // 스크립트에서 받을 위치값
            float _Radius;
            float _Smoothness;

            v2f vert(appdata_base v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 uv = i.uv;
                float2 center = _Center.xy; // 전달받은 좌표 사용

                // 원형 유지를 위한 비율 보정
                uv.x *= aspect;
                center.x *= aspect;

                float dist = distance(uv, center);
                float mask = smoothstep(_Radius, _Radius + _Smoothness, dist);

                fixed4 col = _Color;
                col.a *= mask;
                return col;
            }
            ENDCG
        }
    }
}
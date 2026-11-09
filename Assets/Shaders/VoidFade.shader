Shader "Contour/Void Fade"
{
    Properties
    {
        _Color ("Color", Color) = (0.02, 0.02, 0.05, 1)
        _FadeTop ("Fade top height", Float) = 2
        _FadeLength ("Fade length", Float) = 5
        _BottomY ("Bottom height", Float) = -10
        _BottomFade ("Bottom fade length", Float) = 5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FadeTop;
                float _FadeLength;
                float _BottomY;
                float _BottomFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float worldY : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.worldY = TransformObjectToWorld(v.positionOS.xyz).y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a = saturate((_FadeTop - i.worldY) / max(_FadeLength, 0.01));
                a *= saturate((i.worldY - _BottomY) / max(_BottomFade, 0.01));
                return half4(_Color.rgb, a);
            }
            ENDHLSL
        }
    }
}

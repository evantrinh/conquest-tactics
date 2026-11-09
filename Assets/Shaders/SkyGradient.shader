Shader "Contour/Sky Gradient"
{
    Properties
    {
        _Top ("Top", Color) = (0.08, 0.1, 0.22, 1)
        _Horizon ("Horizon", Color) = (0.45, 0.35, 0.5, 1)
        _Bottom ("Bottom", Color) = (0.02, 0.02, 0.05, 1)
        _Exponent ("Exponent", Float) = 0.8
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Horizon;
                half4 _Bottom;
                float _Exponent;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float y = normalize(i.dir).y;
                float t = pow(saturate(abs(y)), _Exponent);
                half4 far = y > 0 ? _Top : _Bottom;
                return lerp(_Horizon, far, t);
            }
            ENDHLSL
        }
    }
}

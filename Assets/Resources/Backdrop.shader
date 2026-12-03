// A vertical gradient filling the screen behind everything. It ignores fog, so a foggy level keeps its sky.
Shader "Conquest/Backdrop"
{
    Properties
    {
        _Top ("Top", Color) = (0.72, 0.82, 0.9, 1)
        _Bottom ("Bottom", Color) = (0.3, 0.38, 0.52, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Top;
            fixed4 _Bottom;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float height : TEXCOORD0;
            };

            // The mesh is a unit square, placed straight onto the screen
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = float4(v.vertex.xy * 2.0 - 1.0, 0.5, 1.0);
                o.pos.y *= _ProjectionParams.x < 0 ? -1.0 : 1.0;
                o.height = v.vertex.y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return lerp(_Bottom, _Top, smoothstep(0.0, 1.0, i.height));
            }
            ENDCG
        }
    }
}

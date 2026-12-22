// A soft round light added on top of the picture: lantern panes, fires, the crack in a floor about to give way.
Shader "LittleNinja/Glow"
{
    Properties { _Color ("Colour", Color) = (1, 0.74, 0.32, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            fixed4 _Color;

            v2f vert(appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv * 2.0 - 1.0; return o; }

            fixed4 frag(v2f i) : SV_Target
            {
                float r = saturate(1.0 - dot(i.uv, i.uv));
                return fixed4(_Color.rgb * r * r, 1.0);
            }
            ENDCG
        }
    }
}

// Flat dark body with a view-dependent rim and one fixed highlight. No scene lights needed, cheap on mobile.
Shader "LittleNinja/Rim"
{
    Properties
    {
        _Color ("Body", Color) = (0.03, 0.03, 0.04, 1)
        _RimColor ("Rim", Color) = (0.42, 0.50, 0.70, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
        _Spec ("Highlight", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            fixed4 _Color, _RimColor;
            float _RimPower, _Spec;

            v2f vert(appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(i.v);
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower);
                float3 h = normalize(normalize(float3(-0.35, 0.8, -0.5)) + v);
                float spec = pow(saturate(dot(n, h)), 28.0) * _Spec;
                float sky = saturate(n.y * 0.5 + 0.5) * 0.035;
                return fixed4(_Color.rgb + sky + _RimColor.rgb * rim * 0.55 + spec, 1.0);
            }
            ENDCG
        }
    }
}

// Scenery that was modelled in Blender and rendered there into a picture: one flat card, lit and outlined already.
// The game only tints it with the region's light, fades it into the haze with distance, and lets plants sway.
Shader "LittleNinja/Card"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Sway ("Sway at the top (m)", Float) = 0
        _SwaySpeed ("Sway speed", Float) = 1.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float haze : TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color;
            float _Sway, _SwaySpeed;
            fixed4 _LN_Fog, _LN_Card;       // set by the level; alpha 0 means "not set"

            v2f vert(appdata i)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, i.vertex).xyz;
                float3 origin = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float t = _Time.y * _SwaySpeed + origin.x * 0.6 + origin.z * 1.1;
                w.x += (sin(t) + 0.35 * sin(t * 2.7 + 1.3)) * _Sway * i.uv.y * i.uv.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                o.uv = i.uv;
                o.haze = saturate((w.z - 3.0) / 75.0) * 0.85 * _LN_Fog.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float3 light = _LN_Card.a > 0.001 ? _LN_Card.rgb : float3(1.0, 1.0, 1.0);
                c.rgb *= _Color.rgb * light;
                c.rgb = lerp(c.rgb, _LN_Fog.rgb, i.haze);
                c.a *= _Color.a;
                return c;
            }
            ENDCG
        }
    }
}

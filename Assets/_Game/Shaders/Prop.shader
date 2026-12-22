// Level props (crates, walls, decks). Unlit and cheap: a texture, shaded by which way each face points so the
// props sit in the same low evening sun as the painted scenery - warm on top, cool and dark on the faces towards us.
Shader "LittleNinja/Prop"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Tile ("World tiling (0 = mesh UVs)", Float) = 0
        _Sun ("Sun", Color) = (1.0, 0.70, 0.42, 1)
        _Shade ("Shade", Color) = (0.34, 0.27, 0.36, 1)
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

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color, _Sun, _Shade;
            float _Tile;

            v2f vert(appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz;
                float3 a = abs(o.n);
                float2 wuv = a.z > 0.5 ? wp.xy : (a.y > 0.5 ? wp.xz : wp.zy);
                o.uv = _Tile > 0.0001 ? wuv * _Tile : i.texcoord.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                fixed3 tex = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                float up = saturate(n.y), right = saturate(n.x), front = saturate(-n.z);
                float lit = saturate(up + right * 0.5);
                fixed3 col = tex * lerp(_Shade.rgb * 1.9, _Sun.rgb * 1.75, lit);
                col *= lerp(0.7, 1.0, saturate(front + up));
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

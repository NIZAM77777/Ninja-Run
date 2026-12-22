// 3D props built in Blender with their colours painted onto the vertices. No texture, one material for all of
// them. Faces are shaded by the way they point, in the region's own light (set once per level as global colours),
// and vertices whose alpha is 0 glow on their own (lantern panes, fire, a blade's edge).
Shader "LittleNinja/Painted"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow strength", Range(0, 4)) = 1.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float haze : TEXCOORD2; };
            fixed4 _Color;
            float _Glow;
            fixed4 _LN_Sun, _LN_Shade, _LN_Fog;      // set by the level; alpha 0 means "not set", and studio light is used

            v2f vert(appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.col = i.color;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                o.haze = saturate((mul(unity_ObjectToWorld, i.vertex).z - 3.0) / 75.0) * 0.85 * _LN_Fog.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(i.v);
                float3 base = i.col.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                base = GammaToLinearSpace(base);
                #endif
                float3 sun = _LN_Sun.a > 0.001 ? _LN_Sun.rgb : float3(1.22, 1.14, 1.02);
                float3 shade = _LN_Shade.a > 0.001 ? _LN_Shade.rgb : float3(0.50, 0.50, 0.66);
                // light from above, a little from the left and from the camera side
                float lit = saturate(n.y * 0.80 + 0.20) * 0.72 + saturate(-n.x) * 0.20 + saturate(-n.z) * 0.24;
                float3 col = base * lerp(shade, sun, saturate(lit));
                col += base * sun * pow(1.0 - saturate(dot(n, v)), 3.0) * 0.22;     // soft edge light
                float glow = 1.0 - i.col.a;
                col = lerp(col, base * _Glow, glow);
                col = lerp(col, _LN_Fog.rgb, i.haze * (1.0 - glow));
                return fixed4(col * _Color.rgb, 1.0);
            }
            ENDCG
        }
    }
}

// One soft sheen band across a mythic card. No repeating lattice, no extra texture.
Shader "UI/Foundry Foil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FoilStrength ("Strength", Float) = 0.85
        _FoilSpeed ("Speed", Float) = 0.22
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };
            sampler2D _MainTex;
            fixed4 _Color;
            float _FoilStrength;
            float _FoilSpeed;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;
                float2 uv = i.texcoord;
                // Sweep a wide band across the card about every 4.5s, so a still frame usually catches it.
                float diag = saturate(dot(uv, float2(0.62, 0.48)));
                float phase = frac(_Time.y * _FoilSpeed);
                float dist = abs(diag - phase);
                dist = min(dist, 1.0 - dist);
                float sheen = saturate(1.0 - dist * 1.7);
                sheen = sheen * sheen * (3.0 - 2.0 * sheen);
                // Rim and a standing gold lift, so the card still reads as foil between sweeps.
                float2 edge = min(uv, 1.0 - uv);
                float rim = saturate(1.0 - min(edge.x, edge.y) * 7.0);
                rim = rim * rim;
                float3 foil = lerp(float3(1.0, 0.88, 0.55), float3(0.75, 0.9, 1.0), uv.y);
                float shine = sheen * 0.95 + rim * 0.55 + 0.16;
                col.rgb += foil * shine * _FoilStrength * col.a;
                return col;
            }
            ENDCG
        }
    }
}

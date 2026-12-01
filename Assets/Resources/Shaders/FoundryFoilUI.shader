// Moving foil sheen for rare (mythic) cards. Uses only the card's own texture: no foil mask, no ramp.
Shader "UI/Foundry Foil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FoilStrength ("Strength", Float) = 0.55
        _FoilSpeed ("Speed", Float) = 0.28
        _FoilScale ("Scale", Float) = 5.5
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
            float _FoilScale;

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
                float t = _Time.y * _FoilSpeed;
                float2 uv = i.texcoord;
                // Broad diagonal band plus a thin counter-band. Both are functions of UV and time only.
                float band = frac(uv.x * _FoilScale + uv.y * _FoilScale * 0.37 + t);
                float sheen = smoothstep(0.40, 0.50, band) * smoothstep(0.60, 0.50, band);
                float glint = frac(uv.x * 1.7 - uv.y * 2.4 - t * 0.65);
                glint = smoothstep(0.47, 0.50, glint) * smoothstep(0.53, 0.50, glint);
                float3 foil = lerp(float3(1.0, 0.84, 0.42), float3(0.62, 0.86, 1.0), uv.y + 0.15 * sin(t * 2.1));
                col.rgb += foil * (sheen * _FoilStrength + glint * 0.45) * col.a;
                return col;
            }
            ENDCG
        }
    }
}

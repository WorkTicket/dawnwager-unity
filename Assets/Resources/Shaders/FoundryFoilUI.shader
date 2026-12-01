// One soft sheen band across a mythic card. No repeating lattice, no extra texture.
Shader "UI/Foundry Foil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FoilStrength ("Strength", Float) = 0.42
        _FoilSpeed ("Speed", Float) = 0.18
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
                // One diagonal phase across this image, then a single soft peak. frac is only so the band can travel off and return.
                float phase = frac(dot(i.texcoord, float2(0.72, 0.38)) + _Time.y * _FoilSpeed);
                float dist = abs(phase - 0.5);
                float sheen = saturate(1.0 - dist * 3.2);
                sheen = sheen * sheen * (3.0 - 2.0 * sheen);
                float3 foil = lerp(float3(1.0, 0.86, 0.55), float3(0.72, 0.88, 1.0), i.texcoord.y);
                col.rgb += foil * sheen * _FoilStrength * col.a;
                return col;
            }
            ENDCG
        }
    }
}

Shader "SlimeEscape/Chamber"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scenery", 2D) = "white" {}
        _Distance ("Distance from playable cells", 2D) = "white" {}
        _Bounds ("Mask origin and scale", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Distance;
            float4 _Bounds;
            struct Varyings {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 mask : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                float2 world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.mask = (world - _Bounds.xy) * _Bounds.zw;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                // Keep the walking surface and the ink against the empty cells fully visible.
                half d = tex2D(_Distance, i.mask).r * 2.5h;
                fixed3 background = tex2D(_MainTex, i.uv).rgb * i.color.rgb;
                half shadow = smoothstep(.80h, 2.00h, d);
                return fixed4(background * lerp(.36h, 1.h, shadow), smoothstep(.53h, 1.27h, d));
            }
            ENDCG
        }
    }
}

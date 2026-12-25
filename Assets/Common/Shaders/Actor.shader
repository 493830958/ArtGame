// 主角、敌人、颜料：始终保持自己的颜色；支持受击提亮；无敌时在外缘画一圈厚薄不一的淡黄亮边。
Shader "ArtGame/Actor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("提亮", Range(0,1)) = 0
        _Rim ("无敌亮边", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; fixed4 _Color; float _Flash, _Rim; sampler2D _RevealNoise;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float rim = 0;
                if (_Rim > 0.001)
                {
                    // 亮边画在身体外面：厚的地方约 5 像素，薄的地方几乎没有
                    float n = tex2Dlod(_RevealNoise, float4(i.uv * _MainTex_TexelSize.zw / 420.0, 0, 0)).r;
                    float w = clamp((n - 0.36) * 17, 0, 5.2);
                    for (int k = 0; k < 12; k++)
                    {
                        float2 d; sincos(k * 0.5236, d.y, d.x); d *= _MainTex_TexelSize.xy;
                        rim = max(rim, max(tex2Dlod(_MainTex, float4(i.uv + d * w, 0, 0)).a, tex2Dlod(_MainTex, float4(i.uv + d * w * 0.5, 0, 0)).a));
                    }
                    rim *= _Rim * saturate(w) * (1 - c.a);
                }
                c.rgb = (c.rgb * c.a + float3(1, 0.965, 0.839) * rim) / max(c.a + rim, 0.001); c.a += rim;
                c.rgb = lerp(c.rgb, 1, _Flash);
                return c * i.color;
            }
            ENDCG
        }
    }
}

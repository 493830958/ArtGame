// 主角、敌人、颜料：始终保持自己的颜色；支持受击提亮和无敌时的亮边明暗。
Shader "ArtGame/Actor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("提亮", Range(0,1)) = 0
        _RimDim ("亮边变暗", Range(0,1)) = 0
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
            sampler2D _MainTex; float4 _MainTex_TexelSize; fixed4 _Color; float _Flash, _RimDim;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                if (_RimDim > 0.001)
                {
                    float2 e = _MainTex_TexelSize.xy * 4; float m = 1;
                    m = min(m, tex2D(_MainTex, i.uv + float2(e.x, 0)).a); m = min(m, tex2D(_MainTex, i.uv - float2(e.x, 0)).a);
                    m = min(m, tex2D(_MainTex, i.uv + float2(0, e.y)).a); m = min(m, tex2D(_MainTex, i.uv - float2(0, e.y)).a);
                    c.rgb *= lerp(1, 0.35, (1 - m) * _RimDim);
                }
                c.rgb = lerp(c.rgb, 1, _Flash);
                return c * i.color;
            }
            ENDCG
        }
    }
}

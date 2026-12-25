// 场景用：未恢复的区域显示低饱和蓝灰，恢复区域显示原色；边缘是笔触形状。天空可顺着笔触方向流动。
Shader "ArtGame/Painted"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FogColor ("远景色", Color) = (0.16,0.29,0.55,1)
        _Fog ("远景混合", Range(0,1)) = 0
        _Fade ("整体淡入淡出", Range(0,1)) = 1
        [Toggle(_FLOW)] _Flow ("笔触流动", Float) = 0
        _FlowTex ("方向场", 2D) = "grey" {}
        _FlowAmount ("流动距离 (UV)", Vector) = (0.010, 0.020, 0, 0)
        [Toggle] _Late ("远处的灯光：比颜色边缘晚半秒亮", Float) = 0
        _FlowPeriod ("流动周期 (秒)", Float) = 2.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _FLOW
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define MAX_REVEAL 24
            sampler2D _MainTex, _FlowTex, _RevealNoise;
            fixed4 _Color, _FogColor;
            float _Fog, _FlowPeriod, _Fade, _Late;
            float4 _FlowAmount;
            float4 _Reveal[MAX_REVEAL];   // xy 圆心，z 半径（世界单位），w 主线星半秒前的半径
            float4 _RevealClip[MAX_REVEAL]; // 只在这个矩形内恢复（x0,y0,x1,y1）
            int _RevealCount;
            float _FlowEnabled;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy; return o;
            }
            float revealed (float2 w, float late)
            {
                float n = (tex2Dlod(_RevealNoise, float4(w / 8.0, 0, 0)).r - 0.5) * 2.2;
                float m = 0;
                for (int i = 0; i < _RevealCount; i++)
                {
                    float r = lerp(_Reveal[i].z, _Reveal[i].w, late);
                    float d = r - distance(w, _Reveal[i].xy) + n * saturate(r * 0.5);
                    float4 q = _RevealClip[i]; d = min(d, min(min(w.x - q.x, q.z - w.x), min(w.y - q.y, q.w - w.y)) + n);
                    m = max(m, saturate(d / 0.10) * step(0.01, r));
                }
                return m;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float k = revealed(i.world, _Late);
                fixed4 c;
                #ifdef _FLOW
                    // 两相位交替的流动贴图；时间按每秒 8 格跳动，像逐帧重画
                    float2 dir = tex2D(_FlowTex, i.uv).rg * 2 - 1;
                    float t = floor(_Time.y * 8) / 8 / _FlowPeriod;
                    float p0 = frac(t), p1 = frac(t + 0.5);
                    float2 amt = dir * _FlowAmount.xy * _FlowEnabled;
                    fixed4 a = tex2D(_MainTex, i.uv - amt * (p0 - 0.5));
                    fixed4 b = tex2D(_MainTex, i.uv - amt * (p1 - 0.5));
                    fixed4 flow = lerp(a, b, abs(p0 * 2 - 1));
                    c = lerp(tex2D(_MainTex, i.uv), flow, k * _FlowEnabled);
                #else
                    c = tex2D(_MainTex, i.uv);
                #endif
                c *= i.color;
                c.rgb = lerp(c.rgb, _FogColor.rgb, _Fog);
                float L = dot(c.rgb, float3(0.30, 0.50, 0.20));
                float3 grey = saturate((0.125 + L * 0.82) * float3(0.90, 1.00, 1.17));      // 与 概念图/场景背景/kit.py 的 gray() 一致
                c.rgb = lerp(grey, c.rgb, k); c.a *= _Fade * lerp(1, k, _Late);
                return c;
            }
            ENDCG
        }
    }
}

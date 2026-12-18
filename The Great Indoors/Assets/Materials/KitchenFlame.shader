Shader "Spider/KitchenFlame"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float h : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float h = v.texcoord.y;
                float phase = v.texcoord.x + _Time.y * 9.0 + unity_ObjectToWorld._m03;
                v.vertex.y *= .87 + .105*sin(phase) + .065*cos(phase*2.4);
                v.vertex.xz += h*h*.44*float2(sin(phase+h),cos(phase*1.4+h));
                o.pos = UnityObjectToClipPos(v.vertex);
                o.h = h;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half3 c = lerp(half3(.1,.45,1), half3(1,.91,.37), smoothstep(.03,.24,i.h));
                c = lerp(c,half3(1,.15,.015),smoothstep(.24,.87,i.h));
                return half4(c,.86*(1-smoothstep(.48,1,i.h)));
            }
            ENDCG
        }
    }
}

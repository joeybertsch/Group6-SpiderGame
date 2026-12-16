Shader "Spider/BathWater" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 GrabPass { "_BathBackground" }
 Pass {
 Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _BathBackground;
 struct V {float4 clip:SV_POSITION; float4 screen:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2;};
 V vert(appdata_base a){
 V o; o.clip=UnityObjectToClipPos(a.vertex); o.screen=ComputeGrabScreenPos(o.clip);
 o.world=mul(unity_ObjectToWorld,a.vertex).xyz; o.normal=UnityObjectToWorldNormal(a.normal); return o;
 }
 half4 frag(V i):SV_Target {
 float2 p=i.world.xz; float t=_Time.y;
 float2 ripple=.017*sin(p.xy*2.4+p.yx*.8+t*float2(1.7,-1.2))+.009*cos(p.yx*4.9-t);
 float3 n=normalize(i.normal+float3(ripple.x,0,ripple.y));
 float3 v=normalize(_WorldSpaceCameraPos-i.world);
 float3 r=reflect(-v,n);
 float3 env=DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,r),unity_SpecCube0_HDR);
 float3 through=tex2D(_BathBackground,saturate(i.screen.xy/i.screen.w+n.xz*.16)).rgb;
 float f=.035+.72*pow(1-saturate(dot(n,v)),5);
 float glint=pow(saturate(dot(r,normalize(float3(-.3,1,.35)))),120);
 return half4(lerp(through*float3(.64,.89,.91)+float3(.025,.115,.12),env+.1,f)+glint*.7,1);
 }
 ENDCG
 }
 }
 Fallback "Transparent/Diffuse"
}

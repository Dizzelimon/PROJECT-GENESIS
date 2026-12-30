Shader "Genesis/Inscription" {
 Properties { _MainTex("Type",2D)="white"{} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
 Pass {
 ZWrite Off ZTest Always Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_MainTex);
 SAMPLER(sampler_MainTex);
 struct Vary { float4 clip:SV_POSITION; float3 uv:TEXCOORD0; half4 col:COLOR; };
 Vary vert(float3 pos:POSITION, float4 tint:COLOR, float3 uv:TEXCOORD0){
   Vary o;
   o.clip=float4(pos.xy*2-1,0,1);
   o.clip.y*=_ProjectionParams.x;
   o.uv=uv;
   o.col=tint;
   #ifndef UNITY_COLORSPACE_GAMMA
   o.col.rgb=SRGBToLinear(o.col.rgb);
   #endif
   return o;
 }
 half4 frag(Vary i):SV_Target {
   half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv.xy).a;
   return half4(i.col.rgb,i.col.a*lerp(1,a,i.uv.z));
 }
 ENDHLSL
 }
 }
}

Shader "Genesis/Water" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off
 ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _Focus;
 half4 _Haze;
 struct Vary {float4 clip:SV_POSITION; float3 world:TEXCOORD0;};
 Vary vert(float3 pos:POSITION){
    Vary o;o.world=TransformObjectToWorld(pos);o.clip=TransformWorldToHClip(o.world);return o;
 }
 half4 frag(Vary i):SV_Target{
    float2 p=i.world.xz;
    float2 w=sin(p*float2(2.4,4.7)+float2(1,-1.7)*_Time.y+sin(p.yx*.9));
    float3 n=normalize(float3(.095*w.x,1,.12*w.y));
    float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
    Light sun=GetMainLight();
    float3 r=reflect(-eye,n);
    float glint=pow(saturate(dot(r,sun.direction)),75);
    float3 sky=lerp(_Haze.rgb,half3(.13,.41,.69)*(_Focus.w+.13),saturate(r.y));
    float3 rgb=lerp(half3(.025,.31,.36)*(_Focus.w+.2),sky,.22+.62*pow(1-saturate(dot(n,eye)),3))+sun.color*glint;
    rgb+=step(1.94,w.x+w.y)*.14*sun.color;
    return half4(lerp(rgb,_Haze.rgb,smoothstep(.45,1,distance(p,_Focus.xy)/_Focus.z)),.83);
 }
 ENDHLSL
 }
 }
}

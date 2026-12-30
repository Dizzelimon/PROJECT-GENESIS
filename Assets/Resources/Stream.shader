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
 float4 _Focus, _Weather;
 float _Motion;
 half4 _Haze;
 struct Vary {float4 clip:SV_POSITION; float3 world:TEXCOORD0; float packedDepth:TEXCOORD1;};
 Vary vert(float3 pos:POSITION,float4 tint:COLOR){
    Vary o;o.packedDepth=round(tint.a*255);o.world=TransformObjectToWorld(pos);o.clip=TransformWorldToHClip(o.world);return o;
 }
 half4 frag(Vary i):SV_Target{
    float2 p=i.world.xz;
    float2 w=sin(p*float2(2.4,4.7)+float2(1,-1.7)*_Motion+sin(p.yx*.9));
    float3 n=normalize(float3(.095*w.x,1,.12*w.y));
    float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
    Light sun=GetMainLight();
    float3 r=reflect(-eye,n);
    float glint=pow(saturate(dot(r,sun.direction)),75);
    float3 sky=lerp(_Haze.rgb,half3(.13,.41,.69)*(_Focus.w+.13),saturate(r.y));
    float depth=floor((i.packedDepth+.1)/16);
    float edges=round(i.packedDepth-depth*16);
    float2 uv=frac(p);
    float4 mask=fmod(floor(edges/float4(1,2,4,8)),2);
    float4 foam=mask*(1-smoothstep(.035,.12+.026*w.x,float4(uv,1-uv).xzyw));
    float shore=saturate(foam.x+foam.y+foam.z+foam.w);
    half3 baseWater=lerp(half3(.039,.44,.37),half3(.013,.127,.225),saturate((depth-1)*.19));
    float3 rgb=lerp(baseWater*(_Focus.w+.27),sky,.22+.62*pow(1-saturate(dot(n,eye)),3))+sun.color*glint;
    rgb+=step(1.94,w.x+w.y)*.14*sun.color;
    rgb+=shore*half3(.34,.38,.32)*(_Focus.w+.22);
    float haze=max(smoothstep(.45,1,distance(p,_Focus.xy)/_Focus.z),_Weather.z*smoothstep(4,66,distance(i.world,_WorldSpaceCameraPos)));
    return half4(lerp(rgb,_Haze.rgb,haze),.69+.26*saturate(depth*.24));
 }
 ENDHLSL
 }
 }
}

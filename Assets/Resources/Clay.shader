Shader "Genesis/Clay" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 struct Input { float4 pos:POSITION; float3 normal:NORMAL; float4 tint:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out {float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 rgb:COLOR; float tag:TEXCOORD2;};
 float4 _Focus, _Season, _Weather;
 float4 _Pools[4];
 float _Motion;
 half4 _Haze;
 Out vert(Input v){
   UNITY_SETUP_INSTANCE_ID(v);
   Out o;
   o.world=TransformObjectToWorld(v.pos.xyz);
   o.tag=round(v.tint.a*255);
   if(o.tag==2 || o.tag==3 || o.tag==6 || o.tag==7){
     float wind=sin(dot(o.world.xz,float2(.69,.45))+_Motion*2.7+.23*o.world.y);
     o.world.x+=wind*(.035+.05*_Weather.w);
   }
   o.clip=TransformWorldToHClip(o.world);
   o.n=TransformObjectToWorldNormal(v.normal);
   o.rgb=v.tint.rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
   o.rgb=SRGBToLinear(o.rgb);
   #endif
   return o;
 }
 half4 frag(Out i):SV_Target {
   Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
   half diffuse=saturate(dot(i.n,sun.direction))*sun.shadowAttenuation;
   half3 ambient=half3(.41,.49,.59)*(.82+.18*i.n.y)*(.37+.63*_Focus.w);
   float tag=round(i.tag);
   if(tag==1 || tag==2 || tag==3 || tag==6 || tag==8){
     float autumn=(tag==2 ? .82 : tag==6 ? .05 : .32)*_Season.z;
     half3 leaves=lerp(half3(.53,.108,.023),half3(.91,.42,.045),saturate(i.rgb.g*2));
     i.rgb=lerp(i.rgb,leaves,autumn);
     i.rgb*=1+_Season.x*half3(.03,.13,.06)-_Season.y*half3(.04,.04,.05);
     i.rgb=lerp(i.rgb,half3(.76,.83,.88),_Season.w*(tag==8 ? .1 : .86)*saturate(.34+.68*i.n.y));
     i.rgb*=1-_Weather.x*.21;
   }
   half3 rgb=i.rgb*(ambient+sun.color*diffuse*.85);
   [unroll] for(int j=0;j<4;j++){
     float fall=saturate(1-distance(i.world,_Pools[j].xyz)/max(.001,_Pools[j].w));
     rgb+=i.rgb*half3(2.4,1.05,.29)*fall*fall*(1-.82*_Focus.w);
   }
   if(tag==4) rgb+=half3(1,.46,.115)*(1-.9*_Focus.w);
   if(tag==5) rgb+=half3(1,.27,.03)*(.88+.12*sin(_Motion*9));
   float haze=smoothstep(.46,1.04,distance(i.world.xz,_Focus.xy)/_Focus.z);
   haze=max(haze,_Weather.z*smoothstep(4,66,distance(i.world,_WorldSpaceCameraPos)));
   return half4(lerp(rgb,_Haze.rgb,haze),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

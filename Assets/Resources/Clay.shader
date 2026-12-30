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
 struct Out {float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 rgb:COLOR;};
 float4 _Focus;
 half4 _Haze;
 Out vert(Input v){
   UNITY_SETUP_INSTANCE_ID(v);
   Out o;
   o.world=TransformObjectToWorld(v.pos.xyz);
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
   half3 ambient=half3(.38,.47,.56)*(.76+.24*i.n.y)*(.24+.76*_Focus.w);
   half3 rgb=i.rgb*(ambient+sun.color*diffuse*.85);
   float haze=smoothstep(_Focus.z*.46,_Focus.z*1.04,distance(i.world.xz,_Focus.xy));
   return half4(lerp(rgb,_Haze.rgb,haze),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

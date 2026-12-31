Shader "Genesis/Water" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Name "WaterForward"
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off
   ZWrite Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

   float4 _Focus, _Weather, _WindDir, _WorldOrigin;
   float4 _Pools[16];
   float4 _PoolColors[16];
   float _PoolCount;
   float _Motion, _Art03Wetness;
   half4 _Haze, _Art03SkyZenith, _Art03SkyHorizon, _Art03FogFar, _Art03SunScatter;
   float4 _Art03MistParams, _Art03LightParams;

   struct Input {
    float4 pos    : POSITION;
    float3 normal : NORMAL;
    float4 tint   : COLOR;
    float4 uv0    : TEXCOORD0;
   };

   struct Vary {
    float4 clip        : SV_POSITION;
    float3 world       : TEXCOORD0;
    half3  n           : TEXCOORD1;
    float  packedDepth : TEXCOORD2;
    float2 flow        : TEXCOORD3;
   };

   float Hash21(float2 p) {
    p = frac(p * float2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return frac(p.x * p.y);
   }

   float ValueNoise(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(
     lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), u.x),
     lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), u.x),
     u.y);
   }

   // Dual-phase flow-advected wave normal: 100% seam-free across river tiles and chunk borders!
   float2 WaveGrad(float2 p, float t) {
    float w1 = sin(p.x * 2.7 + p.y * 1.9 + t * 1.6 + sin(p.y * 1.1));
    float w2 = cos(p.x * 4.3 - p.y * 3.6 - t * 2.1 + cos(p.x * 1.3));
    float w3 = sin(p.x * 7.8 + p.y * 6.4 + t * 2.9) * 0.45;
    return float2(w1 * 0.55 + w2 * 0.35 + w3 * 0.25, w2 * 0.55 - w1 * 0.35 + w3 * 0.22);
   }

   float2 FlowRipples(float2 wp, float2 flowDir, float t) {
    float p0 = frac(t * 0.42);
    float p1 = frac(t * 0.42 + 0.5);
    float blend = abs(2.0 * p0 - 1.0);
    float2 g0 = WaveGrad(wp - flowDir * (p0 * 1.35), t);
    float2 g1 = WaveGrad(wp - flowDir * (p1 * 1.35) + float2(3.7, 5.1), t);
    return lerp(g0, g1, blend);
   }

   // Concentric expanding raindrop rings on water surface (02-Evening.png rain ripples!).
   float3 WaterRainRings(float2 wp, float t, float strength) {
    float2 normalOff = float2(0.0, 0.0);
    float ringVis = 0.0;
    [unroll]
    for (int layer = 0; layer < 2; layer++) {
     float scale = layer == 0 ? 1.25 : 2.05;
     float2 p = wp * scale + layer * 19.7;
     float2 id = floor(p);
     float2 f = frac(p) - 0.5;
     float rnd = Hash21(id + layer * 41.3);
     float2 ctr = float2(Hash21(id + 7.1), Hash21(id + 23.9)) - 0.5;
     float2 d = f - ctr * 0.42;
     float dist = length(d);
     float life = frac(t * (0.72 + 0.32 * layer) + rnd);
     float radius = life * 0.46;
     float env = exp(-abs(dist - radius) * 26.0) * (1.0 - life) * step(0.35, rnd);
     float wave = sin((dist - radius) * 42.0) * env;
     normalOff += (dist > 0.002 ? d / dist : float2(0.0, 0.0)) * wave;
     ringVis += env * smoothstep(0.02, 0.08, dist);
    }
    return float3(normalOff * strength, saturate(ringVis * strength));
   }

   Vary vert(Input v) {
    Vary o;
    o.packedDepth = round(v.tint.a * 255.0);
    o.world = TransformObjectToWorld(v.pos.xyz);
    o.clip = TransformWorldToHClip(o.world);
    o.n = SafeNormalize(TransformObjectToWorldNormal(v.normal));
    o.flow = v.uv0.zw;
    return o;
   }

   half4 frag(Vary i) : SV_Target {
    // Stable world-anchored coordinates (bounded by _WorldOrigin mod 256 -> zero chunk seams, zero precision drift!)
    float2 wp = i.world.xz + _WorldOrigin.xz;
    half3 geomN = SafeNormalize(i.n);
    half3 eye = SafeNormalize(GetWorldSpaceNormalizeViewDir(i.world));
    Light sun = GetMainLight();
    float camDist = distance(i.world, _WorldSpaceCameraPos);

    half3 skyZenith = dot(_Art03SkyZenith.rgb, half3(1, 1, 1)) > 0.001h ? _Art03SkyZenith.rgb : half3(0.24h, 0.44h, 0.68h);
    half3 skyHorizon = dot(_Art03SkyHorizon.rgb, half3(1, 1, 1)) > 0.001h ? _Art03SkyHorizon.rgb : _Haze.rgb;
    half day = (half)saturate(_Focus.w);
    half nightGlow = (half)_Art03MistParams.w;
    float foamDistFade = 1.0 - smoothstep(28.0, 82.0, camDist);

    bool isWaterfall = abs(geomN.y) < 0.5h;

    if (isWaterfall) {
     // Vertical waterfall cascade (river drops & watermill spillway!)
     float horiz = abs(geomN.x) > 0.5h ? wp.y : wp.x;
     float vRush = i.world.y * 2.8 + _Motion * 4.6;
     float streak1 = ValueNoise(float2(horiz * 6.5, vRush));
     float streak2 = ValueNoise(float2(horiz * 13.0 + 4.1, vRush * 1.45));
     float foamMask = saturate(streak1 * 0.65 + streak2 * 0.55);
     float whiteCap = smoothstep(0.34, 0.80, foamMask) * (0.48 + 0.52 * foamDistFade);

     half3 cascadeWater = lerp(half3(0.05h, 0.24h, 0.34h), half3(0.20h, 0.64h, 0.68h), day);
     half3 cascadeFoam = lerp(half3(0.32h, 0.44h, 0.62h), half3(0.90h, 0.96h, 0.99h), 0.22h + 0.78h * day);
     half3 wRgb = lerp(cascadeWater * (0.45h + 0.65h * day), cascadeFoam, (half)whiteCap);
     wRgb += sun.color * (saturate(dot(geomN, sun.direction)) * 0.30h * (half)whiteCap);

     // Catch warm evening lantern glow on the churning waterfall spray (soft-knee clamped)!
     int pCount = (int)clamp(round(_PoolCount), 0.0, 16.0);
     half3 sprayGlow = half3(0.0h, 0.0h, 0.0h);
     for (int j = 0; j < 16; j++) {
      if (j >= pCount) break;
      float rad = _Pools[j].w * 1.25;
      if (rad <= 0.001) continue;
      float d = distance(i.world, _Pools[j].xyz);
      if (d < rad) {
       half att = saturate(1.0h - (half)(d / rad));
       half4 pc = (half4)_PoolColors[j];
       sprayGlow += pc.rgb * (pc.a * att * att * (0.30h + 0.55h * (half)whiteCap) * (0.20h + 0.75h * nightGlow));
      }
     }
     wRgb += sprayGlow / (1.0h + sprayGlow * 0.85h);

     float distHazeW = smoothstep(0.42, 1.02, distance(i.world.xz, _Focus.xy) / max(16.0, _Focus.z));
     float weatherFogW = _Weather.z * smoothstep(5.0, 62.0, camDist);
     half3 fogColW = dot(_Art03FogFar.rgb, half3(1, 1, 1)) > 0.001h ? _Art03FogFar.rgb : _Haze.rgb;
     half fogW = (half)saturate(max(distHazeW, weatherFogW));
     return half4(lerp(wRgb, fogColW, fogW), (half)(0.80 + 0.15 * whiteCap));
    }

    // Horizontal river/lake water surface
    float2 rawFlow = i.flow;
    float flowMag = length(rawFlow);
    float2 flowDir = flowMag > 0.02 ? (rawFlow / flowMag) : float2(0.35, 0.25);
    float flowSpeed = lerp(0.55, 1.45, saturate(flowMag));
    float windChop = 0.065 + 0.055 * _Weather.w;

    float2 rip = FlowRipples(wp, flowDir, _Motion * flowSpeed);
    float3 rainData = float3(0.0, 0.0, 0.0);
    float rainStrength = max(_Weather.x, _Art03Wetness > 0.65 ? (_Art03Wetness - 0.65) * 1.10 : 0.0);
    if (rainStrength > 0.03) {
     rainData = WaterRainRings(wp, _Motion, saturate(rainStrength * 1.25) * (1.0 - smoothstep(18.0, 44.0, camDist)));
    }

    half3 n = SafeNormalize(half3((half)(rip.x * windChop + rainData.x * 0.14), 1.0h, (half)(rip.y * windChop + rainData.y * 0.14)));

    // Depth & shore edge extraction from packed vertex alpha
    float depth = floor((i.packedDepth + 0.1) / 16.0);
    float edges = round(i.packedDepth - depth * 16.0);
    float depthT = saturate((depth - 1.0) * 0.24);

    // Crystal turquoise shallows -> deep cerulean-teal (day) / rich twilight indigo (blue hour)
    half3 shallowDay = half3(0.065h, 0.48h, 0.43h);
    half3 deepDay    = half3(0.015h, 0.125h, 0.215h);
    half3 shallowEve = half3(0.024h, 0.105h, 0.185h);
    half3 deepEve    = half3(0.010h, 0.035h, 0.095h);
    half3 shallowCol = lerp(shallowEve, shallowDay, day);
    half3 deepCol    = lerp(deepEve, deepDay, day);
    half3 waterBody  = lerp(shallowCol, deepCol, (half)depthT);

    // Subtle sunlit riverbed caustic shimmer in shallow water (01-Morning.png clarity!)
    float caustic = pow(saturate(0.55 + 0.45 * (rip.x * rip.y)), 3.0) * (1.0 - depthT) * (float)day;
    waterBody += half3(0.10h, 0.22h, 0.18h) * (half)(caustic * 0.65);

    // Analytical Fresnel sky reflection + direct sun sparkle
    half3 r = reflect(-eye, n);
    half fresnel = 0.06h + 0.84h * pow(saturate(1.0h - saturate(dot(n, eye))), 3.8h);
    half skyGrad = pow(max(0.0001h, saturate(r.y * 0.9h + 0.1h)), 0.72h);
    half3 skyRefl = lerp(skyHorizon, skyZenith, skyGrad);
    skyRefl += _Art03SunScatter.rgb * (pow(saturate(dot(r, sun.direction)), 5.0h) * _Art03SunScatter.a * 0.45h);

    half sunGlint = pow(saturate(dot(r, sun.direction)), 96.0h) * 1.15h +
                    pow(saturate(dot(r, sun.direction)), 18.0h) * 0.14h;
    half sparkle = step(1.55h, (half)(rip.x + rip.y)) * 0.14h * day;

    half3 rgb = lerp(waterBody * (0.48h + 0.68h * day), skyRefl, fresnel * lerp(0.58h, 0.78h, day));
    rgb += sun.color * (sunGlint + sparkle);

    // Rippling golden lantern reflection streaks across deep indigo river water (02-Evening.png look, zero cream blowout!)
    int poolCount = (int)clamp(round(_PoolCount), 0.0, 16.0);
    half poolBoost = 0.18h + 0.95h * max(nightGlow, 1.0h - day);
    half3 ribbonN = SafeNormalize(half3(n.x * 2.1h, 1.0h, n.z * 2.1h));
    half rippleBreak = (half)saturate(0.32 + 0.78 * abs(rip.x * 0.75 + rip.y * 0.45));
    half3 waterLanternRefl = half3(0.0h, 0.0h, 0.0h);

    for (int j = 0; j < 16; j++) {
     if (j >= poolCount) break;
     float rad = _Pools[j].w;
     if (rad <= 0.001) continue;
     float3 toL = _Pools[j].xyz - i.world;
     float dist = length(toL);
     float reflReach = rad * 2.65;
     if (dist >= reflReach) continue;
     half3 L = (half3)(toL / max(dist, 0.001));
     half3 Hl = SafeNormalize(L + eye);
     half ndoth = saturate(dot(ribbonN, Hl));
     half crispSpark = pow(ndoth, 84.0h) * 1.45h;
     half shimmerStreak = pow(ndoth, 28.0h) * 0.42h * rippleBreak;
     half att = saturate(1.0h - (half)(dist / reflReach));
     att = att * att;
     half4 pCol = (half4)_PoolColors[j];
     // Deep warm amber-gold water shimmer (preserves deep twilight indigo water around the streaks!)
     half3 amberTint = pCol.rgb * half3(1.0h, 0.84h, 0.56h);
     waterLanternRefl += amberTint * (pCol.a * (crispSpark + shimmerStreak) * att * poolBoost * (0.38h + 0.62h * fresnel));
    }
    // Soft-knee compress combined lantern ribbons so overlapping bridge lights stay molten amber, never clipped cream!
    waterLanternRefl = waterLanternRefl / (1.0h + waterLanternRefl * 1.15h);
    rgb += waterLanternRefl;

    // Crisp animated organic shore foam on wet/dry tile edges (smoothly faded with distance!)
    float2 uv = frac(wp);
    float4 edgeMask = fmod(floor(edges / float4(1.0, 2.0, 4.0, 8.0)), 2.0);
    float foamNoise = ValueNoise(wp * 4.2 - flowDir * _Motion * 1.1);
    float foamWidth = 0.095 + 0.045 * rip.x + 0.045 * foamNoise;
    float4 shoreDist = float4(uv.x, 1.0 - uv.x, uv.y, 1.0 - uv.y);
    float4 foam = edgeMask * (1.0 - smoothstep(0.02, foamWidth, shoreDist));
    half shore = (half)saturate(foam.x + foam.y + foam.z + foam.w);
    shore = smoothstep(0.18h, 0.86h, shore * (half)(0.75 + 0.45 * foamNoise)) * (half)foamDistFade;

    half3 foamCol = lerp(half3(0.34h, 0.45h, 0.62h), half3(0.90h, 0.96h, 0.99h), 0.22h + 0.78h * day);
    rgb = lerp(rgb, foamCol, shore * 0.78h);

    // Subtle highlight on raindrop ripple rings
    rgb += lerp(half3(0.38h, 0.50h, 0.70h), half3(0.84h, 0.92h, 0.98h), day) * (half)(rainData.z * 0.14);

    // Peak-channel shoulder keeps golden water reflections richly saturated without white blowout
    half wPeak = max(rgb.r, max(rgb.g, rgb.b));
    if (wPeak > 0.92h) {
     half wTarget = 0.92h + (wPeak - 0.92h) / (1.0h + (wPeak - 0.92h) * 1.25h);
     rgb *= wTarget / wPeak;
    }

    // Dual Fog matching Clay.shader seamlessly
    float distHaze = smoothstep(0.42, 1.02, distance(i.world.xz, _Focus.xy) / max(16.0, _Focus.z));
    float weatherFog = _Weather.z * smoothstep(5.0, 62.0, camDist);
    float heightFactor = exp(-max(0.0, i.world.y - _Art03MistParams.x) * _Art03MistParams.y);
    float valleyMist = heightFactor * _Art03MistParams.z * smoothstep(10.0, 72.0, camDist);
    half fog = (half)saturate(max(max(distHaze, weatherFog), valleyMist));

    half3 fogCol = dot(_Art03FogFar.rgb, half3(1, 1, 1)) > 0.001h ? _Art03FogFar.rgb : _Haze.rgb;
    half sunScatter = pow(saturate(dot(-eye, sun.direction)), 5.0h) * _Art03SunScatter.a;
    fogCol = lerp(fogCol, fogCol + _Art03SunScatter.rgb * 0.55h, saturate(sunScatter));

    half alpha = saturate(0.68h + 0.26h * (half)saturate(depth * 0.24) + shore * 0.24h + fresnel * 0.14h);
    return half4(lerp(rgb, fogCol, fog), alpha);
   }
   ENDHLSL
  }
 }
}

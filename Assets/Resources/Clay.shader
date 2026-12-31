Shader "Genesis/Clay" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Name "ForwardLit"
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

   TEXTURE2D_ARRAY(_Art03Albedo);
   SAMPLER(sampler_Art03Albedo);
   TEXTURE2D_ARRAY(_Art03Mask);
   SAMPLER(sampler_Art03Mask);

   float4 _Focus, _Season, _Weather, _WindDir, _WorldOrigin;
   float4 _Pools[16];
   float4 _PoolColors[16];
   float _PoolCount;
   float _Motion, _Art03Wetness, _Art03AtlasReady;
   half4 _Haze, _Art03SkyZenith, _Art03SkyHorizon, _Art03GroundBounce, _Art03FogFar, _Art03SunScatter;
   float4 _Art03MistParams, _Art03LightParams;

   struct Input {
    float4 pos    : POSITION;
    float3 normal : NORMAL;
    float4 tint   : COLOR;
    float4 uv0    : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };

   struct Out {
    float4 clip      : SV_POSITION;
    float3 world     : TEXCOORD0;
    half3  n         : TEXCOORD1;
    half3  rgb       : COLOR;
    float4 meta      : TEXCOORD2; // x=tag, y=ao, z=matId, w=heightBias
    float3 objPos    : TEXCOORD3;
    half3  objNormal : TEXCOORD4;
    half2  grain     : TEXCOORD5;
   };

   float Hash21(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
   }

   float ValueNoise2D(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i);
    float b = Hash21(i + float2(1.0, 0.0));
    float c = Hash21(i + float2(0.0, 1.0));
    float d = Hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
   }

   // Concentric expanding raindrop ripple normal perturbation on flat puddles.
   float2 RainRipples(float2 wp, float t, float strength) {
    float2 delta = float2(0.0, 0.0);
    [unroll]
    for (int layer = 0; layer < 2; layer++) {
     float scale = layer == 0 ? 1.45 : 2.35;
     float2 p = wp * scale + layer * 17.3;
     float2 id = floor(p);
     float2 f = frac(p) - 0.5;
     float rnd = Hash21(id + layer * 31.7);
     float2 center = float2(Hash21(id + 11.3), Hash21(id + 27.9)) - 0.5;
     float2 d = f - center * 0.45;
     float dist = length(d);
     float life = frac(t * (0.75 + 0.35 * layer) + rnd);
     float radius = life * 0.48;
     float ring = exp(-abs(dist - radius) * 28.0) * sin((dist - radius) * 44.0) * (1.0 - life);
     float active = step(0.32, rnd);
     delta += (dist > 0.002 ? (d / dist) : float2(0.0, 0.0)) * ring * active;
    }
    return delta * strength;
   }

   float MaterialScale(int matId) {
    // Every scale is a divisor/multiple of Atlas.Size = 24 for 0-seam chunk stitching.
    if (matId == 8) return 2.0; // MatFabric (0.5u crisp cloth weave on villagers)
    if (matId == 0 || matId == 1 || matId == 4 || matId == 6 || matId == 9 || matId == 10)
     return 0.5; // 2.0u broad tile: clay, plaster, masonry, copper, soil, cobble
    return 1.0;  // 1.0u crisp tile: wood, timber, tile, straw, bark, foliage, skin, metal, glass
   }

   half DetailStrength(int matId) {
    if (matId == 13) return 0.24h; // MatSkin stays super clean
    if (matId == 1)  return 0.62h; // MatPlaster calm, never noisy
    if (matId == 9)  return 0.58h; // MatSoil painterly meadow
    if (matId == 0)  return 0.45h; // MatDefault gentle clay
    if (matId == 12) return 0.70h; // MatFoliage soft cluster dabs
    return 0.92h;
   }

   float2 AlignGrain(float2 uv, half2 grain, int matId) {
    if ((matId == 2 || matId == 3 || matId == 5 || matId == 6 || matId == 7 || matId == 8) &&
        (abs(grain.x) + abs(grain.y) > 0.05h)) {
     float2 g = normalize(float2(grain));
     return float2(dot(uv, g), dot(uv, float2(-g.y, g.x)));
    }
    return uv;
   }

   void SampleMaterialTriplanar(float3 objPos, half3 objN, half2 grain, int matId,
                                out half3 detailAlbedo, out half4 mask) {
    if (_Art03AtlasReady < 0.5) {
     detailAlbedo = half3(0.5h, 0.5h, 0.5h);
     mask = half4(0.22h, 0.0h, 0.5h, 0.25h);
     return;
    }
    float sc = MaterialScale(matId);
    float3 an = abs(float3(objN));
    float3 w = pow(max(an, 1e-4), 8.0);
    w /= (w.x + w.y + w.z);
    float slice = clamp((float)matId, 0.0, 15.0);

    // Fast single-tap path for axis-aligned voxel quads (zero quad divergence inside any flat face).
    if (w.y > 0.96) {
     float2 uv = AlignGrain(objPos.xz * sc, grain, matId);
     detailAlbedo = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uv, slice).rgb;
     mask = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uv, slice);
    } else if (w.z > 0.96) {
     float2 uv = objPos.xy * sc;
     detailAlbedo = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uv, slice).rgb;
     mask = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uv, slice);
    } else if (w.x > 0.96) {
     float2 uv = objPos.zy * sc;
     detailAlbedo = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uv, slice).rgb;
     mask = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uv, slice);
    } else {
     float2 uvY = AlignGrain(objPos.xz * sc, grain, matId);
     float2 uvX = objPos.zy * sc;
     float2 uvZ = objPos.xy * sc;
     half3 aX = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uvX, slice).rgb;
     half3 aY = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uvY, slice).rgb;
     half3 aZ = SAMPLE_TEXTURE2D_ARRAY(_Art03Albedo, sampler_Art03Albedo, uvZ, slice).rgb;
     half4 mX = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uvX, slice);
     half4 mY = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uvY, slice);
     half4 mZ = SAMPLE_TEXTURE2D_ARRAY(_Art03Mask, sampler_Art03Mask, uvZ, slice);
     detailAlbedo = aX * (half)w.x + aY * (half)w.y + aZ * (half)w.z;
     mask = mX * (half)w.x + mY * (half)w.y + mZ * (half)w.z;
    }
   }

   Out vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    o.objPos = v.pos.xyz;
    o.objNormal = SafeNormalize(v.normal);
    o.world = TransformObjectToWorld(v.pos.xyz);

    float tag = round(v.tint.a * 255.0);
    float ao = v.uv0.x > 0.001 ? saturate(v.uv0.x) : 1.0;
    float matId = clamp(round(v.uv0.y), 0.0, 15.0);
    o.grain = half2(v.uv0.zw);

    float2 windDir = length(_WindDir.xy) > 0.01 ? normalize(_WindDir.xy) : float2(0.84, 0.54);
    float gust = max(0.20, _WindDir.z + _Weather.w * 0.85);
    float2 wp = o.world.xz + _WorldOrigin.xz;

    // Unified phase wind sway for foliage, grass, crops, evergreens & hanging banners.
    if (tag == 2.0 || tag == 3.0 || tag == 6.0 || tag == 7.0) {
     float phase = dot(wp, windDir) * (tag == 7.0 ? 0.58 : 0.72) - _Motion * (tag == 7.0 ? 2.6 : 2.35) + o.world.y * 0.25;
     float sway = sin(phase) + 0.35 * sin(phase * 1.9 + 1.3);
     float amp = tag == 6.0 ? 0.022 : tag == 7.0 ? 0.052 : tag == 3.0 ? 0.042 : 0.036;
     if (tag == 3.0 || tag == 7.0) {
      // Pin grass/crop bases so tips lean organically in the breeze.
      amp *= saturate(frac(v.pos.y * 1.25) * 1.6 + 0.15);
     }
     o.world.xz += windDir * (sway * amp * (0.75 + 0.95 * gust));
    } else if (tag == 10.0) {
     // Hanging sunrise banners flutter smoothly along their vertical drop.
     float ripple = sin(o.world.y * 5.2 - _Motion * 4.2 + dot(wp, windDir) * 1.6);
     float hang = saturate(1.0 - frac(v.pos.y * 0.7));
     o.world.xz += windDir * (ripple * (0.024 + 0.036 * gust) * (0.35 + 0.65 * hang));
    }

    o.clip = TransformWorldToHClip(o.world);
    o.n = SafeNormalize(TransformObjectToWorldNormal(v.normal));
    o.rgb = v.tint.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     o.rgb = SRGBToLinear(o.rgb);
    #endif
    o.meta = float4(tag, ao, matId, v.pos.y);
    return o;
   }

   half3 EvalAnalyticalSky(half3 dir, half3 sunDir, half3 skyZenith, half3 skyHorizon, half4 sunScatter) {
    half up = saturate(dir.y * 0.85h + 0.15h);
    half3 sky = lerp(skyHorizon, skyZenith, pow(max(0.0001h, up), 0.72h));
    half sunAmt = pow(saturate(dot(dir, sunDir)), 5.0h);
    sky += sunScatter.rgb * (sunAmt * sunScatter.a * 0.65h);
    return sky;
   }

   half4 frag(Out i) : SV_Target {
    int tag = (int)round(i.meta.x);
    int matId = (int)clamp(round(i.meta.z), 0.0, 15.0);
    half vertexAO = (half)saturate(i.meta.y);
    half3 N = SafeNormalize(i.n);
    half3 V = SafeNormalize(GetWorldSpaceNormalizeViewDir(i.world));
    float camDist = distance(i.world, _WorldSpaceCameraPos);
    float2 wp = i.world.xz + _WorldOrigin.xz;

    // 1. Triplanar procedural material micro-albedo & PBR/relief masks
    half3 rawDetail;
    half4 mask;
    SampleMaterialTriplanar(i.objPos, SafeNormalize(i.objNormal), i.grain, matId, rawDetail, mask);
    #ifdef UNITY_COLORSPACE_GAMMA
     rawDetail = SRGBToLinear(rawDetail);
    #endif

    half distFade = (half)(1.0 - smoothstep(42.0, 128.0, camDist));
    half dStr = DetailStrength(matId) * (0.35h + 0.65h * distFade);
    half3 albedo = i.rgb * lerp(half3(1.0h, 1.0h, 1.0h), rawDetail * 2.0h, dStr);

    half smoothness = mask.r;
    half metallic = mask.g;
    half microH = mask.b;
    half puddleMask = mask.a;

    // 2. Micro-bevel normal perturbation from _Art03Mask.b (fades cleanly with distance)
    half3 microN = N;
    if (distFade > 0.05h && matId != 13) {
     float3 dpdx = ddx(i.world);
     float3 dpdy = ddy(i.world);
     float dhdx = ddx((float)microH);
     float dhdy = ddy((float)microH);
     float3 r1 = cross(dpdy, float3(N));
     float3 r2 = cross(float3(N), dpdx);
     float det = dot(dpdx, r1);
     if (abs(det) > 1e-5) {
      float3 surfGrad = sign(det) * (dhdx * r1 + dhdy * r2) / max(abs(det), 1e-4);
      float bumpScale = (matId == 10 || matId == 4 || matId == 5 || matId == 6) ? 0.14 : 0.08;
      float gLen = length(surfGrad);
      if (gLen > 0.001) {
       surfGrad *= min(gLen, 2.2) / gLen;
       microN = SafeNormalize(N - (half3)(surfGrad * (bumpScale * (float)distFade)));
      }
     }
    }

    // 3. Seasonal foliage/soil palette & dynamic snow cap
    if (tag == 1 || tag == 2 || tag == 3 || tag == 6 || tag == 8) {
     half autumn = (half)((tag == 2 ? 0.84 : tag == 6 ? 0.06 : 0.30) * _Season.z);
     half3 autumnPalette = lerp(half3(0.68h, 0.12h, 0.025h), half3(0.96h, 0.48h, 0.06h), saturate(i.rgb.g * 2.1h));
     albedo = lerp(albedo, autumnPalette * lerp(1.0h, rawDetail.g * 2.0h, 0.5h), autumn);
     albedo *= 1.0h + (half)_Season.x * half3(0.03h, 0.12h, 0.05h) - (half)_Season.y * half3(0.03h, 0.03h, 0.04h);
    }

    // WetStone (riverbanks/mill stone base) gets subtle mossy dampness near waterline
    if (tag == 11) {
     half moss = saturate((0.70h - microH) * 1.4h) * saturate(0.6h + 0.4h * N.y);
     albedo = lerp(albedo, albedo * half3(0.76h, 0.96h, 0.78h), moss * 0.38h);
    }

    // Snow cap on upward surfaces (respects dry biomes, lanterns, flames, windows, people, brush markers)
    half snowDrive = saturate((half)_Season.w * 0.88h + (half)_Weather.y * 0.82h);
    if (snowDrive > 0.01h && tag != 4 && tag != 5 && tag != 8 && tag != 12 && tag != 13 && matId != 13 && matId != 8) {
     half snowCover = snowDrive * smoothstep(0.32h, 0.80h, N.y) * smoothstep(0.18h, 0.68h, microH + 0.35h * snowDrive);
     half snowStrength = (tag == 1 || tag == 2 || tag == 3 || tag == 6) ? 0.90h : (tag == 9 || matId == 10) ? 0.58h : 0.76h;
     half snowAmt = saturate(snowCover * snowStrength);
     albedo = lerp(albedo, half3(0.82h, 0.88h, 0.94h), snowAmt);
     smoothness = lerp(smoothness, 0.24h, snowAmt);
     metallic *= (1.0h - snowAmt);
    }

    // 4. Dynamic weather wetness & reflective puddles (especially roads, cobbles & wet stone!)
    half globalWet = saturate((half)max(_Weather.x, _Art03Wetness));
    half snowSuppress = 1.0h - saturate((half)_Weather.y * 1.2h);
    half wetEff = globalWet * snowSuppress;
    if (tag == 11) wetEff = max(wetEff, 0.62h);

    half upMask = smoothstep(0.45h, 0.92h, N.y);
    half damp = wetEff * saturate(0.38h + 0.62h * N.y);

    half puddle = 0.0h;
    if (wetEff > 0.05h && upMask > 0.02h && (tag == 9 || tag == 11 || matId == 10 || matId == 4 || matId == 9)) {
     float macroN = ValueNoise2D(wp * 0.22) * 0.65 + ValueNoise2D(wp * 0.58 + 7.3) * 0.35;
     half baseBias = (tag == 9 || matId == 10) ? 0.42h : (tag == 11) ? 0.30h : -0.04h;
     half rawPuddle = (half)macroN * 0.60h + puddleMask * 0.58h + baseBias - 0.52h;
     puddle = saturate(rawPuddle * 2.5h) * wetEff * upMask;
    }

    // Darken porous wet surfaces physically (preserving metals, emissive glass & brush markers)
    if (damp > 0.01h && tag != 4 && tag != 5 && tag != 12 && tag != 13) {
     half porosity = (1.0h - metallic) * (matId == 15 ? 0.15h : 1.0h);
     albedo *= lerp(1.0h, 0.62h, damp * porosity * (0.62h + 0.38h * puddle));
     smoothness = lerp(smoothness, max(smoothness, 0.78h), damp * 0.76h);
     smoothness = lerp(smoothness, 0.96h, puddle);
    }

    // Flatten puddle normal & add animated concentric raindrop rings
    half3 shadeN = lerp(microN, half3(0.0h, 1.0h, 0.0h), puddle * 0.92h);
    if (puddle > 0.18h && (_Weather.x > 0.03 || _Art03Wetness > 0.60) && distFade > 0.10h) {
     float rippleAmp = (_Weather.x > 0.03 ? saturate(_Weather.x * 1.4) : 0.38) * (float)puddle * (float)distFade;
     float2 rip = RainRipples(wp, _Motion, rippleAmp * 0.16);
     shadeN = SafeNormalize(shadeN + half3((half)rip.x, 0.0h, (half)rip.y));
    }

    // 5. Direct Sun + Shadow + Sky Hemisphere + Warm Ground Bounce + Colored Corner AO
    Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
    half NdotL = saturate(dot(shadeN, sun.direction));
    half shadowAtten = (half)sun.shadowAttenuation;
    half cavityAO = lerp(0.84h, 1.05h, microH);
    half ao = lerp(1.0h, vertexAO, 0.88h);

    // Rich colored shadow ambient (cool zenith blue + warm ground bounce, never muddy gray!)
    half3 skyZenith = _Art03SkyZenith.rgb;
    half3 skyHorizon = _Art03SkyHorizon.rgb;
    half3 groundBounce = _Art03GroundBounce.rgb;
    if (dot(skyZenith, half3(1, 1, 1)) < 0.001h) {
     // Safe fallback if shader rendered before Art03Lighting initializes globals
     skyZenith = half3(0.28h, 0.44h, 0.66h);
     skyHorizon = half3(0.65h, 0.72h, 0.78h);
     groundBounce = half3(0.26h, 0.24h, 0.18h);
    }

    half hemiUp = saturate(shadeN.y * 0.5h + 0.5h);
    // Integrate upper sky dome (horizon + zenith) so upward shadows stay luminous cool-blue (#8E95A3 on cream plaster), never dark/oversaturated!
    half3 skyDome = lerp(skyHorizon * 0.90h, skyZenith * 0.88h + skyHorizon * 0.28h, saturate(shadeN.y * 0.65h));
    half3 hemiAmbient = lerp(groundBounce * 0.90h, skyDome, hemiUp);
    // Subtle bounced warmth on sun-opposing shadowed faces
    hemiAmbient += groundBounce * (0.16h * saturate(-dot(shadeN, sun.direction)));

    // Colored AO keeps deep voxel corners rich & sculptural instead of dirty gray
    half3 aoColor = lerp(ao * ao * (skyZenith * 0.45h + 0.35h), half3(1.0h, 1.0h, 1.0h), ao);

    half3 diffuseColor = albedo * (1.0h - metallic * 0.82h);
    half3 specF0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);
    specF0 = lerp(specF0, half3(0.06h, 0.06h, 0.06h), puddle);

    half3 directDiff = diffuseColor * sun.color * (NdotL * shadowAtten * lerp(0.72h, 1.0h, ao) * 0.92h);
    half3 ambientDiff = diffuseColor * hemiAmbient * aoColor * cavityAO * 0.96h;

    // Direct sun Blinn-Phong specular (wet stone, copper seams, metal, tiles, glass)
    half3 Hsun = SafeNormalize(sun.direction + V);
    half specPow = exp2(2.0h + smoothness * 8.0h);
    half sunSpec = pow(saturate(dot(shadeN, Hsun)), specPow) * (0.04h + smoothness * smoothness * 0.42h);
    half3 directSpec = specF0 * sun.color * (sunSpec * shadowAtten * NdotL * (1.0h + metallic * 2.2h + puddle * 1.4h));

    // Analytical Fresnel sky reflection on glossy / wet / metallic surfaces
    half NdotV = saturate(dot(shadeN, V));
    half fresnel = pow(saturate(1.0h - NdotV), 3.6h);
    half3 R = reflect(-V, shadeN);
    half3 envSky = EvalAnalyticalSky(R, sun.direction, skyZenith, skyHorizon, _Art03SunScatter);
    bool isCobbleRoad = (tag == 9 || tag == 11 || matId == 10);
    half cobbleBoost = isCobbleRoad ? 1.28h : 1.0h;
    half envWeight = saturate((puddle * (0.34h + 0.68h * fresnel) +
                              damp * smoothness * (0.14h + 0.32h * fresnel)) * cobbleBoost +
                              metallic * (0.22h + 0.45h * fresnel) +
                              (matId == 15 ? 0.30h + 0.45h * fresnel : 0.0h));
    half3 envSpec = lerp(half3(1.0h, 1.0h, 1.0h), albedo, metallic * 0.75h) * envSky * envWeight;

    half3 rgb = ambientDiff + directDiff + directSpec + envSpec;

    // 6. Dynamic Warm Light Pools (_Pools[16]) — soft-knee compressed diffuse + crisp wet-cobble golden streaks!
    half nightGlow = (half)_Art03MistParams.w;
    half poolScale = 0.20h + 0.85h * max(nightGlow, saturate(1.0h - (half)_Focus.w));
    int count = (int)clamp(round(_PoolCount), 0.0, 16.0);
    half wetSpecBoost = saturate((puddle * 1.55h + damp * smoothness * 0.95h) * cobbleBoost + metallic * 0.65h);
    half3 poolDiffuseAccum = half3(0.0h, 0.0h, 0.0h);
    half3 poolSpecAccum = half3(0.0h, 0.0h, 0.0h);

    for (int j = 0; j < 16; j++) {
     if (j >= count) break;
     float rad = _Pools[j].w;
     if (rad <= 0.001) continue;
     float3 toLight = _Pools[j].xyz - i.world;
     float dist = length(toLight);
     // Extended reflection reach on wet cobbles/puddles so bridge & mill lanterns streak across wet paving!
     float reach = rad * (1.0 + (isCobbleRoad ? 1.25 : 0.80) * (float)max(puddle, damp * 0.65h));
     if (dist >= reach) continue;
     half3 L = (half3)(toLight / max(dist, 0.001));
     half4 pCol = (half4)_PoolColors[j];
     half3 lRgb = pCol.rgb * (pCol.a * poolScale);

     // Warm diffuse wrap illumination (accumulated before soft-knee rolloff so overlapping lanterns never blow out cream plaster!)
     if (dist < rad) {
      half att = saturate(1.0h - (half)(dist / rad));
      att = att * att / (1.0h + 0.28h * (half)(dist * dist));
      half wrapL = 0.28h + 0.72h * saturate(dot(shadeN, L));
      poolDiffuseAccum += lRgb * (att * wrapL * 1.12h);
     }

     // Wet cobblestone / puddle / metal golden lantern specular reflection (02-Evening.png molten amber streaks!)
     if (wetSpecBoost > 0.05h) {
      half rAtt = saturate(1.0h - (half)(dist / reach));
      rAtt = rAtt * rAtt;
      half3 Hl = SafeNormalize(L + V);
      half lSpecPow = lerp(26.0h, 118.0h, smoothness);
      half lSpec = pow(saturate(dot(shadeN, Hl)), lSpecPow);
      half streakGlint = pow(saturate(dot(shadeN, Hl)), 16.0h) * (isCobbleRoad ? 0.36h : 0.20h);
      poolSpecAccum += lRgb * (lSpec * 1.75h + streakGlint) * (rAtt * wetSpecBoost * (0.42h + 0.58h * fresnel));
     }
    }

    // Smooth soft-knee Reinhard rolloff preserves plaster trowel texture, timber contrast & warm honey hue!
    poolDiffuseAccum = poolDiffuseAccum / (1.0h + poolDiffuseAccum * 0.68h);
    poolSpecAccum = poolSpecAccum / (1.0h + poolSpecAccum * 0.52h);
    rgb += diffuseColor * poolDiffuseAccum + poolSpecAccum;

    // 7. Emissive windows (Pane=4), hearth flames (Flame=5), hanging lanterns (Lantern=12)
    if (tag == 4) {
     float wCell = Hash21(floor(wp * 0.5));
     half flicker = (half)(0.93 + 0.07 * sin(_Motion * 4.5 + wCell * 24.0));
     half winPower = max(0.08h, nightGlow * 1.15h);
     rgb += half3(1.12h, 0.52h, 0.12h) * (winPower * flicker);
    } else if (tag == 5) {
     half flicker = (half)(0.86 + 0.14 * sin(_Motion * 11.5 + i.world.y * 4.0));
     rgb += half3(1.50h, 0.42h, 0.05h) * flicker;
    } else if (tag == 12) {
     half flicker = (half)(0.92 + 0.08 * sin(_Motion * 7.5 + wp.x * 3.1));
     half lanPower = 0.40h + 1.35h * nightGlow;
     rgb += half3(1.45h, 0.74h, 0.16h) * (lanPower * flicker);
    } else if (tag == 13) {
     // Nature God-mode target brush ring: crisp self-luminous terrain marker with gentle pulse
     half pulse = (half)(0.86 + 0.18 * sin(_Motion * 4.8 + (wp.x + wp.y) * 0.55));
     rgb = i.rgb * (1.26h * pulse);
    }

    // Peak-channel filmic shoulder preserves hue & plaster micro-detail without clipping warm amber to flat yellow!
    half peak = max(rgb.r, max(rgb.g, rgb.b));
    if (peak > 0.90h) {
     half target = 0.90h + (peak - 0.90h) / (1.0h + (peak - 0.90h) * 1.25h);
     rgb *= target / peak;
    }

    // 8. Dual Fog: Height-based valley mist + Distance aerial perspective + Sun-scattering halo
    float distHaze = smoothstep(0.42, 1.02, distance(i.world.xz, _Focus.xy) / max(16.0, _Focus.z));
    float weatherFog = _Weather.z * smoothstep(5.0, 62.0, camDist);
    float heightFactor = exp(-max(0.0, i.world.y - _Art03MistParams.x) * _Art03MistParams.y);
    float valleyMist = heightFactor * _Art03MistParams.z * smoothstep(10.0, 72.0, camDist);
    half totalFog = (half)saturate(max(max(distHaze, weatherFog), valleyMist));

    half3 fogCol = dot(_Art03FogFar.rgb, half3(1, 1, 1)) > 0.001h ? _Art03FogFar.rgb : _Haze.rgb;
    half3 viewDir = -V;
    half sunScatter = pow(saturate(dot(viewDir, sun.direction)), 5.0h) * _Art03SunScatter.a;
    fogCol = lerp(fogCol, fogCol + _Art03SunScatter.rgb * 0.55h, saturate(sunScatter));
    // Cool misty tint for low valley mist
    half3 mistCol = lerp(fogCol, _Art03SkyHorizon.rgb * 0.92h, 0.32h);
    half3 finalFogCol = lerp(fogCol, mistCol, saturate((half)valleyMist * 1.5h));

    return half4(lerp(rgb, finalFogCol, totalFog), 1.0h);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

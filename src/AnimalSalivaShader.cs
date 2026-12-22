// TimeLight Animal Dung and Slobber: PostStage.Scene HDR GLSL shader for multi-species
// wet muzzle sheen, elastic jaw saliva bridges, swaying drool ropes, falling droplets, and refraction.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    internal static class AnimalSalivaShader
    {
        public const int MaxAnimals = 8;
        public const int MaxLights = 6;

        public static readonly string Fragment = BuildFragment();

        private static string BuildFragment()
        {
            var sb = new StringBuilder(16384);
            sb.Append("""
                #version 330 core
                in vec2 vUv;
                out vec4 oColor;

                uniform sampler2D uImage;
                uniform sampler2D uDepth;
                uniform sampler2D uNormal;
                uniform vec2 uViewport;
                uniform vec2 uPlanes;
                uniform float uTime;

                uniform vec4 uCamEye;      // xyz eye, w = tanX
                uniform vec4 uRayShift;
                uniform vec4 uCamRight;    // xyz right, w = topDown (0 or 1)
                uniform vec4 uCamUp;       // xyz up, w = tanY
                uniform vec4 uCamBack;     // xyz back, w = aspect

                uniform vec4 uSalivaMeta;  // x = animalCount, y = lightCount, z = wetnessStrength, w = glistenIntensity
                uniform vec4 uSalivaShape; // x = strandThickness, y = droolLength, z = dripRate, w = refractionStrength
                uniform vec4 uSalivaLook;  // x = frothyOpacity, y = swayAmount, z = simTime, w = sunStrength

                uniform vec4 uSunDir;      // xyz toward sun, w = daylight [0..1]
                uniform vec4 uSunCol;      // rgb sun color, w = skyAmbient
                """);
            sb.Append('\n');

            for (int i = 0; i < MaxLights; i++)
            {
                sb.Append($"uniform vec4 uLightPos{i};\n");
                sb.Append($"uniform vec4 uLightCol{i};\n");
            }

            for (int i = 0; i < MaxAnimals; i++)
            {
                sb.Append($"uniform vec4 uABox{i};\n");
                sb.Append($"uniform vec4 uAUpC{i};\n");   // xyz, w = droolScale
                sb.Append($"uniform vec4 uALoC{i};\n");   // xyz, w = seed
                sb.Append($"uniform vec4 uAUpL{i};\n");   // xyz, w = jawGap
                sb.Append($"uniform vec4 uAUpR{i};\n");   // xyz, w = activity
                sb.Append($"uniform vec4 uALoL{i};\n");   // xyz, w = groundY
                sb.Append($"uniform vec4 uALoR{i};\n");   // xyz, w = fadeWeight
                sb.Append($"uniform vec4 uAChin{i};\n");  // xyz, w = bridgeMaxGap
                sb.Append($"uniform vec4 uASway{i};\n");  // xyz, w = wetMod
            }

            sb.Append(PostPass.DepthGlsl).Append('\n');
            AnimalVrSurface.AppendNormals(sb, true);

            sb.Append("""
                void getLight(int idx, out vec4 pos, out vec4 col)
                {
                    if (idx < 3)
                    {
                        if (idx == 0) { pos = uLightPos0; col = uLightCol0; }
                        else if (idx == 1) { pos = uLightPos1; col = uLightCol1; }
                        else { pos = uLightPos2; col = uLightCol2; }
                    }
                    else
                    {
                        if (idx == 3) { pos = uLightPos3; col = uLightCol3; }
                        else if (idx == 4) { pos = uLightPos4; col = uLightCol4; }
                        else { pos = uLightPos5; col = uLightCol5; }
                    }
                }

                void getAnimal(
                    int idx,
                    out vec4 box,
                    out vec4 upC,
                    out vec4 loC,
                    out vec4 upL,
                    out vec4 upR,
                    out vec4 loL,
                    out vec4 loR,
                    out vec4 chin,
                    out vec4 sway)
                {
                    if (idx < 4)
                    {
                        if (idx == 0) { box = uABox0; upC = uAUpC0; loC = uALoC0; upL = uAUpL0; upR = uAUpR0; loL = uALoL0; loR = uALoR0; chin = uAChin0; sway = uASway0; }
                        else if (idx == 1) { box = uABox1; upC = uAUpC1; loC = uALoC1; upL = uAUpL1; upR = uAUpR1; loL = uALoL1; loR = uALoR1; chin = uAChin1; sway = uASway1; }
                        else if (idx == 2) { box = uABox2; upC = uAUpC2; loC = uALoC2; upL = uAUpL2; upR = uAUpR2; loL = uALoL2; loR = uALoR2; chin = uAChin2; sway = uASway2; }
                        else { box = uABox3; upC = uAUpC3; loC = uALoC3; upL = uAUpL3; upR = uAUpR3; loL = uALoL3; loR = uALoR3; chin = uAChin3; sway = uASway3; }
                    }
                    else
                    {
                        if (idx == 4) { box = uABox4; upC = uAUpC4; loC = uALoC4; upL = uAUpL4; upR = uAUpR4; loL = uALoL4; loR = uALoR4; chin = uAChin4; sway = uASway4; }
                        else if (idx == 5) { box = uABox5; upC = uAUpC5; loC = uALoC5; upL = uAUpL5; upR = uAUpR5; loL = uALoL5; loR = uALoR5; chin = uAChin5; sway = uASway5; }
                        else if (idx == 6) { box = uABox6; upC = uAUpC6; loC = uALoC6; upL = uAUpL6; upR = uAUpR6; loL = uALoL6; loR = uALoR6; chin = uAChin6; sway = uASway6; }
                        else { box = uABox7; upC = uAUpC7; loC = uALoC7; upL = uAUpL7; upR = uAUpR7; loL = uALoL7; loR = uALoR7; chin = uAChin7; sway = uASway7; }
                    }
                }

                float ggxSpec(vec3 n, vec3 l, vec3 v, float rough)
                {
                    float ndl = max(dot(n, l), 0.0);
                    float ndv = max(dot(n, v), 0.02);
                    if (ndl <= 0.0) return 0.0;
                    vec3 h = normalize(l + v);
                    float ndh = max(dot(n, h), 0.0);
                    float a = max(rough * rough, 0.0015);
                    float a2 = a * a;
                    float denom = ndh * ndh * (a2 - 1.0) + 1.0;
                    float D = a2 / (3.14159265 * denom * denom);
                    float k = (rough + 1.0);
                    k = (k * k) * 0.125;
                    float gv = ndv / (ndv * (1.0 - k) + k);
                    float gl = ndl / (ndl * (1.0 - k) + k);
                    return D * gv * gl / max(4.0 * ndv, 0.08);
                }

                float pointSegDist(vec3 p, vec3 a, vec3 b, out float tSeg)
                {
                    vec3 ab = b - a;
                    float len2 = max(dot(ab, ab), 1e-6);
                    tSeg = clamp(dot(p - a, ab) / len2, 0.0, 1.0);
                    return length(p - (a + ab * tSeg));
                }

                void raySegClosest(
                    vec3 ro,
                    vec3 rd,
                    vec3 a,
                    vec3 b,
                    out float tRay,
                    out float tSeg,
                    out vec3 perp,
                    out float dist)
                {
                    vec3 u = b - a;
                    vec3 w = ro - a;
                    float aa = dot(u, u);
                    float ab = dot(u, rd);
                    float ac = dot(u, w);
                    float bc = dot(rd, w);
                    float denom = aa - ab * ab;
                    if (aa < 1e-7) tSeg = 0.0;
                    else if (denom < 1e-6) tSeg = clamp(ac / aa, 0.0, 1.0);
                    else tSeg = clamp((ac - ab * bc) / denom, 0.0, 1.0);
                    tRay = max(ab * tSeg - bc, 0.0);
                    vec3 pRay = ro + rd * tRay;
                    vec3 pSeg = a + u * tSeg;
                    perp = pRay - pSeg;
                    dist = length(perp);
                }

                void considerStrandSeg(
                    vec3 ro,
                    vec3 rd,
                    vec3 a,
                    vec3 b,
                    float rA,
                    float rB,
                    float beadPhase,
                    float beadAmp,
                    float pxWorldPerUnit,
                    float sceneRayT,
                    float foamBoost,
                    inout float bestScore,
                    inout float bestTRay,
                    inout float bestDist,
                    inout float bestEffR,
                    inout float bestRawR,
                    inout vec3 bestNormal,
                    inout float bestFoam)
                {
                    float tRay, tSeg, dist;
                    vec3 perp;
                    raySegClosest(ro, rd, a, b, tRay, tSeg, perp, dist);
                    if (tRay <= 0.25 || tRay > sceneRayT + 0.05) return;

                    float rawR = mix(rA, rB, tSeg);
                    if (beadAmp > 0.001)
                    {
                        float dBead = abs(tSeg - beadPhase);
                        rawR += beadAmp * exp(-(dBead * dBead) * 55.0);
                    }
                    float pxWorld = max(tRay * pxWorldPerUnit, 0.002);
                    float effR = max(rawR, pxWorld * 0.92);
                    float aa = max(pxWorld * 0.85, effR * 0.30);
                    if (dist > effR + aa) return;

                    float cov = 1.0 - smoothstep(effR - aa * 0.45, effR + aa * 0.55, dist);
                    if (cov <= 0.002) return;

                    float score = tRay - cov * 0.05;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTRay = tRay;
                        bestDist = dist;
                        bestEffR = effR;
                        bestRawR = rawR;
                        float uNorm = clamp(dist / max(effR, 1e-4), 0.0, 1.0);
                        vec3 radial = dist > 1e-5 ? (perp / dist) : vec3(0.0, 0.0, 1.0);
                        float dome = sqrt(max(0.04, 1.0 - uNorm * uNorm));
                        bestNormal = normalize(radial * uNorm + (-rd) * dome);
                        bestFoam = foamBoost;
                    }
                }

                void considerTeardrop(
                    vec3 ro,
                    vec3 rd,
                    vec3 center,
                    float radius,
                    float stretchY,
                    float pxWorldPerUnit,
                    float sceneRayT,
                    float foamBoost,
                    inout float bestScore,
                    inout float bestTRay,
                    inout float bestDist,
                    inout float bestEffR,
                    inout float bestRawR,
                    inout vec3 bestNormal,
                    inout float bestFoam)
                {
                    vec3 oc = ro - center;
                    float tRay = max(-dot(oc, rd), 0.0);
                    if (tRay <= 0.25 || tRay > sceneRayT + 0.05) return;

                    vec3 pRay = ro + rd * tRay;
                    vec3 d = pRay - center;
                    vec3 dScaled = vec3(d.x, d.y / max(stretchY, 0.6), d.z);
                    float dist = length(dScaled);

                    float pxWorld = max(tRay * pxWorldPerUnit, 0.002);
                    float effR = max(radius, pxWorld * 0.95);
                    float aa = max(pxWorld * 0.85, effR * 0.32);
                    if (dist > effR + aa) return;

                    float cov = 1.0 - smoothstep(effR - aa * 0.45, effR + aa * 0.55, dist);
                    if (cov <= 0.002) return;

                    float score = tRay - cov * 0.05;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTRay = tRay;
                        bestDist = dist;
                        bestEffR = effR;
                        bestRawR = radius;
                        float uNorm = clamp(dist / max(effR, 1e-4), 0.0, 1.0);
                        vec3 radial = dist > 1e-5 ? normalize(vec3(d.x, d.y / (stretchY * stretchY), d.z)) : vec3(0.0, 0.0, 1.0);
                        float dome = sqrt(max(0.05, 1.0 - uNorm * uNorm));
                        bestNormal = normalize(radial * uNorm + (-rd) * dome);
                        bestFoam = foamBoost;
                    }
                }

                void evalBridge(
                    vec3 ro,
                    vec3 rd,
                    vec3 a,
                    vec3 b,
                    vec3 sagDir,
                    float sagAmt,
                    float rEnd,
                    float rMid,
                    float beadPhase,
                    float beadAmp,
                    float pxWorldPerUnit,
                    float sceneRayT,
                    float foamBoost,
                    inout float bestScore,
                    inout float bestTRay,
                    inout float bestDist,
                    inout float bestEffR,
                    inout float bestRawR,
                    inout vec3 bestNormal,
                    inout float bestFoam)
                {
                    float span = length(b - a);
                    if (span < 0.05) return;
                    vec3 mid = 0.5 * (a + b) + sagDir * (sagAmt * span + 0.04);
                    considerStrandSeg(ro, rd, a, mid, rEnd, rMid, beadPhase * 2.0, beadAmp, pxWorldPerUnit, sceneRayT, foamBoost,
                        bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);
                    considerStrandSeg(ro, rd, mid, b, rMid, rEnd, (beadPhase - 0.5) * 2.0, beadAmp, pxWorldPerUnit, sceneRayT, foamBoost,
                        bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);
                }

                void evalHangingDrool(
                    vec3 ro,
                    vec3 rd,
                    vec3 anchor,
                    vec3 downDir,
                    float maxLen,
                    float baseR,
                    float phaseOffset,
                    float simTime,
                    float dripRate,
                    float groundY,
                    float pxWorldPerUnit,
                    float sceneRayT,
                    inout float bestScore,
                    inout float bestTRay,
                    inout float bestDist,
                    inout float bestEffR,
                    inout float bestRawR,
                    inout vec3 bestNormal,
                    inout float bestFoam)
                {
                    float cycle = fract(simTime * (0.28 * dripRate) + phaseOffset);
                    float pinchAt = 0.72;

                    float ropeFrac;
                    float bulbScale;
                    if (cycle < pinchAt)
                    {
                        float u = cycle / pinchAt;
                        ropeFrac = mix(0.32, 1.0, pow(u, 0.78));
                        bulbScale = 1.0 + 0.95 * smoothstep(0.30, 0.98, u);
                    }
                    else
                    {
                        float u = (cycle - pinchAt) / (1.0 - pinchAt);
                        ropeFrac = mix(0.62, 0.32, smoothstep(0.0, 1.0, u));
                        bulbScale = 1.15 - 0.25 * u;
                    }

                    float curLen = maxLen * ropeFrac;
                    vec3 midPt = anchor + downDir * (curLen * 0.52);
                    vec3 tipPt = anchor + downDir * curLen;

                    considerStrandSeg(ro, rd, anchor, midPt, baseR * 1.45, baseR * 0.85,
                        fract(simTime * 0.9 * dripRate + phaseOffset), baseR * 0.35,
                        pxWorldPerUnit, sceneRayT, 0.22,
                        bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                    considerStrandSeg(ro, rd, midPt, tipPt, baseR * 0.85, baseR * 0.52,
                        fract(simTime * 1.2 * dripRate + phaseOffset * 1.7), baseR * 0.30,
                        pxWorldPerUnit, sceneRayT, 0.14,
                        bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                    considerTeardrop(ro, rd, tipPt, baseR * 1.35 * bulbScale, 1.32,
                        pxWorldPerUnit, sceneRayT, 0.28,
                        bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                    float fallElapsed = (cycle >= pinchAt)
                        ? (cycle - pinchAt) / (0.28 * max(dripRate, 0.1))
                        : (cycle + (1.0 - pinchAt)) / (0.28 * max(dripRate, 0.1));

                    if (fallElapsed > 0.0 && fallElapsed < 1.25)
                    {
                        vec3 pinchOrigin = anchor + downDir * maxLen;
                        float dropDist = 2.0 * fallElapsed + 26.0 * fallElapsed * fallElapsed;
                        vec3 dropPos = pinchOrigin + vec3(0.0, -dropDist, 0.0) + vec3(downDir.x, 0.0, downDir.z) * (fallElapsed * 1.2);
                        if (dropPos.y > groundY + 0.08)
                        {
                            float dropR = baseR * 1.65 * (1.0 - smoothstep(0.90, 1.25, fallElapsed));
                            if (dropR > 0.005)
                            {
                                considerTeardrop(ro, rd, dropPos, dropR, 1.55,
                                    pxWorldPerUnit, sceneRayT, 0.18,
                                    bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);
                            }
                        }
                    }
                }

                void main()
                {
                    vec4 baseCol = texture(uImage, vUv);
                    int animalCount = int(uSalivaMeta.x + 0.5);
                    if (animalCount <= 0)
                    {
                        oColor = baseCol;
                        return;
                    }

                    int hitMask = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= animalCount) break;
                        vec4 box, upC, loC, upL, upR, loL, loR, chin, sway;
                        getAnimal(i, box, upC, loC, upL, upR, loL, loR, chin, sway);
                        if (vUv.x >= box.x && vUv.x <= box.z && vUv.y >= box.y && vUv.y <= box.w)
                        {
                            hitMask |= (1 << i);
                        }
                    }

                    if (hitMask == 0)
                    {
                        oColor = baseCol;
                        return;
                    }

                    float topDown = uCamRight.w;
                    float ndcX = vUv.x * 2.0 - 1.0;
                    float ndcY = (topDown > 0.5) ? (1.0 - vUv.y * 2.0) : (vUv.y * 2.0 - 1.0);
                    float tanX = uCamEye.w;
                    float tanY = uCamUp.w;

                    vec3 ro = uCamEye.xyz;
                    vec3 rd = normalize(uCamRight.xyz * (ndcX * tanX + uRayShift.x) + uCamUp.xyz * (ndcY * tanY + uRayShift.y) - uCamBack.xyz);
                    vec3 vDir = -rd;
                    float fwdCos = max(dot(rd, -uCamBack.xyz), 1e-4);

                    float d = texture(uDepth, vUv).r;
                    bool isSky = depthIsSky(d);
                    float viewZ = isSky ? 10000.0 : depthViewZ(d, uPlanes);
                    float sceneRayT = isSky ? 10000.0 : (viewZ / fwdCos);
                    vec3 worldP = ro + rd * sceneRayT;

                    float pxWorldPerUnit = (2.0 * tanY) / max(uViewport.y, 1.0);
                    float wetnessStrength = uSalivaMeta.z;
                    float glistenIntensity = uSalivaMeta.w;
                    float thickness = uSalivaShape.x;
                    float droolLenMult = uSalivaShape.y;
                    float dripRate = uSalivaShape.z;
                    float refrStrength = uSalivaShape.w;
                    float frothyOpacity = uSalivaLook.x;
                    float simTime = uSalivaLook.z;
                    float sunStrength = uSalivaLook.w;

                    int lightCount = int(uSalivaMeta.y + 0.5);
                    vec3 sunDir = normalize(uSunDir.xyz);
                    float daylight = uSunDir.w;
                    vec3 sunCol = uSunCol.rgb;
                    float skyAmb = uSunCol.w;

                    float wetMask = 0.0;
                    float wetRipple = 0.0;
                    float wetFade = 1.0;

                    float bestScore = 1e9;
                    float bestTRay = 1e9;
                    float bestDist = 1e9;
                    float bestEffR = 0.01;
                    float bestRawR = 0.01;
                    vec3 bestNormal = vec3(0.0, 1.0, 0.0);
                    float bestFoam = 0.2;
                    float bestFade = 1.0;

                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= animalCount) break;
                        if ((hitMask & (1 << i)) == 0) continue;

                        vec4 box, upC, loC, upL, upR, loL, loR, chin, sway;
                        getAnimal(i, box, upC, loC, upL, upR, loL, loR, chin, sway);

                        float dScale = max(upC.w, 0.20);
                        float seed = loC.w;
                        float jawGap = upL.w;
                        float activity = upR.w;
                        float groundY = loL.w;
                        float fade = loR.w;
                        float bridgeMaxGap = max(chin.w, 0.8);
                        float wetMod = sway.w;

                        if (!isSky && wetnessStrength > 0.01)
                        {
                            vec3 mouthMid = 0.5 * (upC.xyz + loC.xyz);
                            if (length(worldP - mouthMid) < 4.8 * dScale)
                            {
                                float tDummy;
                                float dUpL = pointSegDist(worldP, upL.xyz, upC.xyz, tDummy);
                                float dUpR = pointSegDist(worldP, upC.xyz, upR.xyz, tDummy);
                                float dLoL = pointSegDist(worldP, loL.xyz, loC.xyz, tDummy);
                                float dLoR = pointSegDist(worldP, loC.xyz, loR.xyz, tDummy);
                                float dChin = pointSegDist(worldP, loC.xyz, chin.xyz, tDummy);
                                float dDripL = pointSegDist(worldP, loL.xyz, mix(loL.xyz, chin.xyz, 0.55) - vec3(0.0, 0.65 * dScale, 0.0), tDummy);
                                float dDripR = pointSegDist(worldP, loR.xyz, mix(loR.xyz, chin.xyz, 0.55) - vec3(0.0, 0.65 * dScale, 0.0), tDummy);
                                vec3 tongueBack = mouthMid - normalize(vec3(upC.x - 0.5 * (upL.x + upR.x), 0.0, upC.z - 0.5 * (upL.z + upR.z)) + vec3(0.0, 0.0, 1e-4)) * (1.25 * dScale);
                                float dTongue = pointSegDist(worldP, loC.xyz, tongueBack, tDummy);

                                float lipDist = min(min(dUpL, dUpR), min(dLoL, dLoR));
                                float wLip = 1.0 - smoothstep(0.20 * dScale, 1.05 * dScale, lipDist);
                                float wTongue = (1.0 - smoothstep(0.35 * dScale, 1.55 * dScale, dTongue)) * 0.95;
                                float wChin = (1.0 - smoothstep(0.18 * dScale, 0.92 * dScale, min(dChin, min(dDripL, dDripR)))) * 0.88;

                                float ripple = sin((worldP.y * 13.0 + simTime * 4.5 * dripRate) + (worldP.x + worldP.z) * 8.0 + seed * 6.283);
                                float microWet = 0.80 + 0.20 * ripple;
                                float localWet = clamp(max(max(wLip, wTongue), wChin) * microWet * wetnessStrength * wetMod * fade, 0.0, 1.0);
                                if (localWet > wetMask)
                                {
                                    wetMask = localWet;
                                    wetRipple = ripple;
                                    wetFade = fade;
                                }
                            }
                        }

                        vec3 sagDir = normalize(vec3(sway.x, -1.0, sway.z));
                        float bridgeFade = fade * (1.0 - smoothstep(bridgeMaxGap * 0.54, bridgeMaxGap, jawGap));
                        if (bridgeFade > 0.02)
                        {
                            float rEnd = 0.068 * dScale * thickness;
                            float rMid = rEnd * mix(0.42, 0.20, clamp(jawGap / max(bridgeMaxGap, 0.1), 0.0, 1.0));
                            float prevBestScore = bestScore;

                            vec3 cornerUpL = mix(upL.xyz, upC.xyz, 0.10);
                            vec3 cornerLoL = mix(loL.xyz, loC.xyz, 0.14);
                            vec3 cornerUpR = mix(upR.xyz, upC.xyz, 0.12);
                            vec3 cornerLoR = mix(loR.xyz, loC.xyz, 0.08);

                            evalBridge(ro, rd, cornerUpL, cornerLoL, sagDir, 0.22, rEnd * 1.15, rMid * 0.95,
                                fract(simTime * 0.58 * dripRate + seed * 1.13), rMid * 0.70,
                                pxWorldPerUnit, sceneRayT, 0.25,
                                bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                            float lifeL = 0.55 + 0.45 * sin(simTime * 0.42 * dripRate + seed * 2.1);
                            if (lifeL > 0.22)
                            {
                                evalBridge(ro, rd, mix(upL.xyz, upC.xyz, 0.42), mix(loL.xyz, loC.xyz, 0.52), sagDir, 0.15, rEnd * 0.68 * lifeL, rMid * 0.64 * lifeL,
                                    fract(simTime * 0.85 * dripRate + seed * 2.41 + 0.35), rMid * 0.52,
                                    pxWorldPerUnit, sceneRayT, 0.18,
                                    bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);
                            }

                            float lifeR = 0.55 + 0.45 * sin(simTime * 0.37 * dripRate + seed * 3.7 + 1.9);
                            if (lifeR > 0.22)
                            {
                                evalBridge(ro, rd, mix(upR.xyz, upC.xyz, 0.62), mix(loR.xyz, loC.xyz, 0.46), sagDir, 0.18, rEnd * 0.62 * lifeR, rMid * 0.58 * lifeR,
                                    fract(simTime * 0.72 * dripRate + seed * 3.17 + 0.68), rMid * 0.48,
                                    pxWorldPerUnit, sceneRayT, 0.18,
                                    bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);
                            }

                            evalBridge(ro, rd, cornerUpR, cornerLoR, sagDir, 0.20, rEnd * 1.05, rMid * 0.90,
                                fract(simTime * 0.64 * dripRate + seed * 4.29 + 0.19), rMid * 0.65,
                                pxWorldPerUnit, sceneRayT, 0.24,
                                bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                            if (bestScore < prevBestScore) bestFade = bridgeFade;
                        }

                        float ropeBaseR = 0.068 * dScale * thickness;
                        float lenBoost = 1.0 + 0.25 * clamp(activity, 0.0, 1.0);
                        float prevScore = bestScore;

                        vec3 jowlOutL = normalize(loL.xyz - loC.xyz + vec3(1e-4, 0.0, 0.0)) * (0.28 * dScale);
                        vec3 jowlOutR = normalize(loR.xyz - loC.xyz + vec3(-1e-4, 0.0, 0.0)) * (0.28 * dScale);
                        vec3 jowlRootL = mix(loL.xyz, chin.xyz, 0.25) + jowlOutL + vec3(0.0, -0.08 * dScale, 0.0);
                        vec3 jowlRootR = mix(loR.xyz, chin.xyz, 0.25) + jowlOutR + vec3(0.0, -0.08 * dScale, 0.0);

                        evalHangingDrool(ro, rd, chin.xyz, sagDir,
                            2.55 * dScale * droolLenMult * lenBoost, ropeBaseR * 1.12,
                            seed * 1.31 + 0.07, simTime, dripRate, groundY,
                            pxWorldPerUnit, sceneRayT,
                            bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                        evalHangingDrool(ro, rd, jowlRootL, sagDir,
                            2.05 * dScale * droolLenMult * lenBoost, ropeBaseR * 0.88,
                            seed * 2.71 + 0.41, simTime, dripRate, groundY,
                            pxWorldPerUnit, sceneRayT,
                            bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                        evalHangingDrool(ro, rd, jowlRootR, sagDir,
                            1.95 * dScale * droolLenMult * lenBoost, ropeBaseR * 0.84,
                            seed * 3.53 + 0.76, simTime, dripRate, groundY,
                            pxWorldPerUnit, sceneRayT,
                            bestScore, bestTRay, bestDist, bestEffR, bestRawR, bestNormal, bestFoam);

                        if (bestScore < prevScore) bestFade = fade;
                    }

                    vec3 result = baseCol.rgb;

                    if (wetMask > 0.01 && !isSky)
                    {
                        vec3 surfN = meitouNormal(vUv);
                        if (dot(surfN, surfN) > 0.04)
                        {
                            vec3 n = normalize(surfN + vec3(wetRipple * 0.055, 0.03, -wetRipple * 0.055));
                            float luma = dot(result, vec3(0.2126, 0.7152, 0.0722));
                            float shadeGate = smoothstep(0.006, 0.055, luma);

                            result *= mix(1.0, 0.74, wetMask * 0.68);

                            float fres = 0.036 + 0.964 * pow(1.0 - clamp(dot(n, vDir), 0.0, 1.0), 3.8);
                            vec3 wetSpec = vec3(0.0);

                            if (sunStrength > 0.01)
                            {
                                float sharpWet = ggxSpec(n, sunDir, vDir, 0.048) * 1.15;
                                float coatWet = ggxSpec(n, sunDir, vDir, 0.19) * 0.35;
                                wetSpec += sunCol * ((sharpWet + coatWet) * (0.28 + 0.72 * fres) * sunStrength * mix(0.32, 1.0, shadeGate) * 1.15);
                            }

                            vec3 skyCol = mix(vec3(0.12, 0.14, 0.16), vec3(0.55, 0.68, 0.84), n.y * 0.5 + 0.5);
                            wetSpec += skyCol * (fres * skyAmb * 0.95);

                            for (int li = 0; li < 6; li++)
                            {
                                if (li >= lightCount) break;
                                vec4 lPos, lCol;
                                getLight(li, lPos, lCol);
                                vec3 toL = lPos.xyz - worldP;
                                float dL = length(toL);
                                if (dL > 0.3 && dL < lPos.w)
                                {
                                    float att = 1.0 - dL / lPos.w;
                                    att *= att;
                                    vec3 lDir = toL / dL;
                                    float sL = ggxSpec(n, lDir, vDir, 0.060) + ggxSpec(n, lDir, vDir, 0.22) * 0.25;
                                    wetSpec += lCol.rgb * (lCol.w * att * sL * (0.35 + 0.65 * fres) * 1.8);
                                }
                            }

                            result += min(wetSpec * wetMask * wetFade * glistenIntensity, vec3(2.8));
                        }
                    }

                    if (bestScore < 1e8)
                    {
                        float pxWorld = max(bestTRay * pxWorldPerUnit, 0.002);
                        float aa = max(pxWorld * 0.85, bestEffR * 0.30);
                        float cov = 1.0 - smoothstep(bestEffR - aa * 0.45, bestEffR + aa * 0.55, bestDist);
                        float energyScale = clamp(bestRawR / max(bestEffR, 1e-4), 0.36, 1.0);
                        cov *= bestFade;

                        if (cov > 0.002)
                        {
                            vec3 n = normalize(bestNormal);
                            float ndv = clamp(dot(n, vDir), 0.0, 1.0);
                            float fres = 0.035 + 0.965 * pow(1.0 - ndv, 4.4);

                            float ySign = (topDown > 0.5) ? -1.0 : 1.0;
                            vec2 projN = vec2(dot(n, uCamRight.xyz), dot(n, uCamUp.xyz) * ySign);
                            float refrScale = (0.0042 + 0.011 * (1.0 - ndv)) * refrStrength / max(bestTRay * 0.055, 0.55);
                            refrScale = clamp(refrScale, 0.0, 0.018);

                            vec2 uvR = clamp(vUv + projN * (refrScale * 1.12), vec2(0.001), vec2(0.999));
                            vec2 uvG = clamp(vUv + projN * refrScale, vec2(0.001), vec2(0.999));
                            vec2 uvB = clamp(vUv + projN * (refrScale * 0.88), vec2(0.001), vec2(0.999));
                            vec3 refrBg = vec3(
                                texture(uImage, uvR).r,
                                texture(uImage, uvG).g,
                                texture(uImage, uvB).b);

                            vec3 strandPos = ro + rd * bestTRay;
                            float backScatter = sunStrength > 0.01 ? pow(max(dot(rd, sunDir), 0.0), 4.0) * sunStrength : 0.0;
                            vec3 salivaBody = mix(vec3(0.45, 0.49, 0.48), sunCol * 0.90 + vec3(0.32), max(daylight * 0.68, 0.18));
                            salivaBody += sunCol * (backScatter * 0.55);
                            float bodyMix = clamp(frothyOpacity * (0.42 + bestFoam) * (0.50 + 0.50 * (1.0 - ndv)), 0.0, 0.62);
                            vec3 liquidCol = mix(refrBg, salivaBody, bodyMix);

                            vec3 reflDir = reflect(rd, n);
                            vec3 skyRefl = mix(vec3(0.16, 0.18, 0.20), vec3(0.62, 0.78, 0.96), clamp(reflDir.y * 0.5 + 0.5, 0.0, 1.0));
                            liquidCol = mix(liquidCol, skyRefl * max(skyAmb, 0.24), fres * 0.78);

                            vec3 glint = vec3(0.0);
                            if (sunStrength > 0.01)
                            {
                                float sharpSpec = ggxSpec(n, sunDir, vDir, 0.048);
                                float broadSpec = ggxSpec(n, sunDir, vDir, 0.20) * 0.28;
                                glint += sunCol * ((sharpSpec + broadSpec) * (0.38 + 0.62 * fres) * sunStrength * 1.15);
                            }

                            for (int li = 0; li < 6; li++)
                            {
                                if (li >= lightCount) break;
                                vec4 lPos, lCol;
                                getLight(li, lPos, lCol);
                                vec3 toL = lPos.xyz - strandPos;
                                float dL = length(toL);
                                if (dL > 0.3 && dL < lPos.w)
                                {
                                    float att = 1.0 - dL / lPos.w;
                                    att *= att;
                                    vec3 lDir = toL / dL;
                                    float sL = ggxSpec(n, lDir, vDir, 0.065) + ggxSpec(n, lDir, vDir, 0.24) * 0.22;
                                    glint += lCol.rgb * (lCol.w * att * sL * (0.40 + 0.60 * fres) * 1.45);
                                }
                            }

                            liquidCol += min(glint * glistenIntensity * energyScale, vec3(3.2));
                            result = mix(result, liquidCol, cov);
                        }
                    }

                    oColor = vec4(min(result, vec3(4.0)), baseCol.a);
                }
                """);

            return sb.ToString();
        }
    }
}

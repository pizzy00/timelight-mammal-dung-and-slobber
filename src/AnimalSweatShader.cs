// TimeLight Animal Dung and Slobber: PostStage.Scene HDR GLSL shader for multi-mammal
// muscle and body sweat (wet hide/coat darkening, muscle-belly glisten, and trickling sweat beads).
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    internal static class AnimalSweatShader
    {
        public const int MaxAnimals = 8;
        public const int MaxLights = 6;

        public static readonly string Fragment = BuildFragment();

        private static string BuildFragment()
        {
            var sb = new StringBuilder(14336);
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

                uniform vec4 uSweatMeta;   // x = animalCount, y = lightCount, z = sweatIntensity, w = sweatGlisten
                uniform vec4 uSweatLook;   // x = sweatBeads, y = sweatDarkening, z = simTime, w = sunStrength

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
                sb.Append($"uniform vec4 uSBox{i};\n");
                sb.Append($"uniform vec4 uSNeck{i};\n");   // xyz, w = bodyScale
                sb.Append($"uniform vec4 uSSpine{i};\n");  // xyz, w = exertion
                sb.Append($"uniform vec4 uSPelvis{i};\n"); // xyz, w = seed
                sb.Append($"uniform vec4 uSLSh{i};\n");    // xyz, w = groundY
                sb.Append($"uniform vec4 uSRSh{i};\n");    // xyz, w = fadeWeight
                sb.Append($"uniform vec4 uSLTh{i};\n");    // xyz, w = hasBackpack
                sb.Append($"uniform vec4 uSRTh{i};\n");    // xyz, w = warmHideGate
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

                void getAnimalBody(
                    int idx,
                    out vec4 box,
                    out vec4 neck,
                    out vec4 spine,
                    out vec4 pelvis,
                    out vec4 lSh,
                    out vec4 rSh,
                    out vec4 lTh,
                    out vec4 rTh)
                {
                    if (idx < 4)
                    {
                        if (idx == 0) { box = uSBox0; neck = uSNeck0; spine = uSSpine0; pelvis = uSPelvis0; lSh = uSLSh0; rSh = uSRSh0; lTh = uSLTh0; rTh = uSRTh0; }
                        else if (idx == 1) { box = uSBox1; neck = uSNeck1; spine = uSSpine1; pelvis = uSPelvis1; lSh = uSLSh1; rSh = uSRSh1; lTh = uSLTh1; rTh = uSRTh1; }
                        else if (idx == 2) { box = uSBox2; neck = uSNeck2; spine = uSSpine2; pelvis = uSPelvis2; lSh = uSLSh2; rSh = uSRSh2; lTh = uSLTh2; rTh = uSRTh2; }
                        else { box = uSBox3; neck = uSNeck3; spine = uSSpine3; pelvis = uSPelvis3; lSh = uSLSh3; rSh = uSRSh3; lTh = uSLTh3; rTh = uSRTh3; }
                    }
                    else
                    {
                        if (idx == 4) { box = uSBox4; neck = uSNeck4; spine = uSSpine4; pelvis = uSPelvis4; lSh = uSLSh4; rSh = uSRSh4; lTh = uSLTh4; rTh = uSRTh4; }
                        else if (idx == 5) { box = uSBox5; neck = uSNeck5; spine = uSSpine5; pelvis = uSPelvis5; lSh = uSLSh5; rSh = uSRSh5; lTh = uSLTh5; rTh = uSRTh5; }
                        else if (idx == 6) { box = uSBox6; neck = uSNeck6; spine = uSSpine6; pelvis = uSPelvis6; lSh = uSLSh6; rSh = uSRSh6; lTh = uSLTh6; rTh = uSRTh6; }
                        else { box = uSBox7; neck = uSNeck7; spine = uSSpine7; pelvis = uSPelvis7; lSh = uSLSh7; rSh = uSRSh7; lTh = uSLTh7; rTh = uSRTh7; }
                    }
                }

                float ggxSpec(vec3 n, vec3 l, vec3 v, float rough)
                {
                    float ndl = max(dot(n, l), 0.0);
                    float ndv = max(dot(n, v), 0.02);
                    if (ndl <= 0.0) return 0.0;
                    vec3 h = normalize(l + v);
                    float ndh = max(dot(n, h), 0.0);
                    float a = max(rough * rough, 0.0018);
                    float a2 = a * a;
                    float denom = ndh * ndh * (a2 - 1.0) + 1.0;
                    float D = a2 / (3.14159265 * denom * denom);
                    float k = (rough + 1.0);
                    k = (k * k) * 0.125;
                    float gv = ndv / (ndv * (1.0 - k) + k);
                    float gl = ndl / (ndl * (1.0 - k) + k);
                    return D * gv * gl / max(4.0 * ndv, 0.08);
                }

                float pointSegDist(vec3 p, vec3 a, vec3 b)
                {
                    vec3 ab = b - a;
                    float len2 = max(dot(ab, ab), 1e-6);
                    float t = clamp(dot(p - a, ab) / len2, 0.0, 1.0);
                    return length(p - (a + ab * t));
                }

                float organicHeatNoise(vec3 p, float seed)
                {
                    float n1 = sin(p.x * 0.95 + seed * 3.1) * cos(p.y * 1.15 - p.z * 0.85);
                    float n2 = sin(p.z * 1.85 - p.y * 1.45 + seed * 5.7) * cos(p.x * 1.65 + p.y * 0.75);
                    float n3 = sin((p.x + p.z) * 3.10 + p.y * 2.20 - seed * 2.3);
                    return clamp(0.54 + 0.24 * n1 + 0.14 * n2 + 0.08 * n3, 0.0, 1.0);
                }

                void main()
                {
                    vec4 baseCol = texture(uImage, vUv);
                    int animalCount = int(uSweatMeta.x + 0.5);
                    float sweatIntensity = uSweatMeta.z;
                    if (animalCount <= 0 || sweatIntensity <= 0.01)
                    {
                        oColor = baseCol;
                        return;
                    }

                    int hitMask = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= animalCount) break;
                        vec4 box, neck, spine, pelvis, lSh, rSh, lTh, rTh;
                        getAnimalBody(i, box, neck, spine, pelvis, lSh, rSh, lTh, rTh);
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

                    float d = texture(uDepth, vUv).r;
                    if (depthIsSky(d))
                    {
                        oColor = baseCol;
                        return;
                    }

                    vec3 surfN = meitouNormal(vUv);
                    if (dot(surfN, surfN) < 0.04)
                    {
                        oColor = baseCol;
                        return;
                    }
                    surfN = normalize(surfN);

                    float muscleRelief = clamp(length(fwidth(surfN)) * 2.1, 0.0, 1.0);

                    float topDown = uCamRight.w;
                    float ndcX = vUv.x * 2.0 - 1.0;
                    float ndcY = (topDown > 0.5) ? (1.0 - vUv.y * 2.0) : (vUv.y * 2.0 - 1.0);
                    float tanX = uCamEye.w;
                    float tanY = uCamUp.w;

                    vec3 ro = uCamEye.xyz;
                    vec3 rd = normalize(uCamRight.xyz * (ndcX * tanX + uRayShift.x) + uCamUp.xyz * (ndcY * tanY + uRayShift.y) - uCamBack.xyz);
                    vec3 vDir = -rd;
                    float fwdCos = max(dot(rd, -uCamBack.xyz), 1e-4);
                    float viewZ = depthViewZ(d, uPlanes);
                    float sceneRayT = viewZ / fwdCos;
                    vec3 worldP = ro + rd * sceneRayT;

                    float glistenIntensity = uSweatMeta.w;
                    float sweatBeadsAmt = uSweatLook.x;
                    float sweatDarkAmt = uSweatLook.y;
                    float simTime = uSweatLook.z;
                    float sunStrength = uSweatLook.w;

                    float luma = dot(baseCol.rgb, vec3(0.2126, 0.7152, 0.0722));
                    float baseLumaGate = smoothstep(0.005, 0.038, luma);
                    float warmRatio = smoothstep(0.78, 1.02, baseCol.r / max(baseCol.b, 0.015));

                    float bestSweat = 0.0;
                    float bestBead = 0.0;
                    vec3 bestBeadSlope = vec3(0.0);

                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= animalCount) break;
                        if ((hitMask & (1 << i)) == 0) continue;

                        vec4 box, neck, spine, pelvis, lSh, rSh, lTh, rTh;
                        getAnimalBody(i, box, neck, spine, pelvis, lSh, rSh, lTh, rTh);

                        float bScale = max(neck.w, 0.20);
                        float exertion = clamp(spine.w, 0.2, 1.5);
                        float seed = pelvis.w;
                        float groundY = lSh.w;
                        float fade = rSh.w;
                        float hasBackpack = lTh.w;
                        float warmGateStrength = rTh.w;

                        float heightGate = smoothstep(groundY + 3.2 * bScale, groundY + 6.4 * bScale, worldP.y);
                        if (heightGate <= 0.01) continue;

                        float dNeck = pointSegDist(worldP, neck.xyz, spine.xyz);
                        float dTorso = pointSegDist(worldP, spine.xyz + vec3(0.0, 0.6 * bScale, 0.0), pelvis.xyz + vec3(0.0, 1.4 * bScale, 0.0));
                        float dLSh = pointSegDist(worldP, lSh.xyz, lSh.xyz - vec3(0.0, 4.4 * bScale, 0.0));
                        float dRSh = pointSegDist(worldP, rSh.xyz, rSh.xyz - vec3(0.0, 4.4 * bScale, 0.0));
                        float dLTh = pointSegDist(worldP, lTh.xyz, lTh.xyz - vec3(0.0, 4.0 * bScale, 0.0));
                        float dRTh = pointSegDist(worldP, rTh.xyz, rTh.xyz - vec3(0.0, 4.0 * bScale, 0.0));

                        float wNeck = 1.0 - smoothstep(2.9 * bScale, 4.3 * bScale, dNeck);
                        float wTorso = (1.0 - smoothstep(4.2 * bScale, 6.2 * bScale, dTorso)) * 0.78;
                        float wShoulder = (1.0 - smoothstep(3.1 * bScale, 4.7 * bScale, min(dLSh, dRSh))) * 1.12;
                        float wThigh = (1.0 - smoothstep(3.4 * bScale, 5.1 * bScale, min(dLTh, dRTh))) * 0.88;

                        float bodyZone = clamp(max(max(wNeck, wTorso), max(wShoulder, wThigh)), 0.0, 1.0);
                        if (bodyZone <= 0.01) continue;

                        if (hasBackpack > 0.5)
                        {
                            float backMask = smoothstep(0.45, 0.78, surfN.y) * smoothstep(spine.y - 1.5 * bScale, spine.y + 3.0 * bScale, worldP.y);
                            bodyZone *= (1.0 - backMask * 0.88);
                        }

                        vec3 bodyFwd = neck.xyz - pelvis.xyz;
                        bodyFwd.y = 0.0;
                        float fwdLen = length(bodyFwd);
                        bodyFwd = fwdLen > 1e-4 ? (bodyFwd / fwdLen) : vec3(0.0, 0.0, 1.0);
                        vec3 bodyRight = cross(bodyFwd, vec3(0.0, 1.0, 0.0));
                        vec3 rel = (worldP - spine.xyz) / bScale;
                        vec3 localP = vec3(dot(rel, bodyFwd), rel.y, dot(rel, bodyRight));

                        float heatPatch = organicHeatNoise(localP, seed);
                        float sideWeight = 0.68 + 0.32 * (1.0 - max(surfN.y, 0.0));
                        float speciesVis = baseLumaGate * mix(1.0, warmRatio, warmGateStrength);
                        float zoneMask = bodyZone * heightGate * mix(0.45, 1.0, heatPatch) * sideWeight * exertion * fade * speciesVis;

                        float beadMask = 0.0;
                        vec3 beadSlope = vec3(0.0);
                        if (sweatBeadsAmt > 0.01 && zoneMask > 0.08)
                        {
                            float colPhase = localP.x * 3.4 + localP.z * 3.4 + seed * 4.1;
                            float colWave = sin(colPhase) * cos(localP.x * 5.2 - localP.z * 4.7);
                            float rivuletCol = smoothstep(0.42, 0.88, colWave);

                            float dripFlow = localP.y * 2.6 + simTime * 1.15 * exertion + sin(colPhase) * 2.1;
                            float dropPulse = pow(0.5 + 0.5 * sin(dripFlow), 4.0);
                            beadMask = rivuletCol * dropPulse * zoneMask;

                            float dCol = cos(colPhase) * 0.28;
                            float dDrop = cos(dripFlow) * 0.36 * dropPulse;
                            beadSlope = (bodyFwd * dCol + bodyRight * dCol + vec3(0.0, -dDrop, 0.0)) * rivuletCol;
                        }

                        float totalWet = clamp(zoneMask * sweatIntensity, 0.0, 1.0);
                        if (totalWet > bestSweat)
                        {
                            bestSweat = totalWet;
                            bestBead = clamp(beadMask * sweatBeadsAmt, 0.0, 1.0);
                            bestBeadSlope = beadSlope;
                        }
                    }

                    if (bestSweat <= 0.01)
                    {
                        oColor = baseCol;
                        return;
                    }

                    float sweat = bestSweat;
                    vec3 result = baseCol.rgb;

                    float darkenFactor = clamp(sweat * (0.20 + 0.10 * muscleRelief) * sweatDarkAmt, 0.0, 0.34);
                    result *= (1.0 - darkenFactor);

                    vec3 n = normalize(surfN + bestBeadSlope * (0.09 * sweatBeadsAmt));
                    float ndv = clamp(dot(n, vDir), 0.0, 1.0);
                    float fres = 0.032 + 0.968 * pow(1.0 - ndv, 4.0);

                    vec3 sunDir = normalize(uSunDir.xyz);
                    vec3 sunCol = uSunCol.rgb;
                    float skyAmb = uSunCol.w;
                    float shadeGate = smoothstep(0.010, 0.070, luma);

                    vec3 spec = vec3(0.0);
                    if (sunStrength > 0.01)
                    {
                        float muscleSharp = ggxSpec(n, sunDir, vDir, 0.115) * (0.85 + 0.45 * muscleRelief);
                        float beadSparkle = ggxSpec(n, sunDir, vDir, 0.082) * bestBead * 0.95;
                        float dampCoat = ggxSpec(n, sunDir, vDir, 0.27) * 0.30;
                        spec += sunCol * ((muscleSharp + beadSparkle + dampCoat) * (0.28 + 0.72 * fres) * sunStrength * mix(0.24, 1.0, shadeGate) * 0.85);
                    }

                    vec3 skyCol = mix(vec3(0.11, 0.13, 0.15), vec3(0.50, 0.63, 0.80), clamp(n.y * 0.5 + 0.5, 0.0, 1.0));
                    spec += skyCol * (fres * skyAmb * (0.64 + 0.28 * bestBead));

                    int lightCount = int(uSweatMeta.y + 0.5);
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
                            float sL = ggxSpec(n, lDir, vDir, 0.105) + ggxSpec(n, lDir, vDir, 0.25) * 0.28 + ggxSpec(n, lDir, vDir, 0.075) * bestBead * 0.85;
                            spec += lCol.rgb * (lCol.w * att * sL * (0.30 + 0.70 * fres) * 1.40);
                        }
                    }

                    result += min(spec * sweat * glistenIntensity, vec3(2.4));
                    oColor = vec4(min(result, vec3(3.2)), baseCol.a);
                }
                """);

            return sb.ToString();
        }
    }
}

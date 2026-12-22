// TimeLight Animal Dung and Slobber: PostStage.Scene HDR GLSL shader for species-shaped
// dung piles (horse boluses, cow patty, canine logs, goat pellets, ape mound) with diet-driven
// multi-color palettes, sequential falling boluses, rising steam, and desert flies.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    internal static class AnimalDungShader
    {
        public const int MaxPiles = 8;
        public const int MaxLights = 6;

        public static readonly string Fragment = BuildFragment();

        private static string BuildFragment()
        {
            var sb = new StringBuilder(20480);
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

                uniform vec4 uDungMeta;    // x = pileCount, y = lightCount, z = steamEnabled (0/1), w = sunStrength
                uniform vec4 uDungTime;    // x = simTime, y = fliesEnabled (0/1), z = 0, w = 0

                uniform vec4 uSunDir;      // xyz toward sun, w = daylight [0..1]
                uniform vec4 uSunCol;      // rgb sun color, w = skyAmbient
                """);
            sb.Append('\n');

            for (int i = 0; i < MaxLights; i++)
            {
                sb.Append($"uniform vec4 uLightPos{i};\n");
                sb.Append($"uniform vec4 uLightCol{i};\n");
            }

            for (int i = 0; i < MaxPiles; i++)
            {
                sb.Append($"uniform vec4 uDBox{i};\n");
                sb.Append($"uniform vec4 uDPos{i};\n");
                sb.Append($"uniform vec4 uDDrop{i};\n");
                sb.Append($"uniform vec4 uDState{i};\n");
                sb.Append($"uniform vec4 uDDir{i};\n");
                sb.Append($"uniform vec4 uDColA{i};\n"); // rgb = baseLinear, w = dungStyle [0..4]
                sb.Append($"uniform vec4 uDColB{i};\n"); // rgb = fleckLinear, w = steamTintMix
            }

            sb.Append(PostPass.DepthGlsl).Append('\n');
            AnimalVrSurface.AppendNormals(sb, false);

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

                void getPile(
                    int idx,
                    out vec4 box,
                    out vec4 pos,
                    out vec4 drop,
                    out vec4 state,
                    out vec4 dir,
                    out vec4 colA,
                    out vec4 colB)
                {
                    if (idx < 4)
                    {
                        if (idx == 0) { box = uDBox0; pos = uDPos0; drop = uDDrop0; state = uDState0; dir = uDDir0; colA = uDColA0; colB = uDColB0; }
                        else if (idx == 1) { box = uDBox1; pos = uDPos1; drop = uDDrop1; state = uDState1; dir = uDDir1; colA = uDColA1; colB = uDColB1; }
                        else if (idx == 2) { box = uDBox2; pos = uDPos2; drop = uDDrop2; state = uDState2; dir = uDDir2; colA = uDColA2; colB = uDColB2; }
                        else { box = uDBox3; pos = uDPos3; drop = uDDrop3; state = uDState3; dir = uDDir3; colA = uDColA3; colB = uDColB3; }
                    }
                    else
                    {
                        if (idx == 4) { box = uDBox4; pos = uDPos4; drop = uDDrop4; state = uDState4; dir = uDDir4; colA = uDColA4; colB = uDColB4; }
                        else if (idx == 5) { box = uDBox5; pos = uDPos5; drop = uDDrop5; state = uDState5; dir = uDDir5; colA = uDColA5; colB = uDColB5; }
                        else if (idx == 6) { box = uDBox6; pos = uDPos6; drop = uDDrop6; state = uDState6; dir = uDDir6; colA = uDColA6; colB = uDColB6; }
                        else { box = uDBox7; pos = uDPos7; drop = uDDrop7; state = uDState7; dir = uDDir7; colA = uDColA7; colB = uDColB7; }
                    }
                }

                float smin(float a, float b, float k)
                {
                    float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);
                    return mix(b, a, h) - k * h * (1.0 - h);
                }

                float sdEllipsoid(vec3 p, vec3 r)
                {
                    r = max(r, vec3(1e-3));
                    float k0 = length(p / r);
                    float k1 = length(p / (r * r));
                    return k0 * (k0 - 1.0) / max(k1, 1e-4);
                }

                float sdCapsule(vec3 p, vec3 a, vec3 b, float r)
                {
                    vec3 pa = p - a;
                    vec3 ba = b - a;
                    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-5), 0.0, 1.0);
                    return length(pa - ba * h) - r;
                }

                vec2 rot2(vec2 v, float a)
                {
                    float c = cos(a);
                    float s = sin(a);
                    return vec2(c * v.x - s * v.y, s * v.x + c * v.y);
                }

                float sdClod(vec3 p, vec3 center, vec3 rad, float yaw)
                {
                    vec3 q = p - center;
                    q.xz = rot2(q.xz, yaw);
                    return sdEllipsoid(q, rad);
                }

                float moundSDF(vec3 p, float landedFrac, float seed, int style)
                {
                    float s1 = smoothstep(0.02, 0.28, landedFrac);
                    float s2 = smoothstep(0.22, 0.58, landedFrac);
                    float s3 = smoothstep(0.48, 0.86, landedFrac);
                    float s4 = smoothstep(0.70, 1.00, landedFrac);
                    float d = 1e4;

                    if (style == 1)
                    {
                        // Bull CowPatty: broad, flatter layered cow-pie rings with sunken center dimple & splash clods.
                        if (s1 > 0.01)
                        {
                            float dRim = sdClod(p, vec3(0.0, 0.14, 0.0) * s1, vec3(2.35, 0.42, 2.20) * s1, 0.4 + seed);
                            float dSplash1 = sdClod(p, vec3(2.45, 0.10, 0.65) * s1, vec3(0.62, 0.24, 0.52) * s1, 0.9 + seed);
                            float dSplash2 = sdClod(p, vec3(-2.30, 0.08, -0.78) * s1, vec3(0.56, 0.22, 0.48) * s1, -0.5 + seed);
                            d = smin(dRim, smin(dSplash1, dSplash2, 0.22), 0.26);
                        }
                        if (s2 > 0.01)
                        {
                            float dRing1 = sdClod(p, vec3(0.18, 0.36, -0.14) * s2, vec3(1.55, 0.38, 1.48) * s2, -0.8 + seed);
                            d = smin(d, dRing1, 0.28);
                        }
                        if (s3 > 0.01)
                        {
                            float dRing2 = sdClod(p, vec3(-0.14, 0.62, 0.12) * s3, vec3(0.95, 0.34, 0.92) * s3, 1.3 + seed);
                            d = smin(d, dRing2, 0.22);
                        }
                        if (s4 > 0.01)
                        {
                            float dSpiral = sdClod(p, vec3(0.16, 0.84, -0.08) * s4, vec3(0.42, 0.28, 0.40) * s4, 2.1 + seed);
                            d = smin(d, dSpiral, 0.20);
                        }
                        float ringGroove = sin(length(p.xz) * 6.5 - seed) * 0.038;
                        return max(d + ringGroove, -p.y - 0.60);
                    }
                    else if (style == 2)
                    {
                        // CanineLogs (Bonedog / Landbat): coiled/crossed firm carnivore logs.
                        if (s1 > 0.01)
                        {
                            float dL1 = sdCapsule(p, vec3(-1.35, 0.42, -0.55) * s1, vec3(1.15, 0.46, 0.52) * s1, 0.48 * s1);
                            float dL2 = sdCapsule(p, vec3(-0.75, 0.44, 1.05) * s1, vec3(1.30, 0.40, -0.45) * s1, 0.44 * s1);
                            d = smin(dL1, dL2, 0.18);
                        }
                        if (s2 > 0.01)
                        {
                            float dL3 = sdCapsule(p, vec3(-0.95, 0.96, 0.22) * s2, vec3(0.85, 0.88, -0.25) * s2, 0.42 * s2);
                            d = smin(d, dL3, 0.16);
                        }
                        if (s4 > 0.01)
                        {
                            float dL4 = sdCapsule(p, vec3(0.25, 1.28, 0.38) * s4, vec3(-0.35, 1.44, -0.22) * s4, 0.36 * s4);
                            d = smin(d, dL4, 0.14);
                        }
                        float segCrease = sin(p.x * 7.5 + p.z * 6.8 + seed) * 0.032;
                        return max(d + segCrease, -p.y - 0.55);
                    }
                    else if (style == 3)
                    {
                        // GoatPellets: scattered cluster of discrete small glossy oval goat pellets.
                        if (s1 > 0.01)
                        {
                            float a = sdClod(p, vec3(-0.65, 0.30, 0.45) * s1, vec3(0.46, 0.34, 0.36) * s1, 0.3 + seed);
                            float b = sdClod(p, vec3(0.45, 0.32, 0.72) * s1, vec3(0.44, 0.34, 0.38) * s1, 1.4 + seed);
                            float c = sdClod(p, vec3(0.88, 0.30, -0.35) * s1, vec3(0.48, 0.34, 0.36) * s1, -0.8 + seed);
                            float e = sdClod(p, vec3(-0.25, 0.32, -0.85) * s1, vec3(0.45, 0.34, 0.35) * s1, 2.2 + seed);
                            d = min(min(a, b), min(c, e));
                        }
                        if (s2 > 0.01)
                        {
                            float f = sdClod(p, vec3(-1.35, 0.28, -0.20) * s2, vec3(0.42, 0.32, 0.34) * s2, 0.7 + seed);
                            float g = sdClod(p, vec3(0.05, 0.34, 0.08) * s2, vec3(0.48, 0.36, 0.40) * s2, -1.5 + seed);
                            float h = sdClod(p, vec3(1.42, 0.28, 0.32) * s2, vec3(0.40, 0.32, 0.34) * s2, 1.9 + seed);
                            d = min(d, min(f, min(g, h)));
                        }
                        if (s3 > 0.01)
                        {
                            float k = sdClod(p, vec3(-0.85, 0.30, 1.25) * s3, vec3(0.40, 0.31, 0.34) * s3, 0.1 + seed);
                            d = min(d, k);
                        }
                        if (s4 > 0.01)
                        {
                            float m = sdClod(p, vec3(-0.18, 0.68, 0.22) * s4, vec3(0.42, 0.32, 0.35) * s4, 2.5 + seed);
                            float n = sdClod(p, vec3(0.32, 0.66, -0.28) * s4, vec3(0.42, 0.32, 0.34) * s4, -2.1 + seed);
                            d = min(d, min(m, n));
                        }
                        return max(d, -p.y - 0.50);
                    }
                    else if (style == 4)
                    {
                        // ApeMound (Gorillo): heavy broad omnivore heap.
                        if (s1 > 0.01)
                        {
                            float d0 = sdClod(p, vec3(0.0, 0.28, 0.0) * s1, vec3(1.85, 0.75, 1.75) * s1, 0.5 + seed);
                            float d1 = sdClod(p, vec3(1.10, 0.42, 0.85) * s1, vec3(0.95, 0.52, 0.85) * s1, 1.2 + seed);
                            d = smin(d0, d1, 0.36);
                        }
                        if (s2 > 0.01)
                        {
                            float d2 = sdClod(p, vec3(-0.92, 0.48, -0.78) * s2, vec3(1.02, 0.58, 0.90) * s2, -0.9 + seed);
                            d = smin(d, d2, 0.34);
                        }
                        if (s3 > 0.01)
                        {
                            float d3 = sdClod(p, vec3(0.18, 1.05, 0.14) * s3, vec3(1.05, 0.68, 0.96) * s3, 0.8 + seed);
                            d = smin(d, d3, 0.34);
                        }
                        if (s4 > 0.01)
                        {
                            float d4 = sdClod(p, vec3(-0.08, 1.58, -0.06) * s4, vec3(0.68, 0.56, 0.64) * s4, -0.3 + seed);
                            d = smin(d, d4, 0.30);
                        }
                        float lump = sin(p.x * 4.8 + seed) * cos(p.z * 4.2 - seed) * 0.068;
                        return max(d + lump, -p.y - 0.72);
                    }

                    // style == 0: HorseBolus (Garru)
                    if (s1 > 0.01)
                    {
                        float dBase = sdClod(p, vec3(0.0, 0.05, 0.0) * s1, vec3(1.85, 0.72, 1.65) * s1, 0.3 + seed);
                        float d0 = sdClod(p, vec3( 0.85, 0.42,  0.55) * s1, vec3(1.12, 0.58, 0.82) * s1,  0.4 + seed);
                        float d1 = sdClod(p, vec3(-0.92, 0.40,  0.48) * s1, vec3(1.08, 0.55, 0.84) * s1, -0.7 + seed);
                        float d2 = sdClod(p, vec3( 0.15, 0.44, -0.95) * s1, vec3(1.16, 0.60, 0.88) * s1,  1.2 + seed);
                        d = smin(dBase, smin(d0, smin(d1, d2, 0.34), 0.34), 0.38);
                    }
                    if (s2 > 0.01)
                    {
                        float d3 = sdClod(p, vec3(-0.78, 0.45, -0.82) * s2, vec3(1.02, 0.56, 0.78) * s2,  2.1 + seed);
                        float d4 = sdClod(p, vec3( 1.05, 0.40, -0.45) * s2, vec3(0.98, 0.54, 0.76) * s2, -1.3 + seed);
                        float d5 = sdClod(p, vec3( 1.78, 0.32,  0.72) * s2, vec3(0.74, 0.42, 0.58) * s2,  0.8 + seed);
                        d = smin(d, smin(d3, smin(d4, d5, 0.32), 0.32), 0.32);
                    }
                    if (s3 > 0.01)
                    {
                        float d6 = sdClod(p, vec3( 0.42, 1.05,  0.24) * s3, vec3(0.94, 0.54, 0.74) * s3,  0.9 + seed);
                        float d7 = sdClod(p, vec3(-0.48, 1.02, -0.26) * s3, vec3(0.92, 0.52, 0.72) * s3, -0.8 + seed);
                        float d8 = sdClod(p, vec3(-1.62, 0.30, -0.42) * s3, vec3(0.68, 0.38, 0.54) * s3,  1.7 + seed);
                        d = smin(d, smin(d6, smin(d7, d8, 0.30), 0.30), 0.30);
                    }
                    if (s4 > 0.01)
                    {
                        float d9 = sdClod(p, vec3( 0.02, 1.62,  0.04) * s4, vec3(0.82, 0.54, 0.68) * s4,  0.2 + seed);
                        d = smin(d, d9, 0.34);
                    }

                    float lumpH = sin(p.x * 4.2 + seed) * cos(p.z * 4.5 - seed) * sin(p.y * 5.0 + p.x * 2.1) * 0.075;
                    return max(d + lumpH, -p.y - 0.75);
                }

                vec3 moundNormal(vec3 p, float landedFrac, float seed, int style)
                {
                    const float e = 0.035;
                    vec2 k = vec2(1.0, -1.0);
                    vec3 g =
                        k.xyy * moundSDF(p + k.xyy * e, landedFrac, seed, style) +
                        k.yyx * moundSDF(p + k.yyx * e, landedFrac, seed, style) +
                        k.yxy * moundSDF(p + k.yxy * e, landedFrac, seed, style) +
                        k.xxx * moundSDF(p + k.xxx * e, landedFrac, seed, style);
                    float gl = length(g);
                    return gl > 1e-6 ? (g / gl) : vec3(0.0, 1.0, 0.0);
                }

                bool intersectEllipsoid(vec3 ro, vec3 rd, vec3 center, vec3 rad, out float tHit, out vec3 nHit)
                {
                    vec3 oc = (ro - center) / rad;
                    vec3 rds = rd / rad;
                    float a = dot(rds, rds);
                    float b = dot(oc, rds);
                    float c = dot(oc, oc) - 1.0;
                    float disc = b * b - a * c;
                    if (disc < 0.0) return false;
                    float t = (-b - sqrt(disc)) / max(a, 1e-6);
                    if (t <= 0.2) return false;
                    tHit = t;
                    vec3 p = (ro + rd * t) - center;
                    nHit = normalize(p / (rad * rad));
                    return true;
                }

                bool intersectSphereBounds(vec3 ro, vec3 rd, vec3 center, float rad, out float tEnter, out float tExit)
                {
                    vec3 oc = ro - center;
                    float b = dot(oc, rd);
                    float c = dot(oc, oc) - rad * rad;
                    float disc = b * b - c;
                    if (disc < 0.0) return false;
                    float sq = sqrt(disc);
                    tEnter = max(-b - sq, 0.2);
                    tExit = -b + sq;
                    return tExit > tEnter;
                }

                float ggxSpec(vec3 n, vec3 l, vec3 v, float rough)
                {
                    float ndl = max(dot(n, l), 0.0);
                    float ndv = max(dot(n, v), 0.02);
                    if (ndl <= 0.0) return 0.0;
                    vec3 h = normalize(l + v);
                    float ndh = max(dot(n, h), 0.0);
                    float a = max(rough * rough, 0.002);
                    float a2 = a * a;
                    float denom = ndh * ndh * (a2 - 1.0) + 1.0;
                    float D = a2 / (3.14159265 * denom * denom);
                    float k = (rough + 1.0);
                    k = (k * k) * 0.125;
                    float gv = ndv / (ndv * (1.0 - k) + k);
                    float gl = ndl / (ndl * (1.0 - k) + k);
                    return D * gv * gl / max(4.0 * ndv, 0.08);
                }

                void raySegClosest(vec3 ro, vec3 rd, vec3 a, vec3 b, out float tRay, out float tSeg, out float dist)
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
                    dist = length((ro + rd * tRay) - (a + u * tSeg));
                }

                void main()
                {
                    vec4 baseCol = texture(uImage, vUv);
                    int pileCount = int(uDungMeta.x + 0.5);
                    if (pileCount <= 0)
                    {
                        oColor = baseCol;
                        return;
                    }

                    int hitMask = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= pileCount) break;
                        vec4 box, pos, drop, state, dir, colA, colB;
                        getPile(i, box, pos, drop, state, dir, colA, colB);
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

                    vec3 sunDir = normalize(uSunDir.xyz);
                    float daylight = uSunDir.w;
                    vec3 sunCol = uSunCol.rgb;
                    float skyAmb = uSunCol.w;
                    float sunStrength = uDungMeta.w;
                    bool steamOn = uDungMeta.z > 0.5;
                    bool fliesOn = uDungTime.y > 0.5;
                    float simTime = uDungTime.x;
                    int lightCount = int(uDungMeta.y + 0.5);

                    vec3 result = baseCol.rgb;

                    if (!isSky)
                    {
                        float shadowMul = 1.0;
                        for (int i = 0; i < 8; i++)
                        {
                            if (i >= pileCount) break;
                            if ((hitMask & (1 << i)) == 0) continue;

                            vec4 box, pos, drop, state, dir, colA, colB;
                            getPile(i, box, pos, drop, state, dir, colA, colB);
                            float ageSec = drop.w;
                            float landedFrac = clamp((ageSec - 0.35) / 2.25, 0.0, 1.0);
                            float fadeOut = state.z;
                            float pileR = pos.w;
                            float pileH = state.x;
                            if (landedFrac <= 0.04 || fadeOut <= 0.01) continue;

                            float dy = abs(worldP.y - pos.y);
                            if (dy < pileH * 1.1)
                            {
                                float hMask = 1.0 - smoothstep(pileH * 0.45, pileH * 1.1, dy);
                                float dGround = length(worldP.xz - pos.xz);
                                float ao = 1.0 - (1.0 - smoothstep(pileR * 0.45, pileR * 1.18, dGround)) * 0.48 * landedFrac * fadeOut * hMask;

                                vec2 sunShift = -sunDir.xz * (pileH * 0.65 / max(sunDir.y, 0.25));
                                float dCast = length(worldP.xz - (pos.xz + sunShift));
                                float castSh = 1.0 - (1.0 - smoothstep(pileR * 0.40, pileR * 1.05, dCast)) * 0.34 * landedFrac * fadeOut * hMask * daylight;
                                shadowMul = min(shadowMul, ao * castSh);
                            }
                        }
                        result *= shadowMul;
                    }

                    float bestT = sceneRayT;
                    vec3 bestHitPos = vec3(0.0);
                    vec3 bestNormal = vec3(0.0, 1.0, 0.0);
                    float bestFresh = 0.0;
                    float bestFade = 0.0;
                    float bestSeed = 0.0;
                    float bestScale = 1.0;
                    vec3 bestBaseCol = vec3(0.24, 0.165, 0.075);
                    vec3 bestFleckCol = vec3(0.58, 0.44, 0.18);
                    bool hasHit = false;
                    bool bestIsBolus = false;

                    for (int i = 0; i < 8; i++)
                    {
                        if (i >= pileCount) break;
                        if ((hitMask & (1 << i)) == 0) continue;

                        vec4 box, pos, drop, state, dir, colA, colB;
                        getPile(i, box, pos, drop, state, dir, colA, colB);

                        vec3 gPos = pos.xyz;
                        float pileR = max(pos.w, 0.5);
                        vec3 dOrig = drop.xyz;
                        float ageSec = drop.w;
                        float pileH = max(state.x, 0.5);
                        float fresh = state.y;
                        float fadeOut = state.z;
                        float seed = state.w;
                        float pScale = max(dir.z, 0.20);
                        int style = int(colA.w + 0.5);
                        float moundScale = (pileR / 3.1) * mix(0.85, 1.0, fadeOut);
                        float landedFrac = clamp((ageSec - 0.35) / 2.25, 0.0, 1.0);

                        if (fadeOut <= 0.01) continue;

                        if (ageSec < 3.4)
                        {
                            for (int b = 0; b < 6; b++)
                            {
                                float dropStart = float(b) * 0.34;
                                float tFall = ageSec - dropStart;
                                if (tFall <= 0.0) continue;

                                float ang = float(b) * 2.15 + seed * 3.1;
                                float curY = dOrig.y - 0.5 * 58.0 * tFall * tFall;
                                float landY = gPos.y + 0.30 * pileH;
                                float fallDur = sqrt(max(2.0 * (dOrig.y - landY) / 58.0, 0.08));
                                float landed = max(0.0, tFall - fallDur);
                                if (landed > 0.29) continue;
                                float bounce = sin(landed * 10.83);
                                curY = max(curY, landY) + 0.28 * pScale * bounce;
                                float fallFrac = clamp(tFall / max(fallDur, 0.15), 0.0, 1.0);
                                vec2 offXZ = vec2(cos(ang), sin(ang)) * (0.58 * pScale);
                                vec2 trailXZ = mix(dOrig.xz, gPos.xz, fallFrac) + offXZ * (fallFrac + landed * 2.2);

                                float extrude = mix(0.52, 1.0, smoothstep(0.0, 0.14, tFall));
                                vec3 bCenter = vec3(trailXZ.x, curY, trailXZ.y);
                                float squash = smoothstep(0.0, 0.048, landed) * (1.0 - 0.53 * bounce);
                                vec3 bRad = mix(vec3(0.54, 0.80, 0.54),vec3(0.69, 0.49, 0.68),squash)
                                    * pScale * extrude * (1.0 - smoothstep(0.18, 0.29, landed));
                                float tB;
                                vec3 nB;
                                if (intersectEllipsoid(ro, rd, bCenter, bRad, tB, nB) && tB < bestT)
                                {
                                    bestT = tB;
                                    bestHitPos = ro + rd * tB;
                                    bestNormal = nB;
                                    bestFresh = 1.0;
                                    bestFade = fadeOut;
                                    bestSeed = seed + float(b);
                                    bestScale = pScale;
                                    bestBaseCol = colA.rgb;
                                    bestFleckCol = colB.rgb;
                                    hasHit = true;
                                    bestIsBolus = true;
                                }
                            }
                        }

                        if (landedFrac > 0.02)
                        {
                            vec3 bCenter = gPos + vec3(0.0, 0.44 * pileH, 0.0);
                            float bRad = pileR * 1.15;
                            float t0, t1;
                            if (intersectSphereBounds(ro, rd, bCenter, bRad, t0, t1) && t0 < bestT)
                            {
                                float tEnd = min(t1, bestT);
                                float t = t0;
                                float fwdYaw = atan(dir.x, dir.y);
                                for (int stepIdx = 0; stepIdx < 24; stepIdx++)
                                {
                                    if (t >= tEnd) break;
                                    vec3 wp = ro + rd * t;
                                    vec3 lp = (wp - gPos) / max(moundScale, 0.1);
                                    lp.xz = rot2(lp.xz, -fwdYaw);

                                    float sdf = moundSDF(lp, landedFrac, seed, style) * moundScale;
                                    if (sdf < 0.025 * moundScale)
                                    {
                                        bestT = t;
                                        bestHitPos = wp;
                                        vec3 ln = moundNormal(lp, landedFrac, seed, style);
                                        ln.xz = rot2(ln.xz, fwdYaw);
                                        bestNormal = normalize(ln);
                                        bestFresh = fresh;
                                        bestFade = fadeOut;
                                        bestSeed = seed;
                                        bestScale = pScale;
                                        bestBaseCol = colA.rgb;
                                        bestFleckCol = colB.rgb;
                                        hasHit = true;
                                        bestIsBolus = false;
                                        break;
                                    }
                                    t += max(sdf * 0.85, 0.050 * moundScale);
                                }
                            }
                        }
                    }

                    if (hasHit)
                    {
                        vec3 hp = bestHitPos;
                        vec3 fp = hp / max(bestScale, 0.25);
                        float f1 = sin(fp.x * 9.5 + fp.z * 6.3 + bestSeed) * cos(fp.y * 8.7 - fp.z * 7.9);
                        float f2 = sin(fp.z * 13.7 - fp.x * 11.4 + bestSeed * 2.7);
                        vec3 n = normalize(bestNormal + vec3(f1 * 0.16, f2 * 0.09, -f1 * 0.16));

                        // Organic irregular fiber/seed/bone flecks (warped so flecks never form a regular grid).
                        vec3 wfp = fp + vec3(f1 * 0.55, f2 * 0.35, -f1 * 0.55);
                        float grainA = sin(wfp.x * 6.8 + wfp.z * 5.3 + bestSeed * 1.7) * cos(wfp.z * 7.4 - wfp.y * 6.1);
                        float grainB = sin(wfp.x * 13.5 - wfp.y * 11.2 + wfp.z * 8.9 - bestSeed * 2.3);
                        float straw = smoothstep(0.32, 0.78, grainA * 0.58 + grainB * 0.42);
                        vec3 freshCol = mix(bestBaseCol, bestFleckCol, straw * 0.62);
                        vec3 dryBase = min(bestBaseCol * vec3(1.22, 1.24, 1.28) + vec3(0.11, 0.10, 0.08), vec3(0.85));
                        vec3 dryFleck = min(bestFleckCol * 1.16 + vec3(0.08), vec3(0.95));
                        vec3 dryCol = mix(dryBase, dryFleck, straw * 0.68);
                        vec3 albedo = mix(dryCol, freshCol, bestFresh);
                        // Dried cracks, interrupted straw fragments and damp seams.
                        float furrow = abs(sin(dot(wfp,vec3(3.2,5.6,2.7))+.46*f1+.23*f2));
                        float flake = smoothstep(.82,.98,grainB)*(1.0-smoothstep(.12,.34,abs(grainA)));
                        albedo *= 1.0 - (1.0-smoothstep(.015,.11,furrow))*(.12+.15*(1.0-bestFresh));
                        albedo = mix(albedo,bestFleckCol*1.55,flake*.68);

                        float baseAO = mix(0.68, 1.0, clamp((hp.y - bestScale * 0.2) * 0.25 + 0.55, 0.0, 1.0));
                        albedo *= baseAO;

                        float ndlRaw = dot(n, sunDir);
                        float ndl = max(ndlRaw, 0.0);
                        float wrapDiff = clamp((ndlRaw + 0.55) / 1.55, 0.18, 1.0);
                        if (bestIsBolus)
                        {
                            wrapDiff = mix(0.45, 1.0, wrapDiff);
                        }
                        float ndv = clamp(dot(n, vDir), 0.0, 1.0);
                        float fres = 0.025 + 0.975 * pow(1.0 - ndv, 4.0);

                        vec3 skyDiff = mix(vec3(0.30, 0.26, 0.21), vec3(0.54, 0.56, 0.58), n.y * 0.5 + 0.5) * max(skyAmb, 0.36);
                        vec3 lit = albedo * (skyDiff + sunCol * ((ndl * 0.78 + wrapDiff * 0.42) * sunStrength));

                        float wetShine = bestFresh * bestFresh;
                        if (wetShine > 0.02)
                        {
                            if (sunStrength > 0.01)
                            {
                                float sSun = ggxSpec(n, sunDir, vDir, 0.22) * 0.52 + ggxSpec(n, sunDir, vDir, 0.44) * 0.22;
                                lit += sunCol * (sSun * (0.24 + 0.76 * fres) * sunStrength * wetShine * 0.58);
                            }
                            vec3 skySpec = mix(vec3(0.18, 0.17, 0.15), vec3(0.46, 0.52, 0.58), clamp(n.y * 0.5 + 0.5, 0.0, 1.0));
                            lit += skySpec * (fres * skyAmb * wetShine * 0.32);
                        }

                        for (int li = 0; li < 6; li++)
                        {
                            if (li >= lightCount) break;
                            vec4 lPos, lCol;
                            getLight(li, lPos, lCol);
                            vec3 toL = lPos.xyz - hp;
                            float dL = length(toL);
                            if (dL > 0.3 && dL < lPos.w)
                            {
                                float att = 1.0 - dL / lPos.w;
                                att *= att;
                                vec3 lDir = toL / dL;
                                float diffL = max(dot(n, lDir), 0.0);
                                lit += albedo * lCol.rgb * (lCol.w * att * diffL * 0.75);
                                if (wetShine > 0.02)
                                {
                                    float sL = ggxSpec(n, lDir, vDir, 0.16);
                                    lit += lCol.rgb * (lCol.w * att * sL * wetShine * 1.1);
                                }
                            }
                        }

                        result = mix(result, lit, bestFade);
                    }

                    if (steamOn)
                    {
                        float maxOccluderT = hasHit ? bestT : sceneRayT;
                        for (int i = 0; i < 8; i++)
                        {
                            if (i >= pileCount) break;
                            if ((hitMask & (1 << i)) == 0) continue;

                            vec4 box, pos, drop, state, dir, colA, colB;
                            getPile(i, box, pos, drop, state, dir, colA, colB);
                            float ageSec = drop.w;
                            float fresh = state.y;
                            float fadeOut = state.z;
                            float seed = state.w;
                            float pileR = max(pos.w, 0.5);
                            float pileH = max(state.x, 0.5);
                            float pScale = max(dir.z, 0.25);
                            float landedFrac = clamp((ageSec - 0.65) / 2.2, 0.0, 1.0);
                            if (fresh <= 0.05 || fadeOut <= 0.01 || landedFrac <= 0.10) continue;

                            vec3 sA = pos.xyz + vec3(0.0, pileH * 0.55, 0.0);
                            vec3 sB = pos.xyz + vec3(0.0, pileH * 2.15 + 2.2 * pScale, 0.0);
                            float tRay, tSeg, dist;
                            raySegClosest(ro, rd, sA, sB, tRay, tSeg, dist);
                            if (tRay <= 0.3 || tRay >= maxOccluderT) continue;

                            float colR = pileR * mix(0.62, 0.92, tSeg);
                            if (dist >= colR) continue;

                            vec3 sp = ro + rd * tRay;
                            float radial = 1.0 - smoothstep(colR * 0.15, colR, dist);
                            float vert = smoothstep(0.0, 0.22, tSeg) * (1.0 - smoothstep(0.45, 1.0, tSeg));
                            float wisp1 = sin(sp.x * 2.3 / pScale + simTime * 1.1 + seed) * cos(sp.z * 2.1 / pScale - simTime * 0.9 + seed);
                            float wisp2 = sin((sp.y * 1.6 / pScale - simTime * 1.85) + wisp1 * 1.4);
                            float wispMask = smoothstep(-0.15, 0.78, 0.5 * wisp1 + 0.5 * wisp2);

                            float steamAlpha = radial * vert * wispMask * fresh * landedFrac * fadeOut * 0.28;
                            if (steamAlpha > 0.004)
                            {
                                vec3 baseSteam = mix(vec3(0.55, 0.53, 0.48), colB.rgb * 0.82 + vec3(0.28), clamp(colB.w, 0.0, 0.75));
                                vec3 steamCol = mix(baseSteam, sunCol * 0.72 + baseSteam * 0.85, max(daylight, 0.25));
                                result = mix(result, steamCol, steamAlpha);
                            }
                        }
                    }

                    if (fliesOn)
                    {
                        float maxOccluderT = hasHit ? bestT : sceneRayT;
                        for (int i = 0; i < 8; i++)
                        {
                            if (i >= pileCount) break;
                            if ((hitMask & (1 << i)) == 0) continue;

                            vec4 box, pos, drop, state, dir, colA, colB;
                            getPile(i, box, pos, drop, state, dir, colA, colB);
                            float ageSec = drop.w;
                            float fadeOut = state.z;
                            float seed = state.w;
                            float pileR = max(pos.w, 0.5);
                            float pileH = max(state.x, 0.5);
                            float pScale = max(dir.z, 0.25);
                            if (ageSec <= 4.0 || fadeOut <= 0.05) continue;

                            float flyRamp = smoothstep(4.0, 9.0, ageSec) * fadeOut;
                            float bodyR = 0.125 * clamp(pScale, 0.45, 1.6);
                            float wingR = 3.15 * bodyR;
                            vec3 axis = abs(rd.y)<.96 ? vec3(0,1,0) : vec3(0,0,1);
                            vec3 rightF = normalize(cross(rd,axis));
                            vec3 upF = cross(rightF,rd);

                            for (int f = 0; f < 9; f++)
                            {
                                float fi = float(f);
                                float ph = fi * 2.39996 + seed * 4.1;
                                float sp1 = 2.6 + mod(fi * 0.73, 1.9);
                                float sp2 = 3.9 + mod(fi * 1.17, 2.3);
                                float rad = pileR * mix(0.38, 1.05, fract(fi * 0.37 + 0.13));

                                float x = pos.x + cos(simTime * sp1 + ph) * rad + 0.45 * pScale * sin(simTime * sp2 * 1.7 + ph * 2.0);
                                float z = pos.z + sin(simTime * sp1 * 0.92 + ph * 1.3) * rad + 0.45 * pScale * cos(simTime * sp2 * 1.4 - ph);
                                float hFrac = fract(fi * 0.43 + 0.17);
                                float baseY = pos.y + mix(0.55 * pileH, 1.95 * pileH + 1.8 * pScale, hFrac);
                                float y = baseY + (0.38 * pScale) * sin(simTime * (sp2 + 1.5) + ph * 0.8);

                                vec3 fPos = vec3(x, y, z);
                                float tF = dot(fPos - ro, rd);
                                if (tF <= 0.3 || tF >= maxOccluderT) continue;

                                float dF = length((ro + rd * tF) - fPos);
                                if (dF > wingR) continue;

                                // A faceted desert bottlefly. Only evaluate detail inside
                                // the tiny projected disc. The two eyes share the same orbit.
                                vec3 dp = ro + rd*tF - fPos;
                                vec2 uv = vec2(dot(dp,rightF),dot(dp,upF))/bodyR;
                                float tilt = .76*sin(simTime*sp1+ph);
                                uv = mat2(cos(tilt),sin(tilt),-sin(tilt),cos(tilt))*uv;
                                vec2 p = vec2(abs(uv.x),uv.y);
                                float beat=.5+.5*sin(simTime*(67.+fi*.47)+ph);
                                float wing=length(vec2((p.x-1.45)*.8,
                                    (p.y-.11-p.x*(.12+.48*beat))*2.13));
                                float belly=max(p.x*1.26+abs(p.y+.43)*.45,abs(p.y+.43)*.89+p.x*.27);
                                float head=length(vec2(p.x*1.06,p.y-.57));
                                float eye=length((p-vec2(.34,.78))*vec2(.9,1.16));
                                float aa=clamp(.045*tF/(bodyR*65.),.09,.55);
                                float shell=1.-smoothstep(1.-aa,1.+aa,min(belly,head*1.39));
                                float wingMask=1.-smoothstep(.84-aa,1.+aa,wing);
                                float legs=abs(p.y+.16+.61*p.x+.19*sign(p.x-.82));
                                float feet=1.-smoothstep(.052,.13+aa,legs);
                                vec3 hull=mix(vec3(.018,.013,.011),vec3(.048,.19,.164),step(.12,p.x)*step(p.y,.14));
                                hull*=.61+.39*step(.32,fract(p.y*2.15));
                                hull=mix(hull,vec3(.59,.087,.025),1.-smoothstep(.18,.32+aa*.33,eye));
                                hull+=vec3(.42,.28,.14)*(1.-smoothstep(.01,.11,length(p-vec2(.31,.86))));
                                result=mix(result,vec3(.51,.66,.63)+sunCol*.26,wingMask*flyRamp*(.35+.23*beat));
                                result=mix(result,vec3(.013),feet*step(p.x,1.21)*flyRamp);
                                result=mix(result,hull,shell*flyRamp);
                            }
                        }
                    }

                    oColor = vec4(min(result, vec3(3.2)), baseCol.a);
                }
                """);

            return sb.ToString();
        }
    }
}

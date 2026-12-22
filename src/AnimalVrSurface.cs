// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Text;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    internal static class AnimalVrSurface
    {
        internal static bool Prewarm =>
            Environment.GetEnvironmentVariable("TIMELIGHT_ANIMAL_VR_DEPTH") == "1" &&
            Environment.GetEnvironmentVariable("TIMELIGHT_ANIMAL_NO_WARMUP") != "1";

        internal static void Ready(ModContext context, string pass)
        {
            if (Environment.GetEnvironmentVariable("TIMELIGHT_TRIP_DIR") != null)
                context.Log("Prepared VR animal shader " + pass);
        }

        internal static void AppendNormals(StringBuilder source, bool usesNormal)
        {
            if (Environment.GetEnvironmentVariable("TIMELIGHT_ANIMAL_VR_DEPTH") != "1")
            {
                source.Append(PostPass.NormalGlsl).Append('\n');
                return;
            }
            // The presence of a uNormal binding alone makes Meitou request
            // a different scene attachment when the first animal appears.
            source.Replace("uniform sampler2D uNormal;", "");
            if (!usesNormal) return;
            source.Append("""
                // Eye-relative coordinates avoid precision loss far from the origin.
                vec3 animalRay(vec2 uv) {
                    vec2 p = uv * 2.0 - 1.0;
                    if (uCamRight.w > 0.5) p.y = -p.y;
                    vec2 slope = p * vec2(uCamEye.w, uCamUp.w) + uRayShift.xy;
                    return uCamRight.xyz * slope.x + uCamUp.xyz * slope.y - uCamBack.xyz;
                }
                vec3 animalSlope(vec2 uv, vec2 stepUv, float z, vec3 p) {
                    vec2 a = clamp(uv - stepUv, vec2(0.0), vec2(1.0));
                    vec2 b = clamp(uv + stepUv, vec2(0.0), vec2(1.0));
                    float da = textureLod(uDepth, a, 0.0).r;
                    float db = textureLod(uDepth, b, 0.0).r;
                    float za = depthIsSky(da) ? 1.0e20 : depthViewZ(da, uPlanes);
                    float zb = depthIsSky(db) ? 1.0e20 : depthViewZ(db, uPlanes);
                    // At silhouettes prefer the neighbour on the same surface.
                    if (min(abs(za-z),abs(zb-z)) > max(0.15, z*0.025)) return vec3(0.0);
                    return abs(za-z) < abs(zb-z) ? p - animalRay(a)*za : animalRay(b)*zb - p;
                }
                vec3 meitouNormal(vec2 uv) {
                    float d = textureLod(uDepth, uv, 0.0).r;
                    if (depthIsSky(d)) return vec3(0.0);
                    vec2 texel = 1.0 / vec2(textureSize(uDepth, 0));
                    float z = depthViewZ(d, uPlanes);
                    vec3 p = animalRay(uv) * z;
                    vec3 dx = animalSlope(uv, vec2(texel.x,0.0), z, p);
                    vec3 dy = animalSlope(uv, vec2(0.0,texel.y), z, p);
                    vec3 n = cross(dx, dy);
                    float len2 = dot(n,n);
                    if (!(len2 > 1.0e-16)) return vec3(0.0);
                    return (dot(n,p) > 0.0 ? -n : n) * inversesqrt(len2);
                }
                """).Append('\n');
        }
    }
}

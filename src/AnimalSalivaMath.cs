// TimeLight Animal Dung and Slobber: pure projection, screen-bounds, and spring-sway math.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Numerics;

namespace TimeLightAnimalDung
{
    public static class AnimalSalivaMath
    {
        public static float SmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0) return x >= edge1 ? 1f : 0f;
            float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        public static bool ProjectWorldToUv(
            Vector3 worldPos,
            Vector3 eye,
            Matrix4x4 viewRot,
            float fovRad,
            float aspect,
            out Vector2 uv,
            out float viewZ,
            Vector4 eyeSlopes = default)
        {
            uv = Vector2.Zero;
            viewZ = 0f;

            if (!float.IsFinite(fovRad) || fovRad <= 0.01f || fovRad >= MathF.PI - 0.01f)
                return false;
            if (!float.IsFinite(aspect) || aspect <= 0.05f)
                return false;

            Vector3 right = new(viewRot.M11, viewRot.M21, viewRot.M31);
            Vector3 up = new(viewRot.M12, viewRot.M22, viewRot.M32);
            Vector3 back = new(viewRot.M13, viewRot.M23, viewRot.M33);

            Vector3 rel = worldPos - eye;
            viewZ = -Vector3.Dot(rel, back);
            if (!float.IsFinite(viewZ) || viewZ <= 0.1f)
                return false;

            float tanY = MathF.Tan(fovRad * 0.5f);
            float tanX = tanY * aspect;
            if (tanY <= 1e-5f || tanX <= 1e-5f)
                return false;

            Vector2 shift = Vector2.Zero;
            if (eyeSlopes.Y > eyeSlopes.X && eyeSlopes.W > eyeSlopes.Z)
            {
                tanX = (eyeSlopes.Y - eyeSlopes.X) * 0.5f;
                tanY = (eyeSlopes.W - eyeSlopes.Z) * 0.5f;
                shift = new Vector2(eyeSlopes.X + tanX, eyeSlopes.Z + tanY);
            }
            float ndcX = (Vector3.Dot(rel, right) / viewZ - shift.X) / tanX;
            float ndcY = (Vector3.Dot(rel, up) / viewZ - shift.Y) / tanY;
            if (!float.IsFinite(ndcX) || !float.IsFinite(ndcY))
                return false;

            uv = new Vector2(ndcX * 0.5f + 0.5f, ndcY * 0.5f + 0.5f);
            return true;
        }

        public static bool ComputeAnimalMouthBounds(
            Vector3 upCenter,
            Vector3 upLeft,
            Vector3 upRight,
            Vector3 loCenter,
            Vector3 loLeft,
            Vector3 loRight,
            Vector3 chinTip,
            float maxDropWorld,
            float droolScale,
            Vector3 eye,
            Matrix4x4 viewRot,
            float fovRad,
            float aspect,
            bool topDown,
            out Vector4 boxUv, Vector4 eyeSlopes = default)
        {
            boxUv = Vector4.Zero;
            float tanY = MathF.Tan(fovRad * 0.5f);
            float tanX = tanY * aspect;
            if (!float.IsFinite(tanY) || tanY <= 1e-5f || !float.IsFinite(tanX) || tanX <= 1e-5f)
                return false;

            float s = Math.Clamp(droolScale, 0.25f, 2.5f);
            float drop = Math.Clamp(maxDropWorld, 0.8f, 32.0f);
            Vector3 dropBottom = chinTip - new Vector3(0f, drop, 0f);
            Vector3 leftBottom = loLeft - new Vector3(0f, drop * 0.72f, 0f);
            Vector3 rightBottom = loRight - new Vector3(0f, drop * 0.72f, 0f);
            Vector3 snoutTop = upCenter + new Vector3(0f, 2.2f * s, 0f);

            Span<Vector3> pts =
            [
                upCenter, upLeft, upRight,
                loCenter, loLeft, loRight,
                chinTip, dropBottom, leftBottom, rightBottom, snoutTop
            ];

            float minU = float.MaxValue;
            float minV = float.MaxValue;
            float maxU = float.MinValue;
            float maxV = float.MinValue;
            float minZ = float.MaxValue;
            int valid = 0;

            for (int i = 0; i < pts.Length; i++)
            {
                if (!ProjectWorldToUv(pts[i], eye, viewRot, fovRad, aspect, out var uv, out float vz, eyeSlopes))
                    continue;
                if (topDown) uv.Y = 1f - uv.Y;
                if (uv.X < minU) minU = uv.X;
                if (uv.Y < minV) minV = uv.Y;
                if (uv.X > maxU) maxU = uv.X;
                if (uv.Y > maxV) maxV = uv.Y;
                if (vz < minZ) minZ = vz;
                valid++;
            }

            if (valid < 3 || !float.IsFinite(minZ) || minZ <= 0.1f)
                return false;

            float worldPad = 2.6f * s;
            float padU = Math.Clamp(worldPad / (minZ * tanX), 0.012f, 0.18f);
            float padV = Math.Clamp(worldPad / (minZ * tanY), 0.016f, 0.22f);

            minU = Math.Clamp(minU - padU, 0f, 1f);
            minV = Math.Clamp(minV - padV, 0f, 1f);
            maxU = Math.Clamp(maxU + padU, 0f, 1f);
            maxV = Math.Clamp(maxV + padV, 0f, 1f);

            if (maxU - minU < 0.002f || maxV - minV < 0.002f)
                return false;

            boxUv = new Vector4(minU, minV, maxU, maxV);
            return true;
        }

        public static bool ComputeAnimalBodyBounds(
            Vector3 neck,
            Vector3 spine2,
            Vector3 pelvis,
            Vector3 leftSh,
            Vector3 rightSh,
            Vector3 leftTh,
            Vector3 rightTh,
            float bodyScale,
            Vector3 eye,
            Matrix4x4 viewRot,
            float fovRad,
            float aspect,
            bool topDown,
            out Vector4 boxUv, Vector4 eyeSlopes = default)
        {
            boxUv = Vector4.Zero;
            float tanY = MathF.Tan(fovRad * 0.5f);
            float tanX = tanY * aspect;
            if (!float.IsFinite(tanY) || tanY <= 1e-5f || !float.IsFinite(tanX) || tanX <= 1e-5f)
                return false;

            float s = Math.Clamp(bodyScale, 0.25f, 2.5f);
            Vector3 topSpine = spine2 + new Vector3(0f, 5.2f * s, 0f);
            Vector3 topPelvis = pelvis + new Vector3(0f, 4.8f * s, 0f);
            Vector3 lowNeck = neck - new Vector3(0f, 4.2f * s, 0f);
            Vector3 lowLSh = leftSh - new Vector3(0f, 4.8f * s, 0f);
            Vector3 lowRSh = rightSh - new Vector3(0f, 4.8f * s, 0f);
            Vector3 lowLTh = leftTh - new Vector3(0f, 4.8f * s, 0f);
            Vector3 lowRTh = rightTh - new Vector3(0f, 4.8f * s, 0f);

            Span<Vector3> pts =
            [
                neck, spine2, pelvis, leftSh, rightSh, leftTh, rightTh,
                topSpine, topPelvis, lowNeck, lowLSh, lowRSh, lowLTh, lowRTh
            ];

            float minU = float.MaxValue;
            float minV = float.MaxValue;
            float maxU = float.MinValue;
            float maxV = float.MinValue;
            float minZ = float.MaxValue;
            int valid = 0;

            for (int i = 0; i < pts.Length; i++)
            {
                if (!ProjectWorldToUv(pts[i], eye, viewRot, fovRad, aspect, out var uv, out float vz, eyeSlopes))
                    continue;
                if (topDown) uv.Y = 1f - uv.Y;
                if (uv.X < minU) minU = uv.X;
                if (uv.Y < minV) minV = uv.Y;
                if (uv.X > maxU) maxU = uv.X;
                if (uv.Y > maxV) maxV = uv.Y;
                if (vz < minZ) minZ = vz;
                valid++;
            }

            if (valid < 3 || !float.IsFinite(minZ) || minZ <= 0.1f)
                return false;

            float worldPad = 5.4f * s;
            float padU = Math.Clamp(worldPad / (minZ * tanX), 0.015f, 0.24f);
            float padV = Math.Clamp(worldPad / (minZ * tanY), 0.020f, 0.28f);

            minU = Math.Clamp(minU - padU, 0f, 1f);
            minV = Math.Clamp(minV - padV, 0f, 1f);
            maxU = Math.Clamp(maxU + padU, 0f, 1f);
            maxV = Math.Clamp(maxV + padV, 0f, 1f);

            if (maxU - minU < 0.002f || maxV - minV < 0.002f)
                return false;

            boxUv = new Vector4(minU, minV, maxU, maxV);
            return true;
        }

        public static bool ComputeDungPileScreenBounds(
            Vector3 groundPos,
            Vector3 dropOrigin,
            float pileRadius,
            float pileHeight,
            bool isDropping,
            float steamHeight,
            Vector3 eye,
            Matrix4x4 viewRot,
            float fovRad,
            float aspect,
            bool topDown,
            out Vector4 boxUv, Vector4 eyeSlopes = default)
        {
            boxUv = Vector4.Zero;
            float tanY = MathF.Tan(fovRad * 0.5f);
            float tanX = tanY * aspect;
            if (!float.IsFinite(tanY) || tanY <= 1e-5f || !float.IsFinite(tanX) || tanX <= 1e-5f)
                return false;

            float r = Math.Clamp(pileRadius, 0.5f, 16.0f);
            float h = Math.Max(Math.Clamp(pileHeight, 0.5f, 12.0f), Math.Clamp(steamHeight, 0.0f, 18.0f));
            float topY = MathF.Max(groundPos.Y + h, isDropping ? dropOrigin.Y + 1.2f : groundPos.Y + h);

            Span<Vector3> pts =
            [
                groundPos + new Vector3(-r, 0f, -r),
                groundPos + new Vector3( r, 0f, -r),
                groundPos + new Vector3(-r, 0f,  r),
                groundPos + new Vector3( r, 0f,  r),
                new Vector3(groundPos.X - r, topY, groundPos.Z - r),
                new Vector3(groundPos.X + r, topY, groundPos.Z + r),
                dropOrigin,
                groundPos
            ];

            float minU = float.MaxValue;
            float minV = float.MaxValue;
            float maxU = float.MinValue;
            float maxV = float.MinValue;
            float minZ = float.MaxValue;
            int valid = 0;

            for (int i = 0; i < pts.Length; i++)
            {
                if (!ProjectWorldToUv(pts[i], eye, viewRot, fovRad, aspect, out var uv, out float vz, eyeSlopes))
                    continue;
                if (topDown) uv.Y = 1f - uv.Y;
                if (uv.X < minU) minU = uv.X;
                if (uv.Y < minV) minV = uv.Y;
                if (uv.X > maxU) maxU = uv.X;
                if (uv.Y > maxV) maxV = uv.Y;
                if (vz < minZ) minZ = vz;
                valid++;
            }

            if (valid < 2 || !float.IsFinite(minZ) || minZ <= 0.1f)
                return false;

            float worldPad = r * 0.55f + 0.8f;
            float padU = Math.Clamp(worldPad / (minZ * tanX), 0.010f, 0.18f);
            float padV = Math.Clamp(worldPad / (minZ * tanY), 0.012f, 0.22f);

            minU = Math.Clamp(minU - padU, 0f, 1f);
            minV = Math.Clamp(minV - padV, 0f, 1f);
            maxU = Math.Clamp(maxU + padU, 0f, 1f);
            maxV = Math.Clamp(maxV + padV, 0f, 1f);

            if (maxU - minU < 0.002f || maxV - minV < 0.002f)
                return false;

            boxUv = new Vector4(minU, minV, maxU, maxV);
            return true;
        }

        public static void StepSwaySpring(
            ref Vector3 swayOffset,
            ref Vector3 swayVel,
            ref Vector3 prevHeadPos,
            ref Vector3 prevHeadVel,
            ref bool hasPrev,
            Vector3 curHeadPos,
            float dtSec,
            float swayAmount)
        {
            if (!float.IsFinite(curHeadPos.X) || !float.IsFinite(curHeadPos.Y) || !float.IsFinite(curHeadPos.Z))
                return;

            if (!hasPrev || !float.IsFinite(dtSec) || dtSec <= 0.0005f || dtSec > 0.25f)
            {
                prevHeadPos = curHeadPos;
                prevHeadVel = Vector3.Zero;
                hasPrev = true;
                return;
            }

            Vector3 delta = curHeadPos - prevHeadPos;
            prevHeadPos = curHeadPos;

            if (delta.LengthSquared() > 900f)
            {
                swayOffset = Vector3.Zero;
                swayVel = Vector3.Zero;
                prevHeadVel = Vector3.Zero;
                return;
            }

            Vector3 headVel = delta / dtSec;
            Vector3 headAccel = (headVel - prevHeadVel) / dtSec;
            prevHeadVel = headVel;

            Vector3 drive = (-headAccel * 0.018f - headVel * 0.022f) * Math.Clamp(swayAmount, 0f, 2.0f);
            drive.Y *= 0.25f;

            const float stiffness = 34.0f;
            const float damping = 6.2f;
            Vector3 springForce = -stiffness * swayOffset - damping * swayVel + drive;

            swayVel += springForce * dtSec;
            swayOffset += swayVel * dtSec;

            float lenSq = swayOffset.LengthSquared();
            if (!float.IsFinite(lenSq))
            {
                swayOffset = Vector3.Zero;
                swayVel = Vector3.Zero;
                return;
            }

            const float maxDeflect = 0.72f;
            if (lenSq > maxDeflect * maxDeflect)
            {
                swayOffset = Vector3.Normalize(swayOffset) * maxDeflect;
                swayVel *= 0.5f;
            }
        }

        public static bool IsDeadOrKnockedOutState(
            bool hasFlies,
            bool down,
            bool standing,
            bool hasRagdoll,
            bool isCarried,
            bool hasBody,
            bool bodyDead,
            bool bodyUnconscious,
            bool bodyComa,
            bool bodyPlayingDead,
            float bodyKoTimer,
            bool bodyBeingEaten)
        {
            if (hasFlies || !standing || hasRagdoll) return true;
            if (down && !isCarried) return true;
            if (hasBody && (bodyDead || bodyUnconscious || bodyComa || bodyPlayingDead || bodyKoTimer > 0f || bodyBeingEaten))
                return true;
            return false;
        }

        public static bool CanAnimalDungState(
            bool deadOrKo,
            bool down,
            bool conscious,
            bool standing,
            bool asleep,
            bool inBed,
            bool imprisoned,
            bool isCarried)
        {
            return !deadOrKo && !down && conscious && standing && !asleep && !inBed && !imprisoned && !isCarried;
        }
    }
}

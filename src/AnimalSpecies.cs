// TimeLight Animal Dung and Slobber: species classification and measured OGRE bone anchors.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Numerics;

namespace TimeLightAnimalDung
{
    public enum AnimalSpeciesKind
    {
        None = 0,
        Garru = 1,
        Bonedog = 2,
        Bull = 3,
        Goat = 4,
        Gorillo = 5,
        Landbat = 6,
    }

    public enum DungStyle
    {
        HorseBolus = 0,
        CowPatty = 1,
        CanineLogs = 2,
        GoatPellets = 3,
        ApeMound = 4,
    }

    internal sealed class AnimalSpeciesProfile
    {
        public AnimalSpeciesKind Kind { get; init; }
        public string Key { get; init; }
        public string DisplayName { get; init; }

        public string HeadBone { get; init; }
        public string JawBone { get; init; }
        public Vector3 UpperCenterOffset { get; init; }
        public Vector3 UpperLeftOffset { get; init; }
        public Vector3 UpperRightOffset { get; init; }
        public Vector3 LowerCenterOffset { get; init; }
        public Vector3 LowerLeftOffset { get; init; }
        public Vector3 LowerRightOffset { get; init; }
        public Vector3 ChinTipOffset { get; init; }
        public float ProceduralJawAmp { get; init; }

        public string DungExitBone { get; init; }
        public string DungExitFallbackBone { get; init; }
        public Vector3 DungExitOffset { get; init; }
        public Vector3 DungFallbackOffset { get; init; }

        public DungStyle DungStyle { get; init; }
        public float DungRadiusMul { get; init; }
        public float DungHeightMul { get; init; }
        public float DungArcPush { get; init; }

        public float DroolScale { get; init; }
        public float BridgeMaxGapBase { get; init; }
        public float BodySweatScale { get; init; }
        public float SweatWarmGate { get; init; }
        public float AudioPitch { get; init; }
    }

    /// <summary>
    /// Lookup and identification helpers for Kenshi mammal skeletons (Garru, Bonedog, Bull, Goat, Gorillo, Landbat).
    /// </summary>
    public static class AnimalSpecies
    {
        internal static readonly AnimalSpeciesProfile Garru = new()
        {
            Kind = AnimalSpeciesKind.Garru,
            Key = "garru",
            DisplayName = "Garru",
            HeadBone = "Bip01 Head",
            JawBone = "Bip01 jaw",
            UpperCenterOffset = new(4.10f, 0.00f, -2.72f),
            UpperLeftOffset = new(3.25f, 1.18f, -2.58f),
            UpperRightOffset = new(3.25f, -1.18f, -2.58f),
            LowerCenterOffset = new(3.85f, 0.00f, 0.65f),
            LowerLeftOffset = new(2.90f, 1.12f, 0.60f),
            LowerRightOffset = new(2.90f, -1.12f, 0.60f),
            ChinTipOffset = new(4.92f, 0.00f, -1.32f),
            ProceduralJawAmp = 0.0f,
            DungExitBone = "Bip01 TailNub",
            DungExitFallbackBone = "Bip01 Tail2",
            DungExitOffset = Vector3.Zero,
            DungFallbackOffset = new(2.14f, 0.00f, 0.00f),
            DungStyle = DungStyle.HorseBolus,
            DungRadiusMul = 1.00f,
            DungHeightMul = 1.00f,
            DungArcPush = 1.85f,
            DroolScale = 1.00f,
            BridgeMaxGapBase = 3.25f,
            BodySweatScale = 1.00f,
            SweatWarmGate = 1.00f,
            AudioPitch = 0.95f,
        };

        // Bonedog (dog.skeleton): Head +X = forward, Jaw bone = "Bip01 Ponytail1" (+X forward-down)
        internal static readonly AnimalSpeciesProfile Bonedog = new()
        {
            Kind = AnimalSpeciesKind.Bonedog,
            Key = "bonedog",
            DisplayName = "Bonedog",
            HeadBone = "Bip01 Head",
            JawBone = "Bip01 Ponytail1",
            UpperCenterOffset = new(2.85f, 0.00f, -1.20f),
            UpperLeftOffset = new(2.05f, 0.85f, -1.15f),
            UpperRightOffset = new(2.05f, -0.85f, -1.15f),
            LowerCenterOffset = new(1.65f, 0.00f, 0.25f),
            LowerLeftOffset = new(1.10f, 0.72f, 0.22f),
            LowerRightOffset = new(1.10f, -0.72f, 0.22f),
            ChinTipOffset = new(2.15f, 0.00f, -0.45f),
            ProceduralJawAmp = 0.28f,
            DungExitBone = "Bip01 Pelvis",
            DungExitFallbackBone = "Bip01 Spine",
            DungExitOffset = new(-3.45f, 0.00f, -0.75f),
            DungFallbackOffset = new(-3.45f, 0.00f, -0.75f),
            DungStyle = DungStyle.CanineLogs,
            DungRadiusMul = 0.56f,
            DungHeightMul = 0.56f,
            DungArcPush = 1.65f,
            DroolScale = 0.72f,
            BridgeMaxGapBase = 2.45f,
            BodySweatScale = 0.62f,
            SweatWarmGate = 0.00f,
            AudioPitch = 1.38f,
        };

        // Bull (bull.skeleton): Head +X = (0.01, 0.76, 0.65), +Y = left, +Z = ( -0.02, 0.65, -0.76 )
        // No separate jaw bone on bull.skeleton -> compute procedural chewing jaw from Head.
        internal static readonly AnimalSpeciesProfile Bull = new()
        {
            Kind = AnimalSpeciesKind.Bull,
            Key = "bull",
            DisplayName = "Bull",
            HeadBone = "Bip01 Head",
            JawBone = null,
            UpperCenterOffset = new(3.15f, 0.00f, -4.85f),
            UpperLeftOffset = new(2.65f, 1.35f, -4.35f),
            UpperRightOffset = new(2.65f, -1.35f, -4.35f),
            LowerCenterOffset = new(2.15f, 0.00f, -5.55f),
            LowerLeftOffset = new(1.85f, 1.18f, -5.05f),
            LowerRightOffset = new(1.85f, -1.18f, -5.05f),
            ChinTipOffset = new(1.45f, 0.00f, -5.90f),
            ProceduralJawAmp = 0.35f,
            DungExitBone = "Bip01 Tail",
            DungExitFallbackBone = "Bip01 Pelvis",
            DungExitOffset = new(1.55f, 0.00f, -0.35f),
            DungFallbackOffset = new(-2.45f, 0.00f, -0.35f),
            DungStyle = DungStyle.CowPatty,
            DungRadiusMul = 1.12f,
            DungHeightMul = 0.72f,
            DungArcPush = 1.55f,
            DroolScale = 1.05f,
            BridgeMaxGapBase = 3.10f,
            BodySweatScale = 0.96f,
            SweatWarmGate = 0.00f,
            AudioPitch = 0.84f,
        };

        // Goat (goat.skeleton): Head +X = (0, 0.93, 0.37), +Y = left, +Z = (0, 0.37, -0.93)
        internal static readonly AnimalSpeciesProfile Goat = new()
        {
            Kind = AnimalSpeciesKind.Goat,
            Key = "goat",
            DisplayName = "Goat",
            HeadBone = "Bip01 Head",
            JawBone = null,
            UpperCenterOffset = new(0.55f, 0.00f, -2.05f),
            UpperLeftOffset = new(0.42f, 0.52f, -1.78f),
            UpperRightOffset = new(0.42f, -0.52f, -1.78f),
            LowerCenterOffset = new(-0.08f, 0.00f, -2.22f),
            LowerLeftOffset = new(-0.04f, 0.45f, -1.96f),
            LowerRightOffset = new(-0.04f, -0.45f, -1.96f),
            ChinTipOffset = new(-0.48f, 0.00f, -2.18f),
            ProceduralJawAmp = 0.22f,
            DungExitBone = "Bip01 Tail",
            DungExitFallbackBone = "Bip01 Pelvis",
            DungExitOffset = new(0.85f, 0.00f, -0.25f),
            DungFallbackOffset = new(-1.35f, 0.00f, -0.20f),
            DungStyle = DungStyle.GoatPellets,
            DungRadiusMul = 0.46f,
            DungHeightMul = 0.34f,
            DungArcPush = 0.85f,
            DroolScale = 0.45f,
            BridgeMaxGapBase = 1.40f,
            BodySweatScale = 0.44f,
            SweatWarmGate = 0.00f,
            AudioPitch = 1.65f,
        };

        // Gorillo (frog_gorilla.skeleton): Head +X = (-0.03, -0.45, 0.89), Jaw bone = "Bip01 Jaw"
        internal static readonly AnimalSpeciesProfile Gorillo = new()
        {
            Kind = AnimalSpeciesKind.Gorillo,
            Key = "gorillo",
            DisplayName = "Gorillo",
            HeadBone = "Bip01 Head",
            JawBone = "Bip01 Jaw",
            UpperCenterOffset = new(4.85f, 0.00f, -1.95f),
            UpperLeftOffset = new(3.75f, 1.75f, -1.80f),
            UpperRightOffset = new(3.75f, -1.75f, -1.80f),
            LowerCenterOffset = new(4.65f, 0.00f, 0.85f),
            LowerLeftOffset = new(3.55f, 1.65f, 0.78f),
            LowerRightOffset = new(3.55f, -1.65f, 0.78f),
            ChinTipOffset = new(5.55f, 0.00f, -0.55f),
            ProceduralJawAmp = 0.20f,
            DungExitBone = "Bip01 Pelvis",
            DungExitFallbackBone = "Bip01 Spine",
            DungExitOffset = new(-1.10f, 0.00f, 2.35f),
            DungFallbackOffset = new(-1.10f, 0.00f, 2.35f),
            DungStyle = DungStyle.ApeMound,
            DungRadiusMul = 0.94f,
            DungHeightMul = 0.96f,
            DungArcPush = 1.45f,
            DroolScale = 1.12f,
            BridgeMaxGapBase = 3.80f,
            BodySweatScale = 1.15f,
            SweatWarmGate = 0.00f,
            AudioPitch = 0.88f,
        };

        // Landbat (land_bat.skeleton): Head +X = (0, 1, 0), +Z = (0, 0, -1), Jaw bone = "Bip01 Jaw" (+X = forward)
        internal static readonly AnimalSpeciesProfile Landbat = new()
        {
            Kind = AnimalSpeciesKind.Landbat,
            Key = "landbat",
            DisplayName = "Landbat",
            HeadBone = "Bip01 Head",
            JawBone = "Bip01 Jaw",
            UpperCenterOffset = new(1.10f, 0.00f, -4.60f),
            UpperLeftOffset = new(0.85f, 0.95f, -3.70f),
            UpperRightOffset = new(0.85f, -0.95f, -3.70f),
            LowerCenterOffset = new(4.85f, 0.00f, 0.45f),
            LowerLeftOffset = new(3.75f, 0.85f, 0.35f),
            LowerRightOffset = new(3.75f, -0.85f, 0.35f),
            ChinTipOffset = new(5.75f, 0.00f, -0.45f),
            ProceduralJawAmp = 0.25f,
            DungExitBone = "Bip01 Tail",
            DungExitFallbackBone = "Bip01 Pelvis",
            DungExitOffset = new(1.25f, 0.00f, -0.35f),
            DungFallbackOffset = new(-1.55f, 0.00f, 0.20f),
            DungStyle = DungStyle.CanineLogs,
            DungRadiusMul = 0.56f,
            DungHeightMul = 0.54f,
            DungArcPush = 1.05f,
            DroolScale = 0.68f,
            BridgeMaxGapBase = 2.40f,
            BodySweatScale = 0.65f,
            SweatWarmGate = 0.00f,
            AudioPitch = 1.45f,
        };

        internal static AnimalSpeciesProfile GetProfile(AnimalSpeciesKind kind) => kind switch
        {
            AnimalSpeciesKind.Garru => Garru,
            AnimalSpeciesKind.Bonedog => Bonedog,
            AnimalSpeciesKind.Bull => Bull,
            AnimalSpeciesKind.Goat => Goat,
            AnimalSpeciesKind.Gorillo => Gorillo,
            AnimalSpeciesKind.Landbat => Landbat,
            _ => null,
        };

        /// <summary>
        /// Identifies the Kenshi mammal species from body mesh filename and race metadata, excluding backpacks and non-mammals.
        /// </summary>
        public static AnimalSpeciesKind DetectSpecies(string bodyMesh, string raceName, string raceId)
        {
            string mesh = (bodyMesh ?? "").ToLowerInvariant();
            if (mesh.Contains("luggage") || mesh.Contains("bags") || mesh.Contains("backpack"))
                mesh = "";

            if (!string.IsNullOrEmpty(mesh))
            {
                if (mesh.Contains("pack_beast")) return AnimalSpeciesKind.Garru;
                if (mesh.Contains("bull")) return AnimalSpeciesKind.Bull;
                if (mesh.Contains("dog")) return AnimalSpeciesKind.Bonedog;
                if (mesh.Contains("goat")) return AnimalSpeciesKind.Goat;
                if (mesh.Contains("gorilla")) return AnimalSpeciesKind.Gorillo;
                if (mesh.Contains("land_bat") || mesh.Contains("landbat")) return AnimalSpeciesKind.Landbat;
            }

            string meta = ((raceName ?? "") + " " + (raceId ?? "")).ToLowerInvariant();
            if (string.IsNullOrEmpty(meta)) return AnimalSpeciesKind.None;

            if (meta.Contains("crab") || meta.Contains("skimmer") || meta.Contains("beak") || meta.Contains("gutter") ||
                meta.Contains("raptor") || meta.Contains("leviathan") || meta.Contains("turtle") || meta.Contains("spider") ||
                meta.Contains("crimson") || meta.Contains("swamp") || meta.Contains("mechanical"))
                return AnimalSpeciesKind.None;

            if (meta.Contains("garru") || meta.Contains("pack beast")) return AnimalSpeciesKind.Garru;
            if (meta.Contains("bonedog") || meta.Contains("dog") || meta.Contains("wolf") || meta.Contains("hound")) return AnimalSpeciesKind.Bonedog;
            if (meta.Contains("bull") || meta.Contains("cow") || meta.Contains("ox")) return AnimalSpeciesKind.Bull;
            if (meta.Contains("goat")) return AnimalSpeciesKind.Goat;
            if (meta.Contains("gorillo") || meta.Contains("gorilla")) return AnimalSpeciesKind.Gorillo;
            if (meta.Contains("landbat") || meta.Contains("land bat") || meta.Contains("land_bat")) return AnimalSpeciesKind.Landbat;

            return AnimalSpeciesKind.None;
        }
    }
}

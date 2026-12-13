// TimeLight Mammal Dung and Slobber: diet classification, inventory food sensing, and multi-color dung palettes.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Numerics;

namespace TimeLightAnimalDung
{
    public enum DungDietKind
    {
        ClassicStraw = 0,
        CactusGreen = 1,
        CarnivoreCrimson = 2,
        FoulToxic = 3,
        DesertOchre = 4,
        BloodrumBurgundy = 5,
        AshCharcoal = 6,
        GohanGold = 7,
    }

    internal readonly struct DungPalette
    {
        public readonly DungDietKind Kind;
        public readonly string Key;
        public readonly string Label;
        public readonly Vector3 BaseLinear;
        public readonly Vector3 FleckLinear;
        public readonly float SteamTintMix;

        public DungPalette(
            DungDietKind kind,
            string key,
            string label,
            Vector3 baseLinear,
            Vector3 fleckLinear,
            float steamTintMix)
        {
            Kind = kind;
            Key = key;
            Label = label;
            BaseLinear = baseLinear;
            FleckLinear = fleckLinear;
            SteamTintMix = steamTintMix;
        }
    }

    /// <summary>
    /// Maps real in-game Kenshi carried/eaten foods, biome location, and species feeding habits into vivid dung color palettes.
    /// </summary>
    public static class AnimalDiet
    {
        public static readonly string[] DietKeys =
        {
            "auto",
            "straw",
            "green",
            "meat",
            "foul",
            "ochre",
            "bloodrum",
            "ash",
            "gohan",
        };

        private static readonly DungPalette[] Palettes =
        {
            new(DungDietKind.ClassicStraw, "straw", "Wheatstraw & Flour",
                new Vector3(0.24f, 0.165f, 0.075f), new Vector3(0.58f, 0.44f, 0.18f), 0.08f),

            new(DungDietKind.CactusGreen, "green", "Cactus, Greenfruit & Hemp",
                new Vector3(0.155f, 0.215f, 0.068f), new Vector3(0.44f, 0.49f, 0.16f), 0.26f),

            new(DungDietKind.CarnivoreCrimson, "meat", "Raw Meat, Dried Meat & Limbs",
                new Vector3(0.24f, 0.082f, 0.064f), new Vector3(0.72f, 0.66f, 0.54f), 0.20f),

            new(DungDietKind.FoulToxic, "foul", "Foul Raw Meat & Swamp Bile",
                new Vector3(0.215f, 0.235f, 0.055f), new Vector3(0.56f, 0.56f, 0.14f), 0.45f),

            new(DungDietKind.DesertOchre, "ochre", "Dustwich, Bread & Dried Fish",
                new Vector3(0.37f, 0.225f, 0.084f), new Vector3(0.66f, 0.50f, 0.24f), 0.14f),

            new(DungDietKind.BloodrumBurgundy, "bloodrum", "Bloodrum, Grog & Hashish",
                new Vector3(0.28f, 0.088f, 0.125f), new Vector3(0.62f, 0.24f, 0.28f), 0.30f),

            new(DungDietKind.AshCharcoal, "ash", "Ashlands Soot & Charcoal",
                new Vector3(0.105f, 0.105f, 0.115f), new Vector3(0.54f, 0.52f, 0.48f), 0.18f),

            new(DungDietKind.GohanGold, "gohan", "Gohan, Foodcube & Cooked Veg",
                new Vector3(0.36f, 0.265f, 0.062f), new Vector3(0.84f, 0.70f, 0.16f), 0.16f),
        };

        internal static DungPalette GetPalette(DungDietKind kind)
        {
            int idx = (int)kind;
            if ((uint)idx >= (uint)Palettes.Length) idx = 0;
            return Palettes[idx];
        }

        public static DungDietKind DefaultShowcaseDiet(AnimalSpeciesKind species) => species switch
        {
            AnimalSpeciesKind.Garru => DungDietKind.GohanGold,
            AnimalSpeciesKind.Bull => DungDietKind.CactusGreen,
            AnimalSpeciesKind.Bonedog => DungDietKind.CarnivoreCrimson,
            AnimalSpeciesKind.Goat => DungDietKind.BloodrumBurgundy,
            AnimalSpeciesKind.Gorillo => DungDietKind.FoulToxic,
            AnimalSpeciesKind.Landbat => DungDietKind.DesertOchre,
            _ => DungDietKind.ClassicStraw,
        };

        public static bool TryParseDiet(string raw, out bool isAuto, out DungDietKind kind)
        {
            isAuto = false;
            kind = DungDietKind.ClassicStraw;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            string key = raw.Trim().ToLowerInvariant();
            switch (key)
            {
                case "auto":
                    isAuto = true;
                    return true;
                case "straw":
                case "wheatstraw":
                case "brown":
                case "hay":
                    kind = DungDietKind.ClassicStraw;
                    return true;
                case "green":
                case "cactus":
                case "greenfruit":
                case "hemp":
                case "chewsticks":
                case "flora":
                    kind = DungDietKind.CactusGreen;
                    return true;
                case "meat":
                case "crimson":
                case "red":
                case "bone":
                    kind = DungDietKind.CarnivoreCrimson;
                    return true;
                case "foul":
                case "toxic":
                case "bile":
                case "swamp":
                    kind = DungDietKind.FoulToxic;
                    return true;
                case "ochre":
                case "dustwich":
                case "dust":
                case "orange":
                case "bread":
                case "fish":
                    kind = DungDietKind.DesertOchre;
                    return true;
                case "bloodrum":
                case "grog":
                case "sake":
                case "hashish":
                case "berry":
                case "burgundy":
                case "purple":
                case "rum":
                    kind = DungDietKind.BloodrumBurgundy;
                    return true;
                case "ash":
                case "black":
                case "charcoal":
                case "soot":
                    kind = DungDietKind.AshCharcoal;
                    return true;
                case "gohan":
                case "foodcube":
                case "ration":
                case "corn":
                case "gold":
                case "golden":
                case "yellow":
                    kind = DungDietKind.GohanGold;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Classifies real Kenshi food/item record or display names into a matching dung pigment palette.
        /// </summary>
        public static DungDietKind? ClassifyFoodItem(string recordOrName)
        {
            if (string.IsNullOrWhiteSpace(recordOrName)) return null;
            string s = recordOrName.ToLowerInvariant();

            if (s.Contains("foul raw meat") || s.Contains("foul") || s.Contains("swamp"))
                return DungDietKind.FoulToxic;

            if (s.Contains("bloodrum") || s.Contains("grog") || s.Contains("sake") || s.Contains("hashish") || s.Contains("hash") || s.Contains("rum"))
                return DungDietKind.BloodrumBurgundy;

            if (s.Contains("cactus") || s.Contains("greenfruit") || s.Contains("hemp") || s.Contains("riceweed") || s.Contains("chewstick") || s.Contains("cooked vegetable"))
                return DungDietKind.CactusGreen;

            if (s.Contains("raw meat") || s.Contains("dried meat") || s.Contains("meatwrap") || s.Contains("meat") || s.Contains("severed") || s.Contains("limb") || s.Contains("arm") || s.Contains("leg") || s.Contains("gristle"))
                return DungDietKind.CarnivoreCrimson;

            if (s.Contains("dustwich") || s.Contains("bread") || s.Contains("dried fish") || s.Contains("fish"))
                return DungDietKind.DesertOchre;

            if (s.Contains("gohan") || s.Contains("foodcube") || s.Contains("ration"))
                return DungDietKind.GohanGold;

            if (s.Contains("wheatstraw") || s.Contains("straw") || s.Contains("flour"))
                return DungDietKind.ClassicStraw;

            if (s.Contains("ash") || s.Contains("soot") || s.Contains("char"))
                return DungDietKind.AshCharcoal;

            return null;
        }

        /// <summary>
        /// Deterministically selects a vivid diet palette using recently eaten food, pack food, species habits, and Kenshi region.
        /// </summary>
        public static DungDietKind SelectDiet(
            AnimalSpeciesKind species,
            DungDietKind? lastEaten,
            DungDietKind? carriedFood,
            Vector3 worldPos,
            uint deterministicSalt,
            bool dietColorsEnabled,
            float variety,
            string forcedDiet)
        {
            if (!dietColorsEnabled || variety <= 0.01f)
                return DungDietKind.ClassicStraw;

            if (TryParseDiet(forcedDiet, out bool isAuto, out var explicitKind) && !isAuto)
                return explicitKind;

            uint roll = MixHash((uint)species, (uint)MathF.Round(worldPos.X * 0.1f) ^ (uint)MathF.Round(worldPos.Z * 0.1f), deterministicSalt);
            float u = (roll & 0x00FFFFFFu) / (float)0x01000000u;

            if (lastEaten.HasValue && (variety <= 1.15f || u < 0.85f))
                return lastEaten.Value;

            if (carriedFood.HasValue && (variety <= 1.15f || u < 0.78f))
                return carriedFood.Value;

            if (variety < 0.99f && u > variety)
                return DungDietKind.ClassicStraw;

            if (worldPos.Z > 38000f && worldPos.X > 18000f && u < 0.42f)
                return DungDietKind.AshCharcoal;
            if (worldPos.X > -22000f && worldPos.X < 18000f && worldPos.Z > 12000f && worldPos.Z < 42000f && u < 0.36f)
                return DungDietKind.FoulToxic;

            return species switch
            {
                AnimalSpeciesKind.Bonedog => PickFromTable(u,
                    (0.36f, DungDietKind.CarnivoreCrimson),
                    (0.58f, DungDietKind.FoulToxic),
                    (0.74f, DungDietKind.ClassicStraw),
                    (0.88f, DungDietKind.BloodrumBurgundy),
                    (1.01f, DungDietKind.AshCharcoal)),

                AnimalSpeciesKind.Bull => PickFromTable(u,
                    (0.32f, DungDietKind.CactusGreen),
                    (0.60f, DungDietKind.ClassicStraw),
                    (0.82f, DungDietKind.GohanGold),
                    (1.01f, DungDietKind.DesertOchre)),

                AnimalSpeciesKind.Goat => PickFromTable(u,
                    (0.34f, DungDietKind.CactusGreen),
                    (0.60f, DungDietKind.BloodrumBurgundy),
                    (0.82f, DungDietKind.GohanGold),
                    (1.01f, DungDietKind.DesertOchre)),

                AnimalSpeciesKind.Garru => PickFromTable(u,
                    (0.30f, DungDietKind.ClassicStraw),
                    (0.58f, DungDietKind.CactusGreen),
                    (0.82f, DungDietKind.DesertOchre),
                    (1.01f, DungDietKind.GohanGold)),

                AnimalSpeciesKind.Gorillo => PickFromTable(u,
                    (0.30f, DungDietKind.BloodrumBurgundy),
                    (0.56f, DungDietKind.CarnivoreCrimson),
                    (0.80f, DungDietKind.CactusGreen),
                    (1.01f, DungDietKind.FoulToxic)),

                AnimalSpeciesKind.Landbat => PickFromTable(u,
                    (0.34f, DungDietKind.FoulToxic),
                    (0.66f, DungDietKind.CarnivoreCrimson),
                    (0.84f, DungDietKind.BloodrumBurgundy),
                    (1.01f, DungDietKind.AshCharcoal)),

                _ => DungDietKind.ClassicStraw,
            };
        }

        private static DungDietKind PickFromTable(float u, params (float Cutoff, DungDietKind Kind)[] bins)
        {
            for (int i = 0; i < bins.Length; i++)
            {
                if (u <= bins[i].Cutoff) return bins[i].Kind;
            }
            return bins[^1].Kind;
        }

        public static uint MixHash(uint a, uint b, uint c)
        {
            unchecked
            {
                uint h = a * 0x9E3779B9u ^ b * 0x85EBCA6Bu ^ c * 0xC2B2AE35u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}

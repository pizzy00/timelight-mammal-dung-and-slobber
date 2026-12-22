// TimeLight Animal Dung and Slobber: configuration, presets, and JSON persistence.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace TimeLightAnimalDung
{
    public sealed class AnimalDungConfigData
    {
        public bool On { get; set; } = true;
        public string Preset { get; set; } = "natural";

        // Species toggles (all Kenshi mammals enabled by default).
        public bool GarruEnabled { get; set; } = true;
        public bool BonedogEnabled { get; set; } = true;
        public bool BullEnabled { get; set; } = true;
        public bool GoatEnabled { get; set; } = true;
        public bool GorilloEnabled { get; set; } = true;
        public bool LandbatEnabled { get; set; } = true;

        // Mouth & saliva shader tuning.
        public float WetnessStrength { get; set; } = 1.0f;
        public float StrandThickness { get; set; } = 1.0f;
        public float DroolLength { get; set; } = 1.0f;
        public float DripRate { get; set; } = 1.0f;
        public float GlistenIntensity { get; set; } = 1.15f;
        public float RefractionStrength { get; set; } = 1.0f;
        public float FrothyOpacity { get; set; } = 0.24f;
        public float SwayAmount { get; set; } = 1.0f;
        public float MaxDistance { get; set; } = 220.0f;
        public bool SunGlisten { get; set; } = true;
        public bool LightGlisten { get; set; } = true;

        // Muscle & body sweat settings.
        public bool BodySweatEnabled { get; set; } = true;
        public float SweatIntensity { get; set; } = 1.0f;
        public float SweatGlisten { get; set; } = 1.15f;
        public float SweatBeads { get; set; } = 1.0f;
        public float SweatDarkening { get; set; } = 0.85f;

        // Species dung & diet-color settings.
        public bool DungEnabled { get; set; } = true;
        public float DungIntervalSec { get; set; } = 600.0f;
        public float DungScale { get; set; } = 1.0f;
        public float DungLifetimeSec { get; set; } = 600.0f;
        public bool DungSteam { get; set; } = true;
        public bool DungFlies { get; set; } = true;
        public bool DietColorsEnabled { get; set; } = true;
        public float DietColorVariety { get; set; } = 1.0f;
        public string ForcedDiet { get; set; } = "auto";

        // Live dynamic 3D sound effects.
        public bool SoundEffectsEnabled { get; set; } = true;
        public bool DungSoundEnabled { get; set; } = false;
        public float SoundVolume { get; set; } = 1.0f;

        public bool IsSpeciesEnabled(AnimalSpeciesKind kind) => kind switch
        {
            AnimalSpeciesKind.Garru => GarruEnabled,
            AnimalSpeciesKind.Bonedog => BonedogEnabled,
            AnimalSpeciesKind.Bull => BullEnabled,
            AnimalSpeciesKind.Goat => GoatEnabled,
            AnimalSpeciesKind.Gorillo => GorilloEnabled,
            AnimalSpeciesKind.Landbat => LandbatEnabled,
            _ => false,
        };

        public AnimalDungConfigData Clone() => (AnimalDungConfigData)MemberwiseClone();

        public void Clamp()
        {
            Preset = string.IsNullOrWhiteSpace(Preset) ? "natural" : Preset.Trim().ToLowerInvariant();
            if (!AnimalDiet.TryParseDiet(ForcedDiet, out _, out _))
                ForcedDiet = "auto";
            else
                ForcedDiet = ForcedDiet.Trim().ToLowerInvariant();

            WetnessStrength = Math.Clamp(WetnessStrength, 0f, 2.0f);
            StrandThickness = Math.Clamp(StrandThickness, 0.4f, 2.5f);
            DroolLength = Math.Clamp(DroolLength, 0.3f, 2.5f);
            DripRate = Math.Clamp(DripRate, 0.2f, 2.5f);
            GlistenIntensity = Math.Clamp(GlistenIntensity, 0.2f, 2.5f);
            RefractionStrength = Math.Clamp(RefractionStrength, 0f, 2.0f);
            FrothyOpacity = Math.Clamp(FrothyOpacity, 0f, 1.0f);
            SwayAmount = Math.Clamp(SwayAmount, 0f, 2.0f);
            MaxDistance = Math.Clamp(MaxDistance, 60f, 400f);
            SweatIntensity = Math.Clamp(SweatIntensity, 0f, 2.0f);
            SweatGlisten = Math.Clamp(SweatGlisten, 0.2f, 2.5f);
            SweatBeads = Math.Clamp(SweatBeads, 0f, 2.0f);
            SweatDarkening = Math.Clamp(SweatDarkening, 0f, 1.5f);
            DungIntervalSec = Math.Clamp(DungIntervalSec, 60f, 3600f);
            DungScale = Math.Clamp(DungScale, 0.4f, 2.0f);
            DungLifetimeSec = Math.Clamp(DungLifetimeSec, 30f, 3600f);
            DietColorVariety = Math.Clamp(DietColorVariety, 0f, 2.0f);
            SoundVolume = Math.Clamp(SoundVolume, 0f, 2.0f);
        }
    }

    internal static class AnimalDungConfig
    {
        public const string Version = "1.0.5";
        public const string ConfigFileName = "animal_dung_config.json";
        public static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

        public static readonly string[] PresetNames =
        {
            "natural",
            "subtle",
            "heavy",
            "cinematic"
        };

        private static readonly object Sync = new();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        private static AnimalDungConfigData _current = new();
        private static string _modFolder = "";

        public static AnimalDungConfigData Current
        {
            get
            {
                lock (Sync)
                {
                    return _current;
                }
            }
        }

        public static string ModFolder => _modFolder;

        public static AnimalDungConfigData Snapshot()
        {
            lock (Sync)
            {
                return _current.Clone();
            }
        }

        public static void Replace(AnimalDungConfigData next)
        {
            if (next == null) return;
            var copy = next.Clone();
            copy.Clamp();
            lock (Sync)
            {
                _current = copy;
            }
        }

        public static void Initialize(string modFolder)
        {
            _modFolder = modFolder ?? "";
            Load();
        }

        public static bool Load()
        {
            if (string.IsNullOrEmpty(_modFolder)) return false;
            string path = Path.Combine(_modFolder, ConfigFileName);
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return false;
                var loaded = JsonSerializer.Deserialize<AnimalDungConfigData>(json, JsonOptions);
                if (loaded == null) return false;
                loaded.Clamp();
                lock (Sync)
                {
                    _current = loaded;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool Save()
        {
            if (string.IsNullOrEmpty(_modFolder)) return false;
            try
            {
                Directory.CreateDirectory(_modFolder);
                string path = Path.Combine(_modFolder, ConfigFileName);
                string tmp = path + ".tmp";
                string json = JsonSerializer.Serialize(Snapshot(), JsonOptions) + Environment.NewLine;
                File.WriteAllText(tmp, json, Utf8NoBom);
                File.Move(tmp, path, overwrite: true);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool ApplyPreset(string presetName)
        {
            if (string.IsNullOrWhiteSpace(presetName)) return false;
            string key = presetName.Trim().ToLowerInvariant();
            var cfg = Snapshot();

            switch (key)
            {
                case "natural":
                    cfg.Preset = "natural";
                    cfg.WetnessStrength = 1.0f;
                    cfg.StrandThickness = 1.0f;
                    cfg.DroolLength = 1.0f;
                    cfg.DripRate = 1.0f;
                    cfg.GlistenIntensity = 1.15f;
                    cfg.RefractionStrength = 1.0f;
                    cfg.FrothyOpacity = 0.24f;
                    cfg.SwayAmount = 1.0f;
                    cfg.SweatIntensity = 1.0f;
                    cfg.SweatGlisten = 1.15f;
                    cfg.SweatBeads = 1.0f;
                    cfg.SweatDarkening = 0.85f;
                    cfg.DungScale = 1.0f;
                    break;

                case "subtle":
                    cfg.Preset = "subtle";
                    cfg.WetnessStrength = 0.65f;
                    cfg.StrandThickness = 0.68f;
                    cfg.DroolLength = 0.62f;
                    cfg.DripRate = 0.65f;
                    cfg.GlistenIntensity = 0.85f;
                    cfg.RefractionStrength = 0.75f;
                    cfg.FrothyOpacity = 0.14f;
                    cfg.SwayAmount = 0.75f;
                    cfg.SweatIntensity = 0.65f;
                    cfg.SweatGlisten = 0.85f;
                    cfg.SweatBeads = 0.60f;
                    cfg.SweatDarkening = 0.55f;
                    cfg.DungScale = 0.80f;
                    break;

                case "heavy":
                    cfg.Preset = "heavy";
                    cfg.WetnessStrength = 1.45f;
                    cfg.StrandThickness = 1.48f;
                    cfg.DroolLength = 1.55f;
                    cfg.DripRate = 1.55f;
                    cfg.GlistenIntensity = 1.45f;
                    cfg.RefractionStrength = 1.25f;
                    cfg.FrothyOpacity = 0.36f;
                    cfg.SwayAmount = 1.25f;
                    cfg.SweatIntensity = 1.45f;
                    cfg.SweatGlisten = 1.50f;
                    cfg.SweatBeads = 1.45f;
                    cfg.SweatDarkening = 1.15f;
                    cfg.DungScale = 1.25f;
                    break;

                case "cinematic":
                    cfg.Preset = "cinematic";
                    cfg.WetnessStrength = 1.35f;
                    cfg.StrandThickness = 1.22f;
                    cfg.DroolLength = 1.32f;
                    cfg.DripRate = 1.20f;
                    cfg.GlistenIntensity = 1.85f;
                    cfg.RefractionStrength = 1.55f;
                    cfg.FrothyOpacity = 0.30f;
                    cfg.SwayAmount = 1.10f;
                    cfg.SweatIntensity = 1.30f;
                    cfg.SweatGlisten = 1.85f;
                    cfg.SweatBeads = 1.35f;
                    cfg.SweatDarkening = 1.00f;
                    cfg.DungScale = 1.10f;
                    break;

                default:
                    return false;
            }

            Replace(cfg);
            return true;
        }
    }
}

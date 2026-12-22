// TimeLight Animal Dung and Slobber: in-game Settings > Mods UI registration.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    public sealed class AnimalDungModSettings
    {
        [Setting("Mammal Dung & Slobber enabled", Hint = "Enable glistening mouth slobber, swaying drool ropes, muscle body sweat, species dung piles with Kenshi diet colors, and 3D audio on Kenshi mammals")]
        public bool On { get; set; } = true;

        [Setting("Preset", Hint = "Quick balance presets for wet sheen, strand thickness, drool length, and HDR glisten",
            Options = new[] { "natural", "subtle", "heavy", "cinematic", "custom" })]
        public string Preset { get; set; } = "natural";

        [Setting("Bonedogs & Wolves", Hint = "Enable slobber, body sweat, and coiled carnivore dung piles on Bonedogs and wolves", SubGroup = "Animals")]
        public bool BonedogEnabled { get; set; } = true;

        [Setting("Bulls (Wild, Pack, Domestic)", Hint = "Enable slobber, body sweat, and layered cow-patty dung piles on Bulls", SubGroup = "Animals")]
        public bool BullEnabled { get; set; } = true;

        [Setting("Garrus", Hint = "Enable slobber, body sweat, and horse-style tail-tip dung piles on Garrus (automatically yields if standalone TimeLightGarruSaliva is active)", SubGroup = "Animals")]
        public bool GarruEnabled { get; set; } = true;

        [Setting("Goats", Hint = "Enable subtle drool, body sweat, and clustered pellet dung piles on Goats", SubGroup = "Animals")]
        public bool GoatEnabled { get; set; } = true;

        [Setting("Gorillos", Hint = "Enable heavy slobber, muscle sweat, and omnivore dung mounds on Gorillos", SubGroup = "Animals")]
        public bool GorilloEnabled { get; set; } = true;

        [Setting("Landbats", Hint = "Enable slobber, sweat, and dung piles on Landbats", SubGroup = "Animals")]
        public bool LandbatEnabled { get; set; } = true;

        [Setting("Diet-based dung colors", Hint = "Tint dung piles dynamically from eaten/carried Kenshi foods, species diet, and biome (wheatstraw brown, cactus/greenfruit olive green, raw meat & limb crimson, foul meat bile green, dustwich desert ochre, bloodrum/grog burgundy, Ashlands soot, gohan/foodcube gold)", SubGroup = "Species Dung & Diet")]
        public bool DietColorsEnabled { get; set; } = true;

        [Setting("Diet palette lock", Hint = "Keep 'auto' to pick colors from what each mammal eats/carries and its biome, or lock one Kenshi diet palette",
            Options = new[] { "auto", "straw", "green", "meat", "foul", "ochre", "bloodrum", "ash", "gohan" }, SubGroup = "Species Dung & Diet")]
        public string ForcedDiet { get; set; } = "auto";

        [Setting("Diet color variety", Hint = "How freely wild animals vary across colorful diet palettes (0 = classic brown, 1 = natural diet mix, 2 = vivid variety)", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Species Dung & Diet")]
        public float DietColorVariety { get; set; } = 1.0f;

        [Setting("Animal dung piles enabled", Hint = "Infrequently drop species-shaped dung piles with rising steam and desert flies", SubGroup = "Species Dung & Diet")]
        public bool DungEnabled { get; set; } = true;

        [Setting("Average dump interval (sec)", Hint = "Average game-time seconds between dumps per mammal (default 600s = infrequent)", Min = 60.0, Max = 3600.0, Step = 30.0, SubGroup = "Species Dung & Diet")]
        public float DungIntervalSec { get; set; } = 600.0f;

        [Setting("Dung pile scale", Hint = "Size multiplier for dung piles (proportional to species & animal scale)", Min = 0.4, Max = 2.0, Step = 0.05, SubGroup = "Species Dung & Diet")]
        public float DungScale { get; set; } = 1.0f;

        [Setting("Dung pile lifetime (sec)", Hint = "How long each dung pile remains before weathering away", Min = 30.0, Max = 3600.0, Step = 30.0, SubGroup = "Species Dung & Diet")]
        public float DungLifetimeSec { get; set; } = 600.0f;

        [Setting("Fresh dung steam wisps", Hint = "Rising warm mist wisps over freshly dropped dung piles", SubGroup = "Species Dung & Diet")]
        public bool DungSteam { get; set; } = true;

        [Setting("Dung flies", Hint = "Attract buzzing desert flies to lingering dung piles", SubGroup = "Species Dung & Diet")]
        public bool DungFlies { get; set; } = true;

        [Setting("Wetness sheen strength", Hint = "Wet darkening and specular sheen across animal lips, muzzle, and chin", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Mouth & Slobber")]
        public float WetnessStrength { get; set; } = 1.0f;

        [Setting("Strand thickness", Hint = "Thickness of jaw-to-jaw saliva bridges, dangling drool ropes, and droplets", Min = 0.4, Max = 2.5, Step = 0.05, SubGroup = "Mouth & Slobber")]
        public float StrandThickness { get; set; } = 1.0f;

        [Setting("Drool rope length", Hint = "Maximum hang length of swaying gravity-draped saliva ropes beneath the jaw and chin", Min = 0.3, Max = 2.5, Step = 0.05, SubGroup = "Mouth & Slobber")]
        public float DroolLength { get; set; } = 1.0f;

        [Setting("Drip rate", Hint = "Speed of sliding saliva beads, meniscus swelling, pinch-off, and falling droplets", Min = 0.2, Max = 2.5, Step = 0.05, SubGroup = "Mouth & Slobber")]
        public float DripRate { get; set; } = 1.0f;

        [Setting("Glisten intensity", Hint = "HDR sun, sky, and torch specular highlight brightness on wet saliva", Min = 0.2, Max = 2.5, Step = 0.05, SubGroup = "Optics & Motion")]
        public float GlistenIntensity { get; set; } = 1.15f;

        [Setting("Refraction strength", Hint = "Screen-space background refraction and prism dispersion through translucent saliva strands", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Optics & Motion")]
        public float RefractionStrength { get; set; } = 1.0f;

        [Setting("Frothy saliva opacity", Hint = "Milky translucent saliva body tint and backlit sun scatter inside strands and drops", Min = 0.0, Max = 1.0, Step = 0.02, SubGroup = "Optics & Motion")]
        public float FrothyOpacity { get; set; } = 0.24f;

        [Setting("Sun glisten", Hint = "Reflect sunlight and sky Fresnel off wet mouths and saliva strands", SubGroup = "Optics & Motion")]
        public bool SunGlisten { get; set; } = true;

        [Setting("Torch and lamp glisten", Hint = "Reflect nearby campfires, torches, and lamps off wet mouths and saliva strands", SubGroup = "Optics & Motion")]
        public bool LightGlisten { get; set; } = true;

        [Setting("Sway amount", Hint = "Pendulum sway of hanging drool ropes driven by head movement", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Optics & Motion")]
        public float SwayAmount { get; set; } = 1.0f;

        [Setting("Max render distance", Hint = "Maximum camera distance (world units) at which shaders evaluate", Min = 60.0, Max = 400.0, Step = 10.0, SubGroup = "Optics & Motion")]
        public float MaxDistance { get; set; } = 220.0f;

        [Setting("Muscle & body sweat enabled", Hint = "Enable glistening muscle sweat sheen, patchy heat zones, and trickling sweat beads", SubGroup = "Muscle & Body Sweat")]
        public bool BodySweatEnabled { get; set; } = true;

        [Setting("Sweat coverage intensity", Hint = "Overall strength and spread of muscular sweat", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Muscle & Body Sweat")]
        public float SweatIntensity { get; set; } = 1.0f;

        [Setting("Sweat glisten", Hint = "Specular highlight intensity of damp sweaty muscle bellies and veins", Min = 0.2, Max = 2.5, Step = 0.05, SubGroup = "Muscle & Body Sweat")]
        public float SweatGlisten { get; set; } = 1.15f;

        [Setting("Sweat beads & rivulets", Hint = "Strength of animated gravity-trickling sweat beads on shoulders and neck", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Muscle & Body Sweat")]
        public float SweatBeads { get; set; } = 1.0f;

        [Setting("Sweat hide darkening", Hint = "How strongly sweaty hide patches darken relative to dry skin", Min = 0.0, Max = 1.5, Step = 0.05, SubGroup = "Muscle & Body Sweat")]
        public float SweatDarkening { get; set; } = 0.85f;

        [Setting("Dynamic sound effects enabled", Hint = "Enable live 3D procedural mouth slobber and buzzing fly audio", SubGroup = "Sound Effects")]
        public bool SoundEffectsEnabled { get; set; } = true;

        [Setting("Poop drop sound effects", Hint = "Play 3D manure drop sound effects when animals poop (off by default; visual dung piles, steam, flies, and slobber stay on)", SubGroup = "Sound Effects")]
        public bool DungSoundEnabled { get; set; } = false;

        [Setting("Sound effects volume", Hint = "Master volume multiplier for procedural slobber and buzzing fly audio", Min = 0.0, Max = 2.0, Step = 0.05, SubGroup = "Sound Effects")]
        public float SoundVolume { get; set; } = 1.0f;
    }

    internal static class AnimalDungOptions
    {
        private static AnimalDungModSettings _settings;
        private static ModSettingsGroup _group;
        private static bool _syncing;

        public static void Start(ModContext context)
        {
            // Keep automated capture settings separate from the player's species choices.
            string capture = System.Environment.GetEnvironmentVariable("TIMELIGHT_VR_SIM_SETTINGS_DIR");
            AnimalDungConfig.Initialize(string.IsNullOrEmpty(capture) ? context.Folder : capture);
            _settings = new AnimalDungModSettings();
            SyncFromConfig();

            _group = context.AddSettings(_settings);
            _group.Changed += s => OnSettingChanged(s.Key);
        }

        public static void SyncFromConfig()
        {
            if (_settings == null) return;
            _syncing = true;
            try
            {
                var cfg = AnimalDungConfig.Current;
                _settings.On = cfg.On;
                _settings.Preset = cfg.Preset;
                _settings.GarruEnabled = cfg.GarruEnabled;
                _settings.BonedogEnabled = cfg.BonedogEnabled;
                _settings.BullEnabled = cfg.BullEnabled;
                _settings.GoatEnabled = cfg.GoatEnabled;
                _settings.GorilloEnabled = cfg.GorilloEnabled;
                _settings.LandbatEnabled = cfg.LandbatEnabled;
                _settings.DietColorsEnabled = cfg.DietColorsEnabled;
                _settings.ForcedDiet = cfg.ForcedDiet;
                _settings.DietColorVariety = cfg.DietColorVariety;
                _settings.WetnessStrength = cfg.WetnessStrength;
                _settings.StrandThickness = cfg.StrandThickness;
                _settings.DroolLength = cfg.DroolLength;
                _settings.DripRate = cfg.DripRate;
                _settings.GlistenIntensity = cfg.GlistenIntensity;
                _settings.RefractionStrength = cfg.RefractionStrength;
                _settings.FrothyOpacity = cfg.FrothyOpacity;
                _settings.SunGlisten = cfg.SunGlisten;
                _settings.LightGlisten = cfg.LightGlisten;
                _settings.SwayAmount = cfg.SwayAmount;
                _settings.MaxDistance = cfg.MaxDistance;
                _settings.BodySweatEnabled = cfg.BodySweatEnabled;
                _settings.SweatIntensity = cfg.SweatIntensity;
                _settings.SweatGlisten = cfg.SweatGlisten;
                _settings.SweatBeads = cfg.SweatBeads;
                _settings.SweatDarkening = cfg.SweatDarkening;
                _settings.DungEnabled = cfg.DungEnabled;
                _settings.DungIntervalSec = cfg.DungIntervalSec;
                _settings.DungScale = cfg.DungScale;
                _settings.DungLifetimeSec = cfg.DungLifetimeSec;
                _settings.DungSteam = cfg.DungSteam;
                _settings.DungFlies = cfg.DungFlies;
                _settings.SoundEffectsEnabled = cfg.SoundEffectsEnabled;
                _settings.DungSoundEnabled = cfg.DungSoundEnabled;
                _settings.SoundVolume = cfg.SoundVolume;
            }
            finally
            {
                _syncing = false;
            }
        }

        private static void OnSettingChanged(string key)
        {
            if (_syncing || _settings == null) return;
            var cfg = AnimalDungConfig.Snapshot();

            switch (key)
            {
                case nameof(AnimalDungModSettings.On): cfg.On = _settings.On; break;
                case nameof(AnimalDungModSettings.Preset):
                    if (_settings.Preset != "custom" && AnimalDungConfig.ApplyPreset(_settings.Preset))
                    {
                        SyncFromConfig();
                        AnimalDungConfig.Save();
                        return;
                    }
                    break;
                case nameof(AnimalDungModSettings.GarruEnabled): cfg.GarruEnabled = _settings.GarruEnabled; break;
                case nameof(AnimalDungModSettings.BonedogEnabled): cfg.BonedogEnabled = _settings.BonedogEnabled; break;
                case nameof(AnimalDungModSettings.BullEnabled): cfg.BullEnabled = _settings.BullEnabled; break;
                case nameof(AnimalDungModSettings.GoatEnabled): cfg.GoatEnabled = _settings.GoatEnabled; break;
                case nameof(AnimalDungModSettings.GorilloEnabled): cfg.GorilloEnabled = _settings.GorilloEnabled; break;
                case nameof(AnimalDungModSettings.LandbatEnabled): cfg.LandbatEnabled = _settings.LandbatEnabled; break;
                case nameof(AnimalDungModSettings.DietColorsEnabled): cfg.DietColorsEnabled = _settings.DietColorsEnabled; break;
                case nameof(AnimalDungModSettings.ForcedDiet): cfg.ForcedDiet = _settings.ForcedDiet; break;
                case nameof(AnimalDungModSettings.DietColorVariety): cfg.DietColorVariety = _settings.DietColorVariety; break;
                case nameof(AnimalDungModSettings.WetnessStrength): cfg.WetnessStrength = _settings.WetnessStrength; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.StrandThickness): cfg.StrandThickness = _settings.StrandThickness; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.DroolLength): cfg.DroolLength = _settings.DroolLength; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.DripRate): cfg.DripRate = _settings.DripRate; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.GlistenIntensity): cfg.GlistenIntensity = _settings.GlistenIntensity; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.RefractionStrength): cfg.RefractionStrength = _settings.RefractionStrength; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.FrothyOpacity): cfg.FrothyOpacity = _settings.FrothyOpacity; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.SunGlisten): cfg.SunGlisten = _settings.SunGlisten; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.LightGlisten): cfg.LightGlisten = _settings.LightGlisten; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.SwayAmount): cfg.SwayAmount = _settings.SwayAmount; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.MaxDistance): cfg.MaxDistance = _settings.MaxDistance; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.BodySweatEnabled): cfg.BodySweatEnabled = _settings.BodySweatEnabled; break;
                case nameof(AnimalDungModSettings.SweatIntensity): cfg.SweatIntensity = _settings.SweatIntensity; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.SweatGlisten): cfg.SweatGlisten = _settings.SweatGlisten; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.SweatBeads): cfg.SweatBeads = _settings.SweatBeads; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.SweatDarkening): cfg.SweatDarkening = _settings.SweatDarkening; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.DungEnabled): cfg.DungEnabled = _settings.DungEnabled; break;
                case nameof(AnimalDungModSettings.DungIntervalSec): cfg.DungIntervalSec = _settings.DungIntervalSec; break;
                case nameof(AnimalDungModSettings.DungScale): cfg.DungScale = _settings.DungScale; cfg.Preset = "custom"; break;
                case nameof(AnimalDungModSettings.DungLifetimeSec): cfg.DungLifetimeSec = _settings.DungLifetimeSec; break;
                case nameof(AnimalDungModSettings.DungSteam): cfg.DungSteam = _settings.DungSteam; break;
                case nameof(AnimalDungModSettings.DungFlies): cfg.DungFlies = _settings.DungFlies; break;
                case nameof(AnimalDungModSettings.SoundEffectsEnabled): cfg.SoundEffectsEnabled = _settings.SoundEffectsEnabled; break;
                case nameof(AnimalDungModSettings.DungSoundEnabled): cfg.DungSoundEnabled = _settings.DungSoundEnabled; break;
                case nameof(AnimalDungModSettings.SoundVolume): cfg.SoundVolume = _settings.SoundVolume; break;
                default: return;
            }

            AnimalDungConfig.Replace(cfg);
            SyncFromConfig();
            AnimalDungConfig.Save();
        }
    }
}

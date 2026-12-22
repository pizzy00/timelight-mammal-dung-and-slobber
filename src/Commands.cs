// TimeLight Mammal Dung and Slobber: official API 4 console command ('animal').
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    public static class Commands
    {
        public const string CommandName = "animal";
        public const string Usage = "animal [status|on|off|sweat [on|off]|dump [all|diet|on|off|clear]|diet [auto|straw|green|meat|foul|ochre|bloodrum|ash|gohan]|species <garru|bonedog|bull|goat|gorillo|landbat> <on|off>|sfx [on|off]|dumpsfx [on|off]|preset <natural|subtle|heavy|cinematic>|set <key> <val>|recaudio <wav|stop>|reset|save|reload|help]";
        public const string Help = "TimeLight Mammal Dung and Slobber: multi-mammal slobber, muscle sweat, species-shaped dung with Kenshi food diet colors and flies, and live 3D procedural SFX.";

        public static void Register(ModContext context)
        {
            context.AddConsoleCommand(CommandName, Usage, Help, ctx => Run(ctx.Arguments).Text);
        }

        private static bool TryBool(string s, out bool val)
        {
            if (s.Equals("on", StringComparison.OrdinalIgnoreCase) || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1")
            {
                val = true;
                return true;
            }
            if (s.Equals("off", StringComparison.OrdinalIgnoreCase) || s.Equals("false", StringComparison.OrdinalIgnoreCase) || s == "0")
            {
                val = false;
                return true;
            }
            val = false;
            return false;
        }

        private static bool TryFloat(string s, out float val)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out val) && float.IsFinite(val);
        }

        public static (bool Ok, string Text) Run(IReadOnlyList<string> args)
        {
            try
            {
                if (args == null || args.Count == 0 || args[0].Equals("status", StringComparison.OrdinalIgnoreCase))
                    return (true, AnimalDungRuntime.StatusJson());

                string verb = args[0].Trim().ToLowerInvariant();
                var cfg = AnimalDungConfig.Snapshot();

                switch (verb)
                {
                    case "on":
                        cfg.On = true;
                        Commit(cfg);
                        return (true, "animal ON (preset=" + AnimalDungConfig.Current.Preset + ")");

                    case "off":
                        cfg.On = false;
                        Commit(cfg);
                        return (true, "animal OFF");

                    case "sweat":
                        if (args.Count < 2)
                            return (true, "animal sweat=" + (cfg.BodySweatEnabled ? "ON" : "OFF"));
                        if (!TryBool(args[1], out bool swVal))
                            return (false, "usage: animal sweat [on|off]");
                        cfg.BodySweatEnabled = swVal;
                        Commit(cfg);
                        return (true, "animal sweat=" + (cfg.BodySweatEnabled ? "ON" : "OFF"));

                    case "dump":
                        if (args.Count < 2)
                        {
                            return AnimalDungRuntime.TriggerNearestDump(null)
                                ? (true, "animal dump triggered on nearest mammal")
                                : (false, "no drawn mammal nearby to dump");
                        }
                        if (args[1].Equals("all", StringComparison.OrdinalIgnoreCase))
                        {
                            DungDietKind? optDiet = null;
                            if (args.Count >= 3 && AnimalDiet.TryParseDiet(args[2], out bool allAuto, out var allKind) && !allAuto)
                                optDiet = allKind;
                            return AnimalDungRuntime.TriggerAllDumps(optDiet)
                                ? (true, "animal dump triggered on all nearby mammals")
                                : (false, "no drawn mammal nearby to dump");
                        }
                        if (args[1].Equals("clear", StringComparison.OrdinalIgnoreCase))
                        {
                            AnimalDungRuntime.ClearDungPiles();
                            return (true, "animal dung piles cleared");
                        }
                        if (TryBool(args[1], out bool dumpVal))
                        {
                            cfg.DungEnabled = dumpVal;
                            Commit(cfg);
                            return (true, "animal dump=" + (cfg.DungEnabled ? "ON" : "OFF"));
                        }
                        if (AnimalDiet.TryParseDiet(args[1], out bool dAuto, out var dKind))
                        {
                            DungDietKind? explicitDiet = dAuto ? null : dKind;
                            return AnimalDungRuntime.TriggerNearestDump(explicitDiet)
                                ? (true, "animal dump triggered (diet=" + (explicitDiet?.ToString() ?? "auto") + ")")
                                : (false, "no drawn mammal nearby to dump");
                        }
                        return (false, "usage: animal dump [diet|on|off|clear]");

                    case "diet":
                        if (args.Count < 2)
                            return (true, "animal diet=" + cfg.ForcedDiet + " (enabled=" + cfg.DietColorsEnabled + ", variety=" + cfg.DietColorVariety.ToString("0.00", CultureInfo.InvariantCulture) + ")");
                        if (TryBool(args[1], out bool dietOn))
                        {
                            cfg.DietColorsEnabled = dietOn;
                            Commit(cfg);
                            return (true, "animal dietColors=" + (cfg.DietColorsEnabled ? "ON" : "OFF"));
                        }
                        if (!AnimalDiet.TryParseDiet(args[1], out _, out _))
                            return (false, "unknown diet: " + args[1] + " (valid: " + string.Join(", ", AnimalDiet.DietKeys) + ")");
                        cfg.ForcedDiet = args[1].Trim().ToLowerInvariant();
                        Commit(cfg);
                        return (true, "animal forcedDiet=" + cfg.ForcedDiet);

                    case "species":
                        if (args.Count < 3 || !TryBool(args[2], out bool spOn))
                            return (false, "usage: animal species <garru|bonedog|bull|goat|gorillo|landbat> <on|off>");
                        string sp = args[1].Trim().ToLowerInvariant();
                        switch (sp)
                        {
                            case "garru": cfg.GarruEnabled = spOn; break;
                            case "bonedog":
                            case "dog": cfg.BonedogEnabled = spOn; break;
                            case "bull":
                            case "ox": cfg.BullEnabled = spOn; break;
                            case "goat": cfg.GoatEnabled = spOn; break;
                            case "gorillo":
                            case "gorilla": cfg.GorilloEnabled = spOn; break;
                            case "landbat":
                            case "land_bat": cfg.LandbatEnabled = spOn; break;
                            default: return (false, "unknown species: " + args[1]);
                        }
                        Commit(cfg);
                        return (true, "animal species " + sp + "=" + (spOn ? "ON" : "OFF"));

                    case "sfx":
                        if (args.Count < 2)
                            return (true, "animal sfx=" + (cfg.SoundEffectsEnabled ? "ON" : "OFF"));
                        if (!TryBool(args[1], out bool sfxVal))
                            return (false, "usage: animal sfx [on|off]");
                        cfg.SoundEffectsEnabled = sfxVal;
                        Commit(cfg);
                        return (true, "animal sfx=" + (cfg.SoundEffectsEnabled ? "ON" : "OFF"));

                    case "dumpsfx":
                        if (args.Count < 2)
                            return (true, "animal dumpsfx=" + (cfg.DungSoundEnabled ? "ON" : "OFF"));
                        if (!TryBool(args[1], out bool dSfxVal))
                            return (false, "usage: animal dumpsfx [on|off]");
                        cfg.DungSoundEnabled = dSfxVal;
                        Commit(cfg);
                        return (true, "animal dumpsfx=" + (cfg.DungSoundEnabled ? "ON" : "OFF"));

                    case "recaudio":
                        if (args.Count < 2)
                            return (false, "usage: animal recaudio <wav_path|stop>");
                        if (args[1].Equals("stop", StringComparison.OrdinalIgnoreCase))
                        {
                            var recRes = AnimalSoundEngine.StopRecordingWav();
                            return recRes.Ok
                                ? (true, $"animal recaudio stopped: {recRes.Path} ({recRes.Bytes} bytes)")
                                : (true, "animal recaudio was not running");
                        }
                        string wavPath = string.Join(" ", args.Skip(1));
                        return AnimalSoundEngine.StartRecordingWav(wavPath)
                            ? (true, "animal recaudio started: " + wavPath)
                            : (false, "animal recaudio failed to open: " + wavPath);

                    case "help":
                        return (true, Usage + " - " + Help);

                    case "preset":
                        if (args.Count < 2)
                            return (false, "usage: animal preset <" + string.Join("|", AnimalDungConfig.PresetNames) + ">");
                        if (!AnimalDungConfig.ApplyPreset(args[1]))
                            return (false, "unknown preset: " + args[1]);
                        AnimalDungOptions.SyncFromConfig();
                        AnimalDungConfig.Save();
                        return (true, "animal preset=" + AnimalDungConfig.Current.Preset);

                    case "reset":
                        AnimalDungConfig.ApplyPreset("natural");
                        cfg = AnimalDungConfig.Snapshot();
                        cfg.On = true;
                        cfg.GarruEnabled = true;
                        cfg.BonedogEnabled = true;
                        cfg.BullEnabled = true;
                        cfg.GoatEnabled = true;
                        cfg.GorilloEnabled = true;
                        cfg.LandbatEnabled = true;
                        cfg.DietColorsEnabled = true;
                        cfg.DietColorVariety = 1.0f;
                        cfg.ForcedDiet = "auto";
                        cfg.DungSoundEnabled = false;
                        Commit(cfg);
                        return (true, "animal reset to natural");

                    case "save":
                        return AnimalDungConfig.Save() ? (true, "animal config saved") : (false, "animal config save failed");

                    case "reload":
                        bool loaded = AnimalDungConfig.Load();
                        AnimalDungOptions.SyncFromConfig();
                        return (true, loaded ? "animal config reloaded" : "animal config file missing, kept current");

                    case "set":
                        if (args.Count < 3)
                            return (false, "usage: animal set <key> <value>");
                        if (!ApplySet(cfg, args[1], args[2], out string msg))
                            return (false, msg);
                        Commit(cfg);
                        return (true, msg);

                    default:
                        return (false, Usage);
                }
            }
            catch (Exception e)
            {
                return (false, "animal error: " + e.Message);
            }
        }

        private static void Commit(AnimalDungConfigData cfg)
        {
            AnimalDungConfig.Replace(cfg);
            AnimalDungOptions.SyncFromConfig();
            AnimalDungConfig.Save();
        }

        private static bool ApplySet(AnimalDungConfigData cfg, string rawKey, string rawVal, out string msg)
        {
            string key = (rawKey ?? "").Trim().ToLowerInvariant();
            switch (key)
            {
                case "on":
                    if (!TryBool(rawVal, out bool onVal)) { msg = "invalid bool: " + rawVal; return false; }
                    cfg.On = onVal; msg = "animal on=" + onVal; return true;
                case "wetness":
                case "wetnessstrength":
                    if (!TryFloat(rawVal, out float wet)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.WetnessStrength = wet; cfg.Preset = "custom"; msg = "animal wetness=" + wet.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "thickness":
                case "strandthickness":
                    if (!TryFloat(rawVal, out float thick)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.StrandThickness = thick; cfg.Preset = "custom"; msg = "animal thickness=" + thick.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "length":
                case "droollength":
                    if (!TryFloat(rawVal, out float len)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DroolLength = len; cfg.Preset = "custom"; msg = "animal droolLength=" + len.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "rate":
                case "driprate":
                    if (!TryFloat(rawVal, out float rate)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DripRate = rate; cfg.Preset = "custom"; msg = "animal dripRate=" + rate.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "glisten":
                case "glistenintensity":
                    if (!TryFloat(rawVal, out float glisten)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.GlistenIntensity = glisten; cfg.Preset = "custom"; msg = "animal glisten=" + glisten.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "refraction":
                case "refractionstrength":
                    if (!TryFloat(rawVal, out float refr)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.RefractionStrength = refr; cfg.Preset = "custom"; msg = "animal refraction=" + refr.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "froth":
                case "frothyopacity":
                    if (!TryFloat(rawVal, out float froth)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.FrothyOpacity = froth; cfg.Preset = "custom"; msg = "animal frothyOpacity=" + froth.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "sway":
                case "swayamount":
                    if (!TryFloat(rawVal, out float sway)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SwayAmount = sway; cfg.Preset = "custom"; msg = "animal sway=" + sway.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "maxdist":
                case "maxdistance":
                    if (!TryFloat(rawVal, out float dist)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.MaxDistance = dist; cfg.Preset = "custom"; msg = "animal maxDistance=" + dist.ToString("0.0", CultureInfo.InvariantCulture); return true;
                case "sweat":
                case "sweatintensity":
                    if (!TryFloat(rawVal, out float swInt)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SweatIntensity = swInt; cfg.Preset = "custom"; msg = "animal sweat=" + swInt.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "sweatglisten":
                    if (!TryFloat(rawVal, out float swGl)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SweatGlisten = swGl; cfg.Preset = "custom"; msg = "animal sweatGlisten=" + swGl.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "sweatbeads":
                    if (!TryFloat(rawVal, out float swBd)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SweatBeads = swBd; cfg.Preset = "custom"; msg = "animal sweatBeads=" + swBd.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "sweatdarkening":
                    if (!TryFloat(rawVal, out float swDk)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SweatDarkening = swDk; cfg.Preset = "custom"; msg = "animal sweatDarkening=" + swDk.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "dumpinterval":
                case "dunginterval":
                    if (!TryFloat(rawVal, out float dInt)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DungIntervalSec = dInt; msg = "animal dumpInterval=" + dInt.ToString("0.0", CultureInfo.InvariantCulture); return true;
                case "dumpscale":
                case "dungscale":
                    if (!TryFloat(rawVal, out float dScl)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DungScale = dScl; cfg.Preset = "custom"; msg = "animal dumpScale=" + dScl.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "dumplife":
                case "dunglifetime":
                    if (!TryFloat(rawVal, out float dLife)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DungLifetimeSec = dLife; msg = "animal dumpLife=" + dLife.ToString("0.0", CultureInfo.InvariantCulture); return true;
                case "dietvariety":
                case "variety":
                    if (!TryFloat(rawVal, out float varVal)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.DietColorVariety = varVal; msg = "animal dietVariety=" + varVal.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "sfxvol":
                case "soundvolume":
                    if (!TryFloat(rawVal, out float sVol)) { msg = "invalid float: " + rawVal; return false; }
                    cfg.SoundVolume = sVol; msg = "animal soundVolume=" + sVol.ToString("0.00", CultureInfo.InvariantCulture); return true;
                case "dumpsfx":
                case "dumpsound":
                case "dungsound":
                case "dungsoundenabled":
                    if (!TryBool(rawVal, out bool dsVal)) { msg = "invalid bool: " + rawVal; return false; }
                    cfg.DungSoundEnabled = dsVal; msg = "animal dungSoundEnabled=" + dsVal; return true;
                default:
                    msg = "unknown key: " + rawKey;
                    return false;
            }
        }
    }
}

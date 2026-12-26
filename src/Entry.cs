// TimeLight Mammal Dung and Slobber: mod entry point using official MeitouClient Code-Mod API 4.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    public sealed class AnimalDungEntry : IMod
    {
        public void Initialize(ModContext context)
        {
            if (context == null) return;
            Log.Bind(context.Id);

            try
            {
                if (!string.IsNullOrEmpty(context.Folder) && File.Exists(Path.Combine(context.Folder, "off")))
                {
                    Log.Info("TimeLight Mammal Dung and Slobber " + AnimalDungConfig.Version + " is OFF ('off' file in mod folder)");
                    return;
                }
            }
            catch { }

            try
            {
                AnimalDungOptions.Start(context);
            }
            catch (Exception e)
            {
                Log.Error("options init failed: " + e.Message);
            }

            try
            {
                Commands.Register(context);
            }
            catch (Exception e)
            {
                Log.Error("console command registration failed: " + e.Message);
            }

            try
            {
                AnimalDungRuntime.Initialize(context);
            }
            catch (Exception e)
            {
                Log.Error("warning: runtime init failed, disabling visual/audio hooks: " + e.Message);
                return;
            }

            var cfg = AnimalDungConfig.Current;
            bool garruYield = context.HasDependency("timelight-garru-saliva");
            Log.Info("TimeLight Mammal Dung and Slobber " + AnimalDungConfig.Version +
                     " ready (on=" + cfg.On + ", preset=" + cfg.Preset +
                     ", species=garru,bonedog,bull,goat,gorillo,landbat" +
                     ", dietColors=" + cfg.DietColorsEnabled +
                     ", garruYield=" + garruYield + "; console: animal)");
        }
    }

    internal static class Log
    {
        private static string _prefix = "mod       timelight-animal-dung: ";
        public static void Bind(string id) => _prefix = "mod       " + (id ?? "timelight-animal-dung") + ": ";
        public static void Info(string text) { try { Console.WriteLine(_prefix + text); } catch { } }
        public static void Error(string text) { try { Console.Error.WriteLine(_prefix + text); } catch { } }
    }
}

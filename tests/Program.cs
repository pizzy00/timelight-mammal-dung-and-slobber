// TimeLight Animal Dung and Slobber: unit tests for multi-species profiles, diet colors, math, config, shader sanity, text hygiene, and DSP audio.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.RegularExpressions;
using TimeLightAnimalDung;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Check(bool cond, string name)
    {
        if (cond) _passed++;
        else
        {
            _failed++;
            Console.Error.WriteLine("FAIL: " + name);
        }
    }

    private static void Main()
    {
        TestSpeciesDetection();
        TestDietColorsAndFoodClassifier();
        TestProjectionAndBounds();
        TestSwaySpring();
        TestConfigPresetsAndRoundTrip();
        TestShaderAndTextSanity();
        TestProceduralAudioStreams();

        Console.WriteLine($"Tests completed: {_passed} passed, {_failed} failed.");
        Environment.ExitCode = _failed == 0 ? 0 : 1;
    }

    private static void TestSpeciesDetection()
    {
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\pack_beast.mesh", "Garru", "garru") == AnimalSpeciesKind.Garru, "Garru detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\pack_beast_luggage.mesh", "Pack", "pack") == AnimalSpeciesKind.None, "Garru luggage excluded");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\dog.mesh", "Bonedog", "bonedog") == AnimalSpeciesKind.Bonedog, "Bonedog detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\dog1_fur.mesh", "Ash Wolf", "wolf") == AnimalSpeciesKind.Bonedog, "Wolf maps to Bonedog");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\bull.mesh", "Wild Bull", "bull") == AnimalSpeciesKind.Bull, "Bull detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\bull_nohorns.mesh", "Domesticated Bull", "bull_dom") == AnimalSpeciesKind.Bull, "Bull nohorns detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\goat.mesh", "Goat", "goat") == AnimalSpeciesKind.Goat, "Goat detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\frog_gorilla.mesh", "Gorillo", "gorillo") == AnimalSpeciesKind.Gorillo, "Gorillo detected");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\land_bat.mesh", "Landbat", "land_bat") == AnimalSpeciesKind.Landbat, "Landbat detected");

        Check(AnimalSpecies.DetectSpecies("character\\meshes\\human\\male.mesh", "Greenlander", "human") == AnimalSpeciesKind.None, "Human excluded");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\Crimson_Gutter.mesh", "Beak Thing", "gutter") == AnimalSpeciesKind.None, "Beak Thing excluded");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\Crab.mesh", "Crab", "crab") == AnimalSpeciesKind.None, "Crab excluded");
        Check(AnimalSpecies.DetectSpecies("animal\\meshes\\flesh_insect.mesh", "Skin Spider", "spider") == AnimalSpeciesKind.None, "Spider excluded");
        Check(AnimalSpecies.Garru.DungExitBone == "Bip01 TailNub" && AnimalSpecies.Garru.DungExitOffset == Vector3.Zero && AnimalSpecies.Garru.DungExitFallbackBone == "Bip01 Tail2", "Garru uses hollow tail cloaca anchors");
    }

    private static void TestDietColorsAndFoodClassifier()
    {
        Check(AnimalDiet.ClassifyFoodItem("Raw Meat") == DungDietKind.CarnivoreCrimson, "Raw Meat -> Crimson");
        Check(AnimalDiet.ClassifyFoodItem("Foul Raw Meat") == DungDietKind.FoulToxic, "Foul Raw Meat -> FoulToxic");
        Check(AnimalDiet.ClassifyFoodItem("Cactus") == DungDietKind.CactusGreen, "Cactus -> CactusGreen");
        Check(AnimalDiet.ClassifyFoodItem("Greenfruit") == DungDietKind.CactusGreen, "Greenfruit -> CactusGreen");
        Check(AnimalDiet.ClassifyFoodItem("Chewsticks") == DungDietKind.CactusGreen, "Chewsticks -> CactusGreen");
        Check(AnimalDiet.ClassifyFoodItem("Gohan") == DungDietKind.GohanGold, "Gohan -> GohanGold");
        Check(AnimalDiet.ClassifyFoodItem("Foodcube") == DungDietKind.GohanGold, "Foodcube -> GohanGold");
        Check(AnimalDiet.ClassifyFoodItem("Dustwich") == DungDietKind.DesertOchre, "Dustwich -> DesertOchre");
        Check(AnimalDiet.ClassifyFoodItem("Dried Fish") == DungDietKind.DesertOchre, "Dried Fish -> DesertOchre");
        Check(AnimalDiet.ClassifyFoodItem("Bloodrum") == DungDietKind.BloodrumBurgundy, "Bloodrum -> BloodrumBurgundy");
        Check(AnimalDiet.ClassifyFoodItem("Hashish") == DungDietKind.BloodrumBurgundy, "Hashish -> BloodrumBurgundy");
        Check(AnimalDiet.ClassifyFoodItem("Wheatstraw") == DungDietKind.ClassicStraw, "Wheatstraw -> ClassicStraw");

        var seenColors = new HashSet<Vector3>();
        foreach (DungDietKind dk in Enum.GetValues(typeof(DungDietKind)))
        {
            var pal = AnimalDiet.GetPalette(dk);
            Check(pal.BaseLinear.X > 0.02f && pal.BaseLinear.Y > 0.02f && pal.BaseLinear.Z > 0.02f, $"Palette {dk} non-black");
            Check(pal.FleckLinear.X > pal.BaseLinear.X || pal.FleckLinear.Y > pal.BaseLinear.Y, $"Palette {dk} flecks contrast");
            seenColors.Add(pal.BaseLinear);
        }
        Check(seenColors.Count == 8, "All 8 diet palettes have distinct base colors");

        Check(AnimalDiet.SelectDiet(AnimalSpeciesKind.Bonedog, DungDietKind.CarnivoreCrimson, DungDietKind.GohanGold, Vector3.Zero, 42u, true, 1.0f, "auto") == DungDietKind.CarnivoreCrimson, "LastEaten beats Carried");
        Check(AnimalDiet.SelectDiet(AnimalSpeciesKind.Bull, null, DungDietKind.CactusGreen, Vector3.Zero, 42u, true, 1.0f, "auto") == DungDietKind.CactusGreen, "Carried used when no LastEaten");
        Check(AnimalDiet.SelectDiet(AnimalSpeciesKind.Garru, DungDietKind.FoulToxic, null, Vector3.Zero, 42u, false, 1.0f, "auto") == DungDietKind.ClassicStraw, "DietColors=false falls back to straw");
        Check(AnimalDiet.SelectDiet(AnimalSpeciesKind.Goat, null, null, Vector3.Zero, 42u, true, 1.0f, "bloodrum") == DungDietKind.BloodrumBurgundy, "ForcedDiet respected");

        // Wild animals produce multiple colors across different deterministic seeds.
        var dogWild = new HashSet<DungDietKind>();
        for (uint s = 0; s < 40; s++)
            dogWild.Add(AnimalDiet.SelectDiet(AnimalSpeciesKind.Bonedog, null, null, new Vector3(-71000f, 1500f, 25000f), s * 137u, true, 1.0f, "auto"));
        Check(dogWild.Count >= 3, "Wild Bonedogs produce at least 3 diet colors");
    }

    private static void TestProjectionAndBounds()
    {
        var eye = Vector3.Zero;
        var viewRot = Matrix4x4.Identity;
        float fov = MathF.PI / 3f;
        float aspect = 16f / 9f;

        bool ok = AnimalSalivaMath.ProjectWorldToUv(new Vector3(0f, 0f, -20f), eye, viewRot, fov, aspect, out var uvCenter, out float vzCenter);
        Check(ok && MathF.Abs(uvCenter.X - 0.5f) < 1e-4f && MathF.Abs(uvCenter.Y - 0.5f) < 1e-4f && MathF.Abs(vzCenter - 20f) < 1e-4f, "Center point projects to (0.5,0.5)");
        Check(!AnimalSalivaMath.ProjectWorldToUv(new Vector3(0f, 0f, 5f), eye, viewRot, fov, aspect, out _, out _), "Behind-camera rejected");

        bool boxOk = AnimalSalivaMath.ComputeAnimalMouthBounds(
            new Vector3(0f, 2f, -25f), new Vector3(-1f, 2f, -25f), new Vector3(1f, 2f, -25f),
            new Vector3(0f, 1f, -25f), new Vector3(-1f, 1f, -25f), new Vector3(1f, 1f, -25f),
            new Vector3(0f, 0f, -25f), 5f, 1f, eye, viewRot, fov, aspect, false, out var box);
        Check(boxOk && box.X < 0.5f && box.Z > 0.5f && box.Y < 0.5f && box.W > 0.5f, "Mouth bounds valid");

        bool dungOk = AnimalSalivaMath.ComputeDungPileScreenBounds(
            new Vector3(0f, 0f, -30f), new Vector3(0f, 8f, -30f), 4f, 3f, true, 8f,
            eye, viewRot, fov, aspect, false, out var dungBox);
        Check(dungOk && dungBox.Z > dungBox.X && dungBox.W > dungBox.Y, "Dung bounds valid");
    }

    private static void TestSwaySpring()
    {
        Vector3 off = Vector3.Zero, vel = Vector3.Zero, prevPos = Vector3.Zero, prevVel = Vector3.Zero;
        bool hasPrev = false;
        AnimalSalivaMath.StepSwaySpring(ref off, ref vel, ref prevPos, ref prevVel, ref hasPrev, new Vector3(0, 10, 0), 0.016f, 1f);
        AnimalSalivaMath.StepSwaySpring(ref off, ref vel, ref prevPos, ref prevVel, ref hasPrev, new Vector3(2.5f, 10, 0), 0.016f, 1f);
        Check(off.Length() > 0.001f && float.IsFinite(off.X), "Sway spring responds smoothly");
    }

    private static void TestConfigPresetsAndRoundTrip()
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "TimeLightAnimalDungTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            AnimalDungConfig.Initialize(tmpDir);
            Check(AnimalDungConfig.ApplyPreset("heavy"), "Heavy preset applies");
            Check(AnimalDungConfig.Current.DietColorsEnabled, "DietColorsEnabled default true");
            Check(AnimalDungConfig.Current.BonedogEnabled && AnimalDungConfig.Current.BullEnabled && AnimalDungConfig.Current.GoatEnabled && AnimalDungConfig.Current.GorilloEnabled && AnimalDungConfig.Current.LandbatEnabled && AnimalDungConfig.Current.GarruEnabled, "All 6 species default enabled");
            Check(AnimalDungConfig.Save() && AnimalDungConfig.Load(), "Config save/load round-trips");
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    private static void TestShaderAndTextSanity()
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        foreach (string rel in new[] { "src\\AnimalSalivaShader.cs", "src\\AnimalSweatShader.cs", "src\\AnimalDungShader.cs" })
        {
            string txt = File.ReadAllText(Path.Combine(root, rel));
            int opens = txt.Split('{').Length - 1;
            int closes = txt.Split('}').Length - 1;
            Check(opens == closes, rel + " balanced braces");
        }

        string dungGlsl = File.ReadAllText(Path.Combine(root, "src\\AnimalDungShader.cs"));
        Check(dungGlsl.Contains("uDColA0") && dungGlsl.Contains("uDColB7"), "AnimalDungShader declares color uniforms 0..7");
        Check(dungGlsl.Contains("style == 1") && dungGlsl.Contains("style == 2") && dungGlsl.Contains("style == 3") && dungGlsl.Contains("style == 4"), "All 5 dung shapes present in shader");
        Check(dungGlsl.Contains("max(r, vec3(1e-3))"), "sdEllipsoid clamps radius against divide-by-zero");
        Check(dungGlsl.Contains("gl > 1e-6"), "moundNormal guards zero-length gradient");
        Check(Regex.Matches(dungGlsl, @"if\s*\(\s*s4\s*>\s*0\.01\s*\)").Count >= 5, "All 5 SDF styles gate s4 shapes behind if (s4 > 0.01)");
        bool s4InsideS3 = false;
        foreach (Match m in Regex.Matches(dungGlsl, @"if\s*\(\s*s3\s*>\s*0\.01\s*\)\s*\{[^}]*\}"))
        {
            if (m.Value.Contains("* s4")) s4InsideS3 = true;
        }
        Check(!s4InsideS3, "No * s4 terms evaluated inside if (s3 > 0.01)");

        foreach (string rel in new[] { "README.txt", "README.md", "package\\meitou.json", "src\\AnimalSpecies.cs", "src\\AnimalDiet.cs", "src\\Settings.cs", "src\\Commands.cs" })
        {
            string txt = File.ReadAllText(Path.Combine(root, rel));
            Check(!txt.Contains('\u2014') && !txt.Contains('\u2013'), rel + " contains zero em/en dashes");
        }

        string meitouJson = File.ReadAllText(Path.Combine(root, "package\\meitou.json"));
        Check(meitouJson.Contains("\"TimeLight Mammal Dung and Slobber\"") && meitouJson.Contains("TimeLightAnimalDung.dll"), "meitou.json title & unique DLL match");

        string runtimeSrc = File.ReadAllText(Path.Combine(root, "src\\AnimalDungRuntime.cs"));
        Check(!runtimeSrc.Contains("AnimalSoundEngine.TriggerDump"), "SpawnDungPile never triggers pooping audio");
        string soundSrc = File.ReadAllText(Path.Combine(root, "src\\AnimalSoundEngine.cs"));
        Match trigMatch = Regex.Match(soundSrc, @"TriggerDump\([^)]*\)\s*\{[^}]*\}");
        Check(trigMatch.Success && !trigMatch.Value.Contains("AnimalDumpStream"), "TriggerDump is a silent no-op");

        Check(!AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, false, false, false, false, 0f, false), "Standing healthy animal is alive");
        Check(AnimalSalivaMath.CanAnimalDungState(false, false, true, true, false, false, false, false), "Standing conscious awake animal can dung");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, true, false, false, false, 0f, false), "Dead body blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, false, true, false, false, 0f, false), "Unconscious KO body blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, false, false, true, false, 0f, false), "Recovery coma blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, false, false, false, true, 0f, false), "Playing dead blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, false, false, true, false, false, false, false, 12f, false), "KO timer > 0 blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, false, false, false, true, false, false, false, false, 0f, false), "Not standing blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, false, true, true, false, true, false, false, false, false, 0f, false), "Ragdolled body blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(true, false, true, false, false, false, false, false, false, false, 0f, false), "Corpse with flies blocked");
        Check(AnimalSalivaMath.IsDeadOrKnockedOutState(false, true, true, false, false, true, false, false, false, false, 0f, false), "Downed uncarried animal blocked");
        Check(!AnimalSalivaMath.CanAnimalDungState(false, true, false, false, false, false, false, true), "Carried downed animal cannot dung");
        Check(!AnimalSalivaMath.CanAnimalDungState(false, false, true, true, true, false, false, false), "Asleep animal cannot dung");
        Check(!AnimalSalivaMath.CanAnimalDungState(false, false, true, true, false, true, false, false), "Animal in bed cannot dung");
        Check(!AnimalSalivaMath.CanAnimalDungState(false, false, true, true, false, false, true, false), "Imprisoned animal cannot dung");
    }

    private static void TestProceduralAudioStreams()
    {
        float[] buf = new float[2400];
        foreach (float pitch in new[] { 0.84f, 0.95f, 1.38f, 1.65f })
        {
            var dump = new AnimalDumpStream(10f, 1f, 77u, pitch);
            dump.SetState(false, 1.0f);
            float peak = 0f;
            for (int c = 0; c < 40; c++)
            {
                dump.Read(buf);
                for (int i = 0; i < buf.Length; i++)
                {
                    Check(float.IsFinite(buf[i]), "Dump sample finite");
                    if (MathF.Abs(buf[i]) > peak) peak = MathF.Abs(buf[i]);
                }
            }
            Check(peak > 0.05f && peak <= 1.0f, $"Dump stream peak valid at pitch={pitch}");
        }

        var slob = new AnimalSlobberStream(917u);
        slob.SetFrameState(true, false, 1f, 1.5f, 0.9f, 1f, 1.38f);
        slob.Read(buf);
        float sPeak = 0f;
        for (int i = 0; i < buf.Length; i++) if (MathF.Abs(buf[i]) > sPeak) sPeak = MathF.Abs(buf[i]);
        Check(sPeak > 0.01f, "Slobber stream non-silent");

        var flies = new AnimalFliesStream(301u);
        flies.SetState(false, 1f, 1f);
        flies.Read(buf);
        float fPeak = 0f;
        for (int i = 0; i < buf.Length; i++) if (MathF.Abs(buf[i]) > fPeak) fPeak = MathF.Abs(buf[i]);
        Check(fPeak > 0.01f, "Flies stream non-silent");
    }
}

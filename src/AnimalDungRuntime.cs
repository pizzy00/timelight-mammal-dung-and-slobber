// TimeLight Animal Dung and Slobber: per-frame multi-mammal tracking, bone-anchored mouth
// sampling, diet inventory sensing, pendulum sway simulation, and PostPass preparation.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.World;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Rendering.Objects;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;

namespace TimeLightAnimalDung
{
    internal static class AnimalDungRuntime
    {
        // Resolve once after mods have loaded. Standalone play keeps the native camera.
        private static class XrView
        {
            internal static readonly Func<Vector4> Slopes;
            internal static readonly Func<Vector3?> Eye;

            static XrView()
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm.GetName().Name != "TimeLightVr") continue;
                    var type = asm.GetType("TimeLightVr.VrStereoRenderer");
                    var slopes = type?.GetMethod("ActiveEyeTangents", Type.EmptyTypes);
                    var eye = type?.GetMethod("ActiveViewEye", Type.EmptyTypes);
                    if (slopes?.IsStatic == true && slopes.ReturnType == typeof(Vector4) &&
                        eye?.IsStatic == true && eye.ReturnType == typeof(Vector3?))
                    {
                        Slopes = slopes.CreateDelegate<Func<Vector4>>();
                        Eye = eye.CreateDelegate<Func<Vector3?>>();
                        break;
                    }
                }
            }
        }

        private const string NeckBoneName = "Bip01 Neck";
        private const string SpineBoneName = "Bip01 Spine2";
        private const string PelvisBoneName = "Bip01 Pelvis";
        private const string LShoulderBoneName = "Bip01 L UpperArm";
        private const string RShoulderBoneName = "Bip01 R UpperArm";
        private const string LThighBoneName = "Bip01 L Thigh";
        private const string RThighBoneName = "Bip01 R Thigh";
        private const int MaxActivePiles = 16;

        private static readonly string[] ABNames = BuildNames("uABox", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] UpCNames = BuildNames("uAUpC", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] LoCNames = BuildNames("uALoC", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] UpLNames = BuildNames("uAUpL", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] UpRNames = BuildNames("uAUpR", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] LoLNames = BuildNames("uALoL", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] LoRNames = BuildNames("uALoR", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] ChinNames = BuildNames("uAChin", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] SwayNames = BuildNames("uASway", AnimalSalivaShader.MaxAnimals);
        private static readonly string[] LightPosNames = BuildNames("uLightPos", AnimalSalivaShader.MaxLights);
        private static readonly string[] LightColNames = BuildNames("uLightCol", AnimalSalivaShader.MaxLights);

        private static readonly string[] SBoxNames = BuildNames("uSBox", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SNeckNames = BuildNames("uSNeck", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SSpineNames = BuildNames("uSSpine", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SPelvisNames = BuildNames("uSPelvis", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SLShNames = BuildNames("uSLSh", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SRShNames = BuildNames("uSRSh", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SLThNames = BuildNames("uSLTh", AnimalSweatShader.MaxAnimals);
        private static readonly string[] SRThNames = BuildNames("uSRTh", AnimalSweatShader.MaxAnimals);

        private static readonly string[] DBoxNames = BuildNames("uDBox", AnimalDungShader.MaxPiles);
        private static readonly string[] DPosNames = BuildNames("uDPos", AnimalDungShader.MaxPiles);
        private static readonly string[] DDropNames = BuildNames("uDDrop", AnimalDungShader.MaxPiles);
        private static readonly string[] DStateNames = BuildNames("uDState", AnimalDungShader.MaxPiles);
        private static readonly string[] DDirNames = BuildNames("uDDir", AnimalDungShader.MaxPiles);
        private static readonly string[] DColANames = BuildNames("uDColA", AnimalDungShader.MaxPiles);
        private static readonly string[] DColBNames = BuildNames("uDColB", AnimalDungShader.MaxPiles);

        private sealed class AnimalTrackState
        {
            public AnimalSpeciesKind Species;
            public Vector3 PrevHeadPos;
            public Vector3 PrevHeadVel;
            public Vector3 SwayOffset;
            public Vector3 SwayVel;
            public float Exertion = 0.65f;
            public double NextDumpSimTime = -1.0;
            public uint DumpSequence;
            public bool HasPrev;
            public long LastSeenFrame;
        }

        private sealed class DietMemory
        {
            public DungDietKind? LastEaten;
            public DungDietKind? CarriedFood;
            public readonly Dictionary<string, int> PrevFoodCounts = new(8, StringComparer.Ordinal);
        }

        internal sealed class DungPile
        {
            public CharacterId OwnerId;
            public AnimalSpeciesKind Species;
            public DungStyle Style;
            public DungDietKind Diet;
            public Vector3 GroundPos;
            public Vector3 DropOrigin;
            public Vector2 FwdXz;
            public float Scale;
            public float Radius;
            public float Height;
            public float Seed;
            public double SpawnSimTime;
            public float LifetimeSec;
            public bool FliesActive;
            public double LastFlyRenewWallSec;
        }

        private struct DungRenderEntry
        {
            public Vector3 GroundPos;
            public Vector3 DropOrigin;
            public Vector2 FwdXz;
            public float Scale;
            public float Radius;
            public float Height;
            public float AgeSec;
            public float Freshness;
            public float FadeOut;
            public float Seed;
            public DungStyle Style;
            public Vector3 BaseLinear;
            public Vector3 FleckLinear;
            public float SteamTintMix;
            public float DistSq;
        }

        private struct SweatCandidate
        {
            public Vector3 Neck, Spine, Pelvis, LeftSh, RightSh, LeftTh, RightTh;
            public float BodyScale;
            public float Exertion;
            public float Seed;
            public float GroundY;
            public float FadeWeight;
            public float HasBackpack;
            public float WarmGate;
            public float DistSq;
        }

        internal struct AnimalCandidate
        {
            public CharacterId Id;
            public AnimalSpeciesKind Species;
            public DungStyle DungStyle;
            public string DungExitBone;
            public string DungExitFallbackBone;
            public Vector3 DungExitOffset;
            public Vector3 DungFallbackOffset;
            public float DungRadiusMul;
            public float DungHeightMul;
            public float DungArcPush;
            public Vector3 UpC, UpL, UpR;
            public Vector3 LoC, LoL, LoR;
            public Vector3 Chin;
            public Vector3 Sway;
            public float Scale;
            public float DroolScale;
            public float BridgeMaxGap;
            public float AudioPitch;
            public float Seed;
            public float JawGap;
            public float Activity;
            public float GroundY;
            public float FadeWeight;
            public float WetMod;
            public float DistSq;
        }

        private struct LightBuildingTemplate
        {
            public Vector3 LocalPos;
            public Vector3 Color;
            public float Radius;
            public float Intensity;
            public bool NightOnly;
        }

        private struct PointLightEntry
        {
            public Vector3 WorldPos;
            public float Radius;
            public Vector3 Color;
            public float Intensity;
            public float DistSq;
        }

        private sealed class AnimalWorldObserver : ITickSystem
        {
            private int _tickCounter;

            public void Inputs(World world, IReadOnlyList<SimCommand> commands)
            {
                if (world == null) return;
                _latestGameHours = world.GameHours;
                _hasWorldClock = true;

                _tickCounter++;
                if ((_tickCounter & 15) != 0 || ActiveAnimalIds.IsEmpty || world.Characters == null)
                    return;

                try
                {
                    foreach (var kv in ActiveAnimalIds)
                    {
                        var id = kv.Key;
                        if (!world.Characters.TryResolveNext(id, out int slot)) continue;
                        var cold = world.Characters.Cold(slot);
                        var inv = cold?.Inventory;
                        if (inv == null) continue;

                        if (!DietMemories.TryGetValue(id, out var mem))
                        {
                            mem = new DietMemory();
                            DietMemories[id] = mem;
                        }

                        var curCounts = new Dictionary<string, int>(8, StringComparer.Ordinal);
                        DungDietKind? bestCarried = null;
                        var bag = inv.Backpack?.Contents;
                        if (bag != null)
                        {
                            foreach (var item in bag.All())
                            {
                                if (item == null || item.Quantity <= 0) continue;
                                string label = !string.IsNullOrEmpty(item.Name) ? item.Name : item.Record;
                                var diet = AnimalDiet.ClassifyFoodItem(label) ?? AnimalDiet.ClassifyFoodItem(item.Record);
                                if (!diet.HasValue) continue;

                                string k = "bag|" + (item.Record ?? label) + "|" + (int)diet.Value;
                                curCounts.TryGetValue(k, out int existing);
                                curCounts[k] = existing + item.Quantity;
                                bestCarried ??= diet;
                            }
                        }

                        // Inspect direct inventory items, ignoring unconsumed butcherable carcass meat.
                        foreach (var item in inv.Items)
                        {
                            if (item == null || item.Quantity <= 0 || item.Section == "backpack_attach") continue;
                            string label = !string.IsNullOrEmpty(item.Name) ? item.Name : item.Record;
                            var diet = AnimalDiet.ClassifyFoodItem(label) ?? AnimalDiet.ClassifyFoodItem(item.Record);
                            if (!diet.HasValue) continue;

                            string k = (item.Record ?? label) + "|" + (int)diet.Value;
                            curCounts.TryGetValue(k, out int existing);
                            curCounts[k] = existing + item.Quantity;
                        }

                        // Detect real consumption when an item quantity decreased between ticks.
                        foreach (var prevKv in mem.PrevFoodCounts)
                        {
                            curCounts.TryGetValue(prevKv.Key, out int nowQty);
                            if (nowQty < prevKv.Value)
                            {
                                int sep = prevKv.Key.LastIndexOf('|');
                                if (sep > 0 && int.TryParse(prevKv.Key.AsSpan(sep + 1), out int dIdx))
                                {
                                    mem.LastEaten = (DungDietKind)dIdx;
                                    break;
                                }
                            }
                        }

                        mem.PrevFoodCounts.Clear();
                        foreach (var curKv in curCounts)
                        {
                            mem.PrevFoodCounts[curKv.Key] = curKv.Value;
                        }
                        mem.CarriedFood = bestCarried;
                    }
                }
                catch { }
            }
        }

        private static ModContext _context;
        private static Func<float, float, float> _terrainHeightAt;
        private static bool _yieldGarruToLegacyMod;
        private static PostPass _salivaPass;
        private static PostPass _sweatPass;
        private static PostPass _dungPass;
        private static volatile bool _warmSaliva, _warmSweat, _warmDung;
        private static SkyClock _skyClock = SkyClock.Fallback;
        private static volatile bool _hasWorldClock;
        private static double _latestGameHours = 13.0;

        private static readonly ConcurrentDictionary<CharacterId, byte> ActiveAnimalIds = new();
        private static readonly ConcurrentDictionary<CharacterId, DietMemory> DietMemories = new();
        private static readonly Dictionary<CharacterId, AnimalTrackState> Tracked = new(64);
        private static readonly List<CharacterId> PruneIds = new(32);
        private static readonly List<AnimalCandidate> Candidates = new(16);
        private static readonly List<SweatCandidate> SweatCandidates = new(16);
        private static readonly List<DungPile> ActivePiles = new(MaxActivePiles);
        private static readonly List<DungRenderEntry> DungCandidates = new(MaxActivePiles);
        private static readonly Dictionary<string, LightBuildingTemplate> LightBuildingCatalog = new(128, StringComparer.Ordinal);
        private static readonly List<PointLightEntry> LightCandidates = new(24);

        private static readonly object RenderLock = new();
        private static readonly AnimalCandidate[] RenderAnimals = new AnimalCandidate[AnimalSalivaShader.MaxAnimals];
        private static readonly SweatCandidate[] RenderSweatAnimals = new SweatCandidate[AnimalSweatShader.MaxAnimals];
        private static readonly DungRenderEntry[] RenderPiles = new DungRenderEntry[AnimalDungShader.MaxPiles];
        private static readonly PointLightEntry[] RenderLights = new PointLightEntry[AnimalSalivaShader.MaxLights];
        private static int _renderAnimalCount;
        private static int _renderSweatCount;
        private static int _renderPileCount;
        private static int _renderLightCount;
        private static bool _renderDungSteam = true;
        private static bool _renderDungFlies = true;
        private static float _renderSimTime;
        private static Vector3 _renderSunDir = new(0.35f, 0.85f, 0.35f);
        private static Vector3 _renderSunCol = Vector3.One;
        private static float _renderSunDaylight = 1f;
        private static float _renderSunStrength = 1f;
        private static float _renderSkyAmbient = 0.45f;
        private static float _renderWetness = 1.0f;
        private static float _renderThickness = 1.0f;
        private static float _renderDroolLen = 1.0f;
        private static float _renderDripRate = 1.0f;
        private static float _renderGlisten = 1.15f;
        private static float _renderRefraction = 1.0f;
        private static float _renderFroth = 0.24f;
        private static float _renderSway = 1.0f;
        private static float _renderSweatIntensity = 1.0f;
        private static float _renderSweatGlisten = 1.15f;
        private static float _renderSweatBeads = 1.0f;
        private static float _renderSweatDarkening = 0.85f;

        private static long _frameCounter;
        private static int _lastWorldNumber = -1;
        private static double _simTimeAccum;
        private static volatile bool _pendingForceDump;
        private static volatile bool _pendingForceAllDumps;
        private static DungDietKind? _pendingForceDiet;
        private static volatile bool _pendingClearDung;

        private static int _lastDetectedCount;
        private static int _lastDrawnCount;
        private static int _lastProjectedCount;
        private static int _lastSweatDrawnCount;
        private static int _lastSweatProjectedCount;
        private static int _lastPileCount;
        private static int _lastDungProjectedCount;
        private static int _lastLightCount;
        private static float _lastSunDaylight = 1f;
        private static AnimalCandidate _lastNearest;
        private static bool _hasNearest;

        private static string[] BuildNames(string prefix, int count)
        {
            var arr = new string[count];
            for (int i = 0; i < count; i++) arr[i] = prefix + i.ToString(CultureInfo.InvariantCulture);
            return arr;
        }

        public static void Initialize(ModContext context)
        {
            _context = context;
            _yieldGarruToLegacyMod = context != null && context.HasDependency("timelight-garru-saliva");
            InitTerrainSampler(context);
            AnimalSoundEngine.Initialize(context);
            _skyClock = context.Data != null ? SkyClock.FromDatabase(context.Data) : SkyClock.Fallback;
            BuildLightBuildingCatalog(context.Data);

            // Each opted-in pass must draw once to create its graphics pipeline.
            // A skipped pass can compile GLSL but leaves first use on the walk.
            var initial = AnimalDungConfig.Current;
            _warmSaliva = initial.On && AnimalVrSurface.Prewarm;
            _warmSweat = _warmSaliva && initial.BodySweatEnabled;
            _warmDung = _warmSaliva && initial.DungEnabled;
            _dungPass = context.AddPostPass(new PostPass("animal-dung", AnimalDungShader.Fragment)
            {
                Stage = PostStage.Scene,
                Order = 43,
                Prepare = PrepareDungPass,
                Enabled = _warmDung,
            });

            _sweatPass = context.AddPostPass(new PostPass("animal-sweat", AnimalSweatShader.Fragment)
            {
                Stage = PostStage.Scene,
                Order = 44,
                Prepare = PrepareSweatPass,
                Enabled = _warmSweat,
            });

            _salivaPass = context.AddPostPass(new PostPass("animal-saliva", AnimalSalivaShader.Fragment)
            {
                Stage = PostStage.Scene,
                Order = 45,
                Prepare = PrepareSalivaPass,
                Enabled = _warmSaliva,
            });

            context.AddSystem("animal-dung-observer", _ => new AnimalWorldObserver(), SystemAnchor.End);
            context.AddFrame(OnFrame);
        }

        private static void BuildLightBuildingCatalog(GameDatabase db)
        {
            LightBuildingCatalog.Clear();
            if (db == null) return;

            try
            {
                var placedLights = new List<PlacedLight>(4);
                foreach (var rec in db.OfType(FcsRecordType.Building))
                {
                    if (rec == null || string.IsNullOrEmpty(rec.StringId)) continue;
                    placedLights.Clear();
                    WorldObjectLayout.Building(db, rec, "probe", Vector3.Zero, Quaternion.Identity, new BuildingState(), placedLights);
                    if (placedLights.Count > 0)
                    {
                        var best = placedLights[0];
                        for (int i = 1; i < placedLights.Count; i++)
                        {
                            if (placedLights[i].Power > best.Power) best = placedLights[i];
                        }

                        var col = WorldLights.Colour(best.Light.GetInt("diffuse", 0xFFFFFF));
                        float radius = Math.Clamp(best.Light.GetFloat("radius", 120f), 40f, 450f);
                        float power = Math.Clamp(best.Power, 0.25f, 4.0f);
                        bool indoor = rec.GetBool("is interior furniture");
                        bool nightOnly = !indoor && best.Function == WorldLights.LightFunction;

                        LightBuildingCatalog[rec.StringId] = new LightBuildingTemplate
                        {
                            LocalPos = best.Position,
                            Color = new Vector3(MathF.Max(col.X, 0.1f), MathF.Max(col.Y, 0.1f), MathF.Max(col.Z, 0.1f)),
                            Radius = Math.Clamp(radius * 1.35f, 80f, 380f),
                            Intensity = Math.Clamp(power * 0.75f, 0.35f, 2.0f),
                            NightOnly = nightOnly,
                        };
                        continue;
                    }

                    string tag = ((rec.StringId ?? "") + " " + (rec.Name ?? "")).ToLowerInvariant();
                    if (tag.Contains("campfire") || tag.Contains("torch") || tag.Contains("brazier") || tag.Contains("furnace") || tag.Contains("smithy"))
                    {
                        LightBuildingCatalog[rec.StringId] = new LightBuildingTemplate
                        {
                            LocalPos = new Vector3(0f, 8f, 0f),
                            Color = new Vector3(1.0f, 0.62f, 0.26f),
                            Radius = 180f,
                            Intensity = 0.85f,
                            NightOnly = tag.Contains("torch") && !tag.Contains("campfire"),
                        };
                    }
                }
            }
            catch { }
        }

        private static void OnFrame(ModFrame frame)
        {
            try
            {
                _frameCounter++;
                if (frame.WorldNumber != _lastWorldNumber)
                {
                    _lastWorldNumber = frame.WorldNumber;
                    ResetTracking();
                }

                var cfg = AnimalDungConfig.Current;
                var snap = frame.Snapshot;
                if (_context == null || _salivaPass == null || !cfg.On || snap == null || snap.Characters == null)
                {
                    DisableRender();
                    return;
                }

                float realDt = (float)Math.Clamp(frame.Seconds, 0.0, 0.12);
                double gameSpeed = frame.Speed;
                if (!frame.Paused && double.IsFinite(gameSpeed) && gameSpeed > 0.001)
                {
                    _simTimeAccum += realDt * Math.Clamp(gameSpeed, 0.1, 4.0);
                }

                if (_pendingClearDung)
                {
                    _pendingClearDung = false;
                    ClearActivePilesHost();
                }

                Vector3 camEye = XrView.Eye?.Invoke() ?? frame.CameraEye;
                float maxDist = Math.Clamp(cfg.MaxDistance, 60f, 400f);
                float maxDistSq = maxDist * maxDist;

                Candidates.Clear();
                SweatCandidates.Clear();
                int detected = 0;
                var chars = snap.Characters;

                AnimalCandidate nearestDumpAnimal = default;
                bool hasDumpCandidate = false;
                float nearestDumpDistSq = float.MaxValue;
                Vector3 nearestDumpTail = Vector3.Zero;
                Vector3 nearestDumpExitDir = Vector3.Zero;
                float nearestDumpYaw = 0f;

                for (int i = 0; i < chars.Count; i++)
                {
                    var c = chars[i];
                    if (c == null || c.Id.IsNone || !c.Animal || c.Appearance == null) continue;

                    AnimalSpeciesKind spKind = AnimalSpecies.DetectSpecies(c.Appearance.BodyMesh, c.Appearance.Race?.Name, c.Appearance.Race?.StringId);
                    if (spKind == AnimalSpeciesKind.None) continue;
                    if (_yieldGarruToLegacyMod && spKind == AnimalSpeciesKind.Garru) continue;
                    if (!cfg.IsSpeciesEnabled(spKind)) continue;

                    var prof = AnimalSpecies.GetProfile(spKind);
                    if (prof == null) continue;

                    detected++;
                    ActiveAnimalIds[c.Id] = 1;
                    if (IsAnimalDeadOrKnockedOut(c))
                    {
                        if (Tracked.TryGetValue(c.Id, out var koState))
                        {
                            koState.LastSeenFrame = _frameCounter;
                            koState.NextDumpSimTime = -1.0;
                        }
                        continue;
                    }

                    float distSq = Vector3.DistanceSquared(c.Position, camEye);
                    if (distSq > maxDistSq) continue;

                    float scale = Math.Clamp(c.Scale, 0.25f, 2.2f);
                    float seed = MathF.Abs(((uint)c.Id.GetHashCode() * 0.000137f) % 10.0f);

                    Vector3? upC = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.UpperCenterOffset));
                    Vector3? upL = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.UpperLeftOffset));
                    Vector3? upR = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.UpperRightOffset));
                    if (!upC.HasValue || !upL.HasValue || !upR.HasValue) continue;

                    Vector3 loCVal, loLVal, loRVal, chinVal;
                    bool usedSeparateJaw = false;
                    if (!string.IsNullOrEmpty(prof.JawBone))
                    {
                        Vector3? loC = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.JawBone, prof.LowerCenterOffset));
                        Vector3? loL = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.JawBone, prof.LowerLeftOffset));
                        Vector3? loR = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.JawBone, prof.LowerRightOffset));
                        Vector3? chin = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.JawBone, prof.ChinTipOffset));
                        if (loC.HasValue && loL.HasValue && loR.HasValue && chin.HasValue)
                        {
                            loCVal = loC.Value;
                            loLVal = loL.Value;
                            loRVal = loR.Value;
                            chinVal = chin.Value;
                            usedSeparateJaw = true;
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else
                    {
                        Vector3? loC = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.LowerCenterOffset));
                        Vector3? loL = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.LowerLeftOffset));
                        Vector3? loR = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.LowerRightOffset));
                        Vector3? chin = _context.DrawnAt(EffectAnchor.Bone(c.Id, prof.HeadBone, prof.ChinTipOffset));
                        if (!loC.HasValue || !loL.HasValue || !loR.HasValue || !chin.HasValue) continue;

                        loCVal = loC.Value;
                        loLVal = loL.Value;
                        loRVal = loR.Value;
                        chinVal = chin.Value;
                    }

                    if (!usedSeparateJaw && prof.ProceduralJawAmp > 0.001f)
                    {
                        float chew = 0.45f + 0.55f * MathF.Sin((float)_simTimeAccum * 2.6f + seed * 1.9f);
                        float dy = -prof.ProceduralJawAmp * scale * chew;
                        Vector3 dropVec = new(0f, dy, 0f);
                        loCVal += dropVec;
                        loLVal += dropVec * 0.72f;
                        loRVal += dropVec * 0.72f;
                        chinVal += dropVec * 1.05f;
                    }

                    if (!Tracked.TryGetValue(c.Id, out var state))
                    {
                        state = new AnimalTrackState { Species = spKind };
                        Tracked[c.Id] = state;
                    }
                    state.LastSeenFrame = _frameCounter;
                    state.Species = spKind;

                    if (!frame.Paused)
                    {
                        float stepDt = realDt * (float)Math.Clamp(gameSpeed, 0.1, 3.0);
                        AnimalSalivaMath.StepSwaySpring(
                            ref state.SwayOffset,
                            ref state.SwayVel,
                            ref state.PrevHeadPos,
                            ref state.PrevHeadVel,
                            ref state.HasPrev,
                            upC.Value,
                            stepDt,
                            cfg.SwayAmount);
                    }

                    float dist = MathF.Sqrt(MathF.Max(distSq, 0f));
                    float fade = 1.0f - AnimalSalivaMath.SmoothStep(maxDist * 0.72f, maxDist, dist);
                    if (fade <= 0.01f) continue;

                    float jawGap = Vector3.Distance(upC.Value, loCVal);
                    bool moving = state.PrevHeadVel.LengthSquared() > 9f;
                    float activity = c.InCombat ? 1.0f : (moving ? 0.55f : 0.15f);
                    float wetMod = c.Asleep ? 0.65f : (c.InCombat ? 1.20f : 1.0f);

                    float targetExertion = c.Asleep ? 0.35f : (c.InCombat ? 1.22f : (moving ? 1.02f : (c.Appearance.AnimalBackpack != null ? 0.88f : 0.72f)));
                    if (!frame.Paused && realDt > 0.0005f)
                    {
                        float exAlpha = 1f - MathF.Exp(-realDt * 1.4f);
                        state.Exertion = state.Exertion + (targetExertion - state.Exertion) * exAlpha;
                    }

                    var cand = new AnimalCandidate
                    {
                        Id = c.Id,
                        Species = spKind,
                        DungStyle = prof.DungStyle,
                        DungExitBone = prof.DungExitBone,
                        DungExitFallbackBone = prof.DungExitFallbackBone,
                        DungExitOffset = prof.DungExitOffset,
                        DungFallbackOffset = prof.DungFallbackOffset,
                        DungRadiusMul = prof.DungRadiusMul,
                        DungHeightMul = prof.DungHeightMul,
                        DungArcPush = prof.DungArcPush,
                        UpC = upC.Value,
                        UpL = upL.Value,
                        UpR = upR.Value,
                        LoC = loCVal,
                        LoL = loLVal,
                        LoR = loRVal,
                        Chin = chinVal,
                        Sway = state.SwayOffset,
                        Scale = scale,
                        DroolScale = scale * prof.DroolScale,
                        BridgeMaxGap = prof.BridgeMaxGapBase * scale,
                        AudioPitch = prof.AudioPitch,
                        Seed = seed,
                        JawGap = jawGap,
                        Activity = activity,
                        GroundY = c.Position.Y,
                        FadeWeight = fade,
                        WetMod = wetMod,
                        DistSq = distSq,
                    };
                    Candidates.Add(cand);

                    if (cfg.BodySweatEnabled && cfg.SweatIntensity > 0.01f)
                    {
                        Vector3? neck = _context.DrawnAt(EffectAnchor.Bone(c.Id, NeckBoneName));
                        Vector3? spine = _context.DrawnAt(EffectAnchor.Bone(c.Id, SpineBoneName));
                        Vector3? pelvis = _context.DrawnAt(EffectAnchor.Bone(c.Id, PelvisBoneName));
                        Vector3? lSh = _context.DrawnAt(EffectAnchor.Bone(c.Id, LShoulderBoneName));
                        Vector3? rSh = _context.DrawnAt(EffectAnchor.Bone(c.Id, RShoulderBoneName));
                        Vector3? lTh = _context.DrawnAt(EffectAnchor.Bone(c.Id, LThighBoneName));
                        Vector3? rTh = _context.DrawnAt(EffectAnchor.Bone(c.Id, RThighBoneName));

                        if (neck.HasValue && spine.HasValue && pelvis.HasValue &&
                            lSh.HasValue && rSh.HasValue && lTh.HasValue && rTh.HasValue)
                        {
                            SweatCandidates.Add(new SweatCandidate
                            {
                                Neck = neck.Value,
                                Spine = spine.Value,
                                Pelvis = pelvis.Value,
                                LeftSh = lSh.Value,
                                RightSh = rSh.Value,
                                LeftTh = lTh.Value,
                                RightTh = rTh.Value,
                                BodyScale = scale * prof.BodySweatScale,
                                Exertion = state.Exertion,
                                Seed = seed,
                                GroundY = c.Position.Y,
                                FadeWeight = fade,
                                HasBackpack = c.Appearance.AnimalBackpack != null ? 1f : 0f,
                                WarmGate = prof.SweatWarmGate,
                                DistSq = distSq,
                            });
                        }
                    }

                    if (cfg.DungEnabled && CanAnimalDung(c))
                    {
                        float yaw = float.IsFinite(c.DrawYaw) ? c.DrawYaw : c.Yaw;
                        if (state.NextDumpSimTime < 0.0)
                        {
                            float initFrac = 0.30f + 0.85f * Hash01(c.Id.GetHashCode(), 17);
                            state.NextDumpSimTime = _simTimeAccum + cfg.DungIntervalSec * initFrac;
                        }

                        bool wantAutoDump = !frame.Paused && _simTimeAccum >= state.NextDumpSimTime;
                        bool wantNearestCandidate = _pendingForceDump && distSq < nearestDumpDistSq;
                        bool wantAllCandidate = _pendingForceAllDumps;
                        if (wantAutoDump || wantNearestCandidate || wantAllCandidate)
                        {
                            if (TrySampleAnimalRump(cand, out Vector3 tailTip, out Vector3 exitDir))
                            {
                                if (wantNearestCandidate)
                                {
                                    nearestDumpDistSq = distSq;
                                    nearestDumpAnimal = cand;
                                    hasDumpCandidate = true;
                                    nearestDumpTail = tailTip;
                                    nearestDumpExitDir = exitDir;
                                    nearestDumpYaw = yaw;
                                }

                                if (wantAllCandidate)
                                {
                                    state.DumpSequence++;
                                    DungDietKind allDiet = _pendingForceDiet ?? (cfg.DietColorsEnabled ? AnimalDiet.DefaultShowcaseDiet(cand.Species) : DungDietKind.ClassicStraw);
                                    SpawnDungPile(cfg, cand, allDiet, tailTip, exitDir, yaw, seed + state.DumpSequence * 0.73f + (int)cand.Species * 1.13f, state.DumpSequence);
                                }
                                else if (wantAutoDump)
                                {
                                    state.DumpSequence++;
                                    float nextFrac = 0.65f + 0.80f * Hash01(c.Id.GetHashCode(), (int)state.DumpSequence + 31);
                                    state.NextDumpSimTime = _simTimeAccum + cfg.DungIntervalSec * nextFrac;
                                    SpawnDungPile(cfg, cand, null, tailTip, exitDir, yaw, seed + state.DumpSequence * 0.73f, state.DumpSequence);
                                }
                            }
                        }
                    }
                }

                if (_pendingForceDump || _pendingForceAllDumps)
                {
                    DungDietKind? forced = _pendingForceDiet;
                    bool wasSingle = _pendingForceDump && !_pendingForceAllDumps;
                    _pendingForceDump = false;
                    _pendingForceAllDumps = false;
                    _pendingForceDiet = null;
                    if (wasSingle && hasDumpCandidate)
                    {
                        uint seq = (uint)(_frameCounter % 4096) + 1u;
                        float seqSeed = nearestDumpAnimal.Seed + (_frameCounter % 97) * 0.19f;
                        SpawnDungPile(cfg, nearestDumpAnimal, forced, nearestDumpTail, nearestDumpExitDir, nearestDumpYaw, seqSeed, seq);
                    }
                }

                UpdateDungPilesHost(cfg, camEye, maxDistSq);
                if (_frameCounter % 120 == 0) PruneStaleTracked();

                _lastDetectedCount = detected;
                if (Candidates.Count == 0 && DungCandidates.Count == 0)
                {
                    DisableRender();
                    return;
                }

                if (Candidates.Count > 1) Candidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
                if (SweatCandidates.Count > 1) SweatCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));

                int drawCount = Math.Min(Candidates.Count, AnimalSalivaShader.MaxAnimals);
                int sweatDrawCount = cfg.BodySweatEnabled ? Math.Min(SweatCandidates.Count, AnimalSweatShader.MaxAnimals) : 0;
                int pileDrawCount = cfg.DungEnabled ? Math.Min(DungCandidates.Count, AnimalDungShader.MaxPiles) : 0;
                _lastDrawnCount = drawCount;
                _lastSweatDrawnCount = sweatDrawCount;
                _lastPileCount = ActivePiles.Count;
                if (Candidates.Count > 0)
                {
                    _lastNearest = Candidates[0];
                    _hasNearest = true;
                }
                else
                {
                    _hasNearest = false;
                }

                double hour = _hasWorldClock ? _latestGameHours : 13.0;
                Vector3 sunVec = _skyClock.SunDirection((float)hour);
                float daylight = Math.Clamp(KenshiLighting.Daylight(sunVec.Y), 0f, 1f);
                Vector3 lightDir = KenshiLighting.LightDirection(sunVec);
                Vector3 rawSunCol = KenshiLighting.SunLight(sunVec);
                Vector3 sunCol = new(
                    Math.Clamp(rawSunCol.X * 1.12f + 0.12f, 0.16f, 2.2f),
                    Math.Clamp(rawSunCol.Y * 1.08f + 0.10f, 0.16f, 2.1f),
                    Math.Clamp(rawSunCol.Z * 1.02f + 0.08f, 0.14f, 1.9f));

                float sunStrength = cfg.SunGlisten ? daylight : 0f;
                float skyAmb = Math.Clamp(0.22f + 0.48f * daylight, 0.18f, 0.72f);
                _lastSunDaylight = daylight;

                LightCandidates.Clear();
                if (cfg.LightGlisten && LightBuildingCatalog.Count > 0)
                {
                    float lightRangeSq = 320f * 320f;
                    AddLightSourceList(snap.Buildings, camEye, lightRangeSq, daylight);
                    AddLightSourceList(snap.NestBuildings, camEye, lightRangeSq, daylight);
                    if (LightCandidates.Count > 1) LightCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
                }

                int lightCount = Math.Min(LightCandidates.Count, AnimalSalivaShader.MaxLights);
                _lastLightCount = lightCount;

                lock (RenderLock)
                {
                    for (int i = 0; i < drawCount; i++) RenderAnimals[i] = Candidates[i];
                    for (int i = 0; i < sweatDrawCount; i++) RenderSweatAnimals[i] = SweatCandidates[i];
                    for (int i = 0; i < pileDrawCount; i++) RenderPiles[i] = DungCandidates[i];
                    for (int i = 0; i < lightCount; i++) RenderLights[i] = LightCandidates[i];
                    _renderAnimalCount = drawCount;
                    _renderSweatCount = sweatDrawCount;
                    _renderPileCount = pileDrawCount;
                    _renderDungSteam = cfg.DungSteam;
                    _renderDungFlies = cfg.DungFlies;
                    _renderLightCount = lightCount;
                    _renderSimTime = (float)(_simTimeAccum % 4096.0);
                    _renderSunDir = lightDir;
                    _renderSunCol = sunCol;
                    _renderSunDaylight = daylight;
                    _renderSunStrength = sunStrength;
                    _renderSkyAmbient = skyAmb;
                    _renderWetness = cfg.WetnessStrength;
                    _renderThickness = cfg.StrandThickness;
                    _renderDroolLen = cfg.DroolLength;
                    _renderDripRate = cfg.DripRate;
                    _renderGlisten = cfg.GlistenIntensity;
                    _renderRefraction = cfg.RefractionStrength;
                    _renderFroth = cfg.FrothyOpacity;
                    _renderSway = cfg.SwayAmount;
                    _renderSweatIntensity = cfg.SweatIntensity;
                    _renderSweatGlisten = cfg.SweatGlisten;
                    _renderSweatBeads = cfg.SweatBeads;
                    _renderSweatDarkening = cfg.SweatDarkening;
                }

                _salivaPass.Enabled = _warmSaliva || drawCount > 0;
                if (_sweatPass != null) _sweatPass.Enabled = _warmSweat || sweatDrawCount > 0;
                if (_dungPass != null) _dungPass.Enabled = _warmDung || pileDrawCount > 0;

                AnimalSoundEngine.Update(cfg, frame.Paused, realDt, camEye, frame.CameraTarget, Candidates, ActivePiles, _simTimeAccum);
            }
            catch (Exception e)
            {
                Log.Error("OnFrame failed: " + e.Message);
            }
        }

        private static void AddLightSourceList(IReadOnlyList<BuildingSnapshot> list, Vector3 camEye, float maxRangeSq, float daylight)
        {
            if (list == null || list.Count == 0) return;
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                if (b == null || !b.Complete || string.IsNullOrEmpty(b.Record)) continue;
                if (!LightBuildingCatalog.TryGetValue(b.Record, out var tmpl)) continue;
                if (tmpl.NightOnly && daylight > 0.25f) continue;

                Vector3 pos = b.Position + Vector3.Transform(tmpl.LocalPos, b.Rotation);
                float dSq = Vector3.DistanceSquared(pos, camEye);
                if (dSq > maxRangeSq) continue;

                LightCandidates.Add(new PointLightEntry
                {
                    WorldPos = pos,
                    Radius = tmpl.Radius,
                    Color = tmpl.Color,
                    Intensity = tmpl.Intensity,
                    DistSq = dSq,
                });
            }
        }

        private static void EmptyPass(PostPassFrame pf, bool firstScene, string meta)
        {
            // All three fragment shaders copy uImage unchanged when count is zero.
            if (firstScene) pf.Set(meta, Vector4.Zero);
            else pf.Skip = true;
        }

        [ThreadStatic] private static AnimalCandidate[] _salivaScratch;
        [ThreadStatic] private static SweatCandidate[] _sweatScratch;
        [ThreadStatic] private static DungRenderEntry[] _dungScratch;
        [ThreadStatic] private static PointLightEntry[] _lightScratch;

        private static void PrepareSalivaPass(PostPassFrame pf)
        {
            bool firstScene = _warmSaliva && pf.HasScene;
            if (firstScene)
            {
                _warmSaliva = false;
                AnimalVrSurface.Ready(_context, "saliva");
            }
            if (!pf.HasScene)
            {
                pf.Skip = true;
                _lastProjectedCount = 0;
                return;
            }

            int count, lightCount;
            float simTime, sunDaylight, sunStrength, skyAmb;
            float wetness, thickness, droolLen, dripRate, glisten, refraction, froth, swayAmt;
            Vector3 sunDir, sunCol;
            AnimalCandidate[] animals = null;
            PointLightEntry[] lights = null;

            lock (RenderLock)
            {
                count = Math.Min(_renderAnimalCount, AnimalSalivaShader.MaxAnimals);
                if (count == 0)
                {
                    EmptyPass(pf, firstScene, "uSalivaMeta");
                    _lastProjectedCount = 0;
                    return;
                }
                lightCount = Math.Min(_renderLightCount, AnimalSalivaShader.MaxLights);
                simTime = _renderSimTime;
                sunDir = _renderSunDir;
                sunCol = _renderSunCol;
                sunDaylight = _renderSunDaylight;
                sunStrength = _renderSunStrength;
                skyAmb = _renderSkyAmbient;
                wetness = _renderWetness;
                thickness = _renderThickness;
                droolLen = _renderDroolLen;
                dripRate = _renderDripRate;
                glisten = _renderGlisten;
                refraction = _renderRefraction;
                froth = _renderFroth;
                swayAmt = _renderSway;
                animals = _salivaScratch ??= new AnimalCandidate[AnimalSalivaShader.MaxAnimals];
                lights = _lightScratch ??= new PointLightEntry[AnimalSalivaShader.MaxLights];
                Array.Copy(RenderAnimals, animals, count);
                if (lightCount > 0) Array.Copy(RenderLights, lights, lightCount);
            }

            Vector4 slopes = XrView.Slopes?.Invoke() ?? default;
            int projected = 0;
            for (int i = 0; i < count; i++)
            {
                var g = animals[i];
                float maxDrop = Math.Max(3.0f, 5.5f * g.DroolScale * droolLen);
                if (!AnimalSalivaMath.ComputeAnimalMouthBounds(
                    g.UpC, g.UpL, g.UpR, g.LoC, g.LoL, g.LoR, g.Chin,
                    maxDrop, g.DroolScale, pf.Eye, pf.View, pf.FieldOfView, pf.Aspect, pf.TopDown, out var boxUv, slopes))
                {
                    continue;
                }

                pf.Set(ABNames[projected], boxUv);
                pf.Set(UpCNames[projected], new Vector4(g.UpC, g.DroolScale));
                pf.Set(LoCNames[projected], new Vector4(g.LoC, g.Seed));
                pf.Set(UpLNames[projected], new Vector4(g.UpL, g.JawGap));
                pf.Set(UpRNames[projected], new Vector4(g.UpR, g.Activity));
                pf.Set(LoLNames[projected], new Vector4(g.LoL, g.GroundY));
                pf.Set(LoRNames[projected], new Vector4(g.LoR, g.FadeWeight));
                pf.Set(ChinNames[projected], new Vector4(g.Chin, g.BridgeMaxGap));
                pf.Set(SwayNames[projected], new Vector4(g.Sway, g.WetMod));
                projected++;
            }

            _lastProjectedCount = projected;
            if (projected == 0)
            {
                EmptyPass(pf, firstScene, "uSalivaMeta");
                return;
            }

            SetCommonSceneUniforms(pf, sunDir, sunDaylight, sunCol, skyAmb, lights, lightCount, slopes);
            pf.Set("uSalivaMeta", new Vector4(projected, lightCount, wetness, glisten));
            pf.Set("uSalivaShape", new Vector4(thickness, droolLen, dripRate, refraction));
            pf.Set("uSalivaLook", new Vector4(froth, swayAmt, simTime, sunStrength));
        }

        private static void PrepareSweatPass(PostPassFrame pf)
        {
            bool firstScene = _warmSweat && pf.HasScene;
            if (firstScene)
            {
                _warmSweat = false;
                AnimalVrSurface.Ready(_context, "sweat");
            }
            if (!pf.HasScene)
            {
                pf.Skip = true;
                _lastSweatProjectedCount = 0;
                return;
            }

            int count, lightCount;
            float simTime, sunDaylight, sunStrength, skyAmb;
            float sweatIntensity, sweatGlisten, sweatBeads, sweatDarkening;
            Vector3 sunDir, sunCol;
            SweatCandidate[] animals = null;
            PointLightEntry[] lights = null;

            lock (RenderLock)
            {
                count = Math.Min(_renderSweatCount, AnimalSweatShader.MaxAnimals);
                sweatIntensity = _renderSweatIntensity;
                if (count == 0 || sweatIntensity <= 0.01f)
                {
                    EmptyPass(pf, firstScene, "uSweatMeta");
                    _lastSweatProjectedCount = 0;
                    return;
                }
                lightCount = Math.Min(_renderLightCount, AnimalSweatShader.MaxLights);
                simTime = _renderSimTime;
                sunDir = _renderSunDir;
                sunCol = _renderSunCol;
                sunDaylight = _renderSunDaylight;
                sunStrength = _renderSunStrength;
                skyAmb = _renderSkyAmbient;
                sweatGlisten = _renderSweatGlisten;
                sweatBeads = _renderSweatBeads;
                sweatDarkening = _renderSweatDarkening;
                animals = _sweatScratch ??= new SweatCandidate[AnimalSweatShader.MaxAnimals];
                lights = _lightScratch ??= new PointLightEntry[AnimalSweatShader.MaxLights];
                Array.Copy(RenderSweatAnimals, animals, count);
                if (lightCount > 0) Array.Copy(RenderLights, lights, lightCount);
            }

            Vector4 slopes = XrView.Slopes?.Invoke() ?? default;
            int projected = 0;
            for (int i = 0; i < count; i++)
            {
                var g = animals[i];
                if (!AnimalSalivaMath.ComputeAnimalBodyBounds(
                    g.Neck, g.Spine, g.Pelvis, g.LeftSh, g.RightSh, g.LeftTh, g.RightTh,
                    g.BodyScale, pf.Eye, pf.View, pf.FieldOfView, pf.Aspect, pf.TopDown, out var boxUv, slopes))
                {
                    continue;
                }

                pf.Set(SBoxNames[projected], boxUv);
                pf.Set(SNeckNames[projected], new Vector4(g.Neck, g.BodyScale));
                pf.Set(SSpineNames[projected], new Vector4(g.Spine, g.Exertion));
                pf.Set(SPelvisNames[projected], new Vector4(g.Pelvis, g.Seed));
                pf.Set(SLShNames[projected], new Vector4(g.LeftSh, g.GroundY));
                pf.Set(SRShNames[projected], new Vector4(g.RightSh, g.FadeWeight));
                pf.Set(SLThNames[projected], new Vector4(g.LeftTh, g.HasBackpack));
                pf.Set(SRThNames[projected], new Vector4(g.RightTh, g.WarmGate));
                projected++;
            }

            _lastSweatProjectedCount = projected;
            if (projected == 0)
            {
                EmptyPass(pf, firstScene, "uSweatMeta");
                return;
            }

            SetCommonSceneUniforms(pf, sunDir, sunDaylight, sunCol, skyAmb, lights, lightCount, slopes);
            pf.Set("uSweatMeta", new Vector4(projected, lightCount, sweatIntensity, sweatGlisten));
            pf.Set("uSweatLook", new Vector4(sweatBeads, sweatDarkening, simTime, sunStrength));
        }

        private static void PrepareDungPass(PostPassFrame pf)
        {
            bool firstScene = _warmDung && pf.HasScene;
            if (firstScene)
            {
                _warmDung = false;
                AnimalVrSurface.Ready(_context, "dung");
            }
            if (!pf.HasScene)
            {
                pf.Skip = true;
                _lastDungProjectedCount = 0;
                return;
            }

            int pileCount, lightCount;
            bool steamOn, fliesOn;
            float simTime, sunDaylight, sunStrength, skyAmb;
            Vector3 sunDir, sunCol;
            DungRenderEntry[] piles = null;
            PointLightEntry[] lights = null;

            lock (RenderLock)
            {
                pileCount = Math.Min(_renderPileCount, AnimalDungShader.MaxPiles);
                if (pileCount == 0)
                {
                    EmptyPass(pf, firstScene, "uDungMeta");
                    _lastDungProjectedCount = 0;
                    return;
                }
                lightCount = Math.Min(_renderLightCount, AnimalDungShader.MaxLights);
                steamOn = _renderDungSteam;
                fliesOn = _renderDungFlies;
                simTime = _renderSimTime;
                sunDir = _renderSunDir;
                sunCol = _renderSunCol;
                sunDaylight = _renderSunDaylight;
                sunStrength = _renderSunStrength;
                skyAmb = _renderSkyAmbient;
                piles = _dungScratch ??= new DungRenderEntry[AnimalDungShader.MaxPiles];
                lights = _lightScratch ??= new PointLightEntry[AnimalDungShader.MaxLights];
                Array.Copy(RenderPiles, piles, pileCount);
                if (lightCount > 0) Array.Copy(RenderLights, lights, lightCount);
            }

            Vector4 slopes = XrView.Slopes?.Invoke() ?? default;
            int projected = 0;
            for (int i = 0; i < pileCount; i++)
            {
                var p = piles[i];
                bool isDropping = p.AgeSec < 3.4f;
                float steamH = ((steamOn && p.Freshness > 0.05f) || (fliesOn && p.AgeSec > 3.5f))
                    ? (p.Height * 2.25f + 3.2f * p.Scale)
                    : p.Height;
                if (!AnimalSalivaMath.ComputeDungPileScreenBounds(
                    p.GroundPos, p.DropOrigin, p.Radius, p.Height, isDropping, steamH,
                    pf.Eye, pf.View, pf.FieldOfView, pf.Aspect, pf.TopDown, out var boxUv, slopes))
                {
                    continue;
                }

                pf.Set(DBoxNames[projected], boxUv);
                pf.Set(DPosNames[projected], new Vector4(p.GroundPos, p.Radius));
                pf.Set(DDropNames[projected], new Vector4(p.DropOrigin, p.AgeSec));
                pf.Set(DStateNames[projected], new Vector4(p.Height, p.Freshness, p.FadeOut, p.Seed));
                pf.Set(DDirNames[projected], new Vector4(p.FwdXz.X, p.FwdXz.Y, p.Scale, 0f));
                pf.Set(DColANames[projected], new Vector4(p.BaseLinear, (float)(int)p.Style));
                pf.Set(DColBNames[projected], new Vector4(p.FleckLinear, p.SteamTintMix));
                projected++;
            }

            _lastDungProjectedCount = projected;
            if (projected == 0)
            {
                EmptyPass(pf, firstScene, "uDungMeta");
                return;
            }

            SetCommonSceneUniforms(pf, sunDir, sunDaylight, sunCol, skyAmb, lights, lightCount, slopes);
            pf.Set("uDungMeta", new Vector4(projected, lightCount, steamOn ? 1f : 0f, sunStrength));
            pf.Set("uDungTime", new Vector4(simTime, fliesOn ? 1f : 0f, 0f, 0f));
        }

        private static void SetCommonSceneUniforms(
            PostPassFrame pf, Vector3 sunDir, float sunDaylight, Vector3 sunCol, float skyAmb,
            PointLightEntry[] lights, int lightCount, Vector4 slopes)
        {
            float tanY = MathF.Tan(pf.FieldOfView * 0.5f);
            float tanX = tanY * pf.Aspect;
            Vector4 shift = default;
            if (slopes.Y > slopes.X && slopes.W > slopes.Z)
            {
                tanX = (slopes.Y - slopes.X) * .5f;
                tanY = (slopes.W - slopes.Z) * .5f;
                shift = new Vector4(slopes.X + tanX, slopes.Z + tanY, 0, 0);
            }
            pf.Set("uRayShift", shift);
            Vector3 right = new(pf.View.M11, pf.View.M21, pf.View.M31);
            Vector3 up = new(pf.View.M12, pf.View.M22, pf.View.M32);
            Vector3 back = new(pf.View.M13, pf.View.M23, pf.View.M33);

            pf.Set("uCamEye", new Vector4(pf.Eye, tanX));
            pf.Set("uCamRight", new Vector4(right, pf.TopDown ? 1f : 0f));
            pf.Set("uCamUp", new Vector4(up, tanY));
            pf.Set("uCamBack", new Vector4(back, pf.Aspect));
            pf.Set("uSunDir", new Vector4(sunDir, sunDaylight));
            pf.Set("uSunCol", new Vector4(sunCol, skyAmb));

            for (int i = 0; i < lightCount; i++)
            {
                var l = lights[i];
                pf.Set(LightPosNames[i], new Vector4(l.WorldPos, l.Radius));
                pf.Set(LightColNames[i], new Vector4(l.Color, l.Intensity));
            }
        }

        public static bool TriggerNearestDump(DungDietKind? explicitDiet)
        {
            if (!_hasNearest) return false;
            _pendingForceDiet = explicitDiet;
            _pendingForceDump = true;
            return true;
        }

        public static bool TriggerAllDumps(DungDietKind? explicitDiet)
        {
            if (!_hasNearest) return false;
            _pendingForceDiet = explicitDiet;
            _pendingForceAllDumps = true;
            return true;
        }

        public static void ClearDungPiles()
        {
            _pendingClearDung = true;
            if (_dungPass != null) _dungPass.Enabled = false;
            lock (RenderLock)
            {
                _renderPileCount = 0;
            }
            _lastPileCount = 0;
            _lastDungProjectedCount = 0;
        }

        private static float Hash01(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                return (h & 0x00FFFFFFu) / (float)0x01000000u;
            }
        }

        private static void InitTerrainSampler(ModContext context)
        {
            _terrainHeightAt = null;
            if (context == null) return;
            try
            {
                object terrain = context.GetType().GetProperty("Terrain")?.GetValue(context);
                if (terrain == null) return;
                MethodInfo method = terrain.GetType().GetMethod("HeightAt", new[] { typeof(float), typeof(float) });
                if (method != null && method.ReturnType == typeof(float))
                {
                    _terrainHeightAt = (Func<float, float, float>)Delegate.CreateDelegate(
                        typeof(Func<float, float, float>), terrain, method);
                }
            }
            catch { _terrainHeightAt = null; }
        }

        private static bool TrySampleTerrainHeight(float x, float z, out float y)
        {
            y = 0f;
            var fn = _terrainHeightAt;
            if (fn == null) return false;
            try
            {
                float h = fn(x, z);
                if (!float.IsFinite(h)) return false;
                y = h;
                return true;
            }
            catch { return false; }
        }

        private static bool TrySampleAnimalRump(in AnimalCandidate cand, out Vector3 tipPos, out Vector3 exitDir)
        {
            tipPos = Vector3.Zero;
            exitDir = Vector3.Zero;
            if (_context == null || cand.Id.IsNone) return false;

            Vector3? primary = !string.IsNullOrEmpty(cand.DungExitBone)
                ? _context.DrawnAt(EffectAnchor.Bone(cand.Id, cand.DungExitBone, cand.DungExitOffset))
                : null;
            Vector3? fallback = !string.IsNullOrEmpty(cand.DungExitFallbackBone)
                ? _context.DrawnAt(EffectAnchor.Bone(cand.Id, cand.DungExitFallbackBone, cand.DungFallbackOffset))
                : null;
            Vector3? garruTailFallback = cand.Species == AnimalSpeciesKind.Garru
                ? _context.DrawnAt(EffectAnchor.Bone(cand.Id, "Bip01 Tail", new Vector3(5.40f, 0.00f, 0.40f)))
                : null;

            Vector3? tip = primary ?? fallback ?? garruTailFallback;
            if (!tip.HasValue) return false;

            tipPos = tip.Value;
            Vector3? dirBase = !string.IsNullOrEmpty(cand.DungExitFallbackBone)
                ? _context.DrawnAt(EffectAnchor.Bone(cand.Id, cand.DungExitFallbackBone))
                : null;
            Vector3? dirRef = dirBase ?? fallback;
            if (dirRef.HasValue && Vector3.DistanceSquared(tipPos, dirRef.Value) > 0.04f)
            {
                exitDir = Vector3.Normalize(tipPos - dirRef.Value);
            }
            return true;
        }

        private static void SpawnDungPile(
            AnimalDungConfigData cfg,
            in AnimalCandidate cand,
            DungDietKind? overrideDiet,
            Vector3 exitPos,
            Vector3 exitDir,
            float yawRad,
            float seed,
            uint sequenceSalt)
        {
            float baseScale = Math.Clamp(cand.Scale * cfg.DungScale, 0.25f, 3.5f);
            float visualScale = Math.Clamp(baseScale * MathF.Max(cand.DungRadiusMul, cand.DungHeightMul), 0.25f, 3.5f);

            Vector2 fwd = new(MathF.Sin(yawRad), MathF.Cos(yawRad));
            if (fwd.LengthSquared() < 1e-4f) fwd = new Vector2(0f, 1f);
            else fwd = Vector2.Normalize(fwd);

            Vector2 exitXz = new(exitDir.X, exitDir.Z);
            Vector2 projXz = exitXz.LengthSquared() > 0.15f * 0.15f ? Vector2.Normalize(exitXz) : -fwd;

            float arcPush = cand.DungArcPush * cand.Scale;
            float gx = exitPos.X + projXz.X * arcPush;
            float gz = exitPos.Z + projXz.Y * arcPush;

            float safeGroundY = float.IsFinite(cand.GroundY) ? cand.GroundY : exitPos.Y - 12f;
            if (TrySampleTerrainHeight(gx, gz, out float terrainY) && MathF.Abs(terrainY - safeGroundY) < 18f)
            {
                safeGroundY = terrainY;
            }
            float safeExitY = MathF.Max(exitPos.Y, safeGroundY + 2.0f * visualScale);

            DungDietKind diet;
            if (overrideDiet.HasValue)
            {
                diet = overrideDiet.Value;
            }
            else
            {
                DietMemories.TryGetValue(cand.Id, out var mem);
                uint salt = (uint)cand.Id.GetHashCode() ^ (sequenceSalt * 0x9E3779B9u);
                diet = AnimalDiet.SelectDiet(
                    cand.Species,
                    mem?.LastEaten,
                    mem?.CarriedFood,
                    new Vector3(gx, safeGroundY, gz),
                    salt,
                    cfg.DietColorsEnabled,
                    cfg.DietColorVariety,
                    cfg.ForcedDiet);
            }

            if (ActivePiles.Count >= MaxActivePiles)
            {
                StopPileFlies(ActivePiles[0]);
                ActivePiles.RemoveAt(0);
            }

            Vector3 dropOrig = new(exitPos.X, safeExitY, exitPos.Z);
            Vector3 groundPos = new(gx, safeGroundY, gz);
            float pileRadius = 5.4f * baseScale * cand.DungRadiusMul;
            float pileHeight = 4.2f * baseScale * cand.DungHeightMul;

            ActivePiles.Add(new DungPile
            {
                OwnerId = cand.Id,
                Species = cand.Species,
                Style = cand.DungStyle,
                Diet = diet,
                GroundPos = groundPos,
                DropOrigin = dropOrig,
                FwdXz = fwd,
                Scale = visualScale,
                Radius = Math.Clamp(pileRadius, 1.4f, 12.0f),
                Height = Math.Clamp(pileHeight, 1.0f, 9.0f),
                Seed = seed,
                SpawnSimTime = _simTimeAccum,
                LifetimeSec = Math.Clamp(cfg.DungLifetimeSec, 30f, 3600f),
            });
            if (cfg.SoundEffectsEnabled && cfg.DungSoundEnabled && cfg.SoundVolume > .01f)
                AnimalSoundEngine.TriggerDump(groundPos, dropOrig, visualScale, seed, cfg.SoundVolume, cand.AudioPitch, cand.DungStyle);
        }

        private static bool IsAnimalDeadOrKnockedOut(CharacterSnapshot c)
        {
            var body = c.Body;
            return AnimalSalivaMath.IsDeadOrKnockedOutState(
                hasFlies: c.HasFlies,
                down: c.Down,
                standing: c.Standing,
                hasRagdoll: c.Ragdoll != null,
                isCarried: !c.CarriedBy.IsNone,
                hasBody: body.HasValue,
                bodyDead: body.HasValue && body.Value.Dead,
                bodyUnconscious: body.HasValue && body.Value.Unconscious,
                bodyComa: body.HasValue && body.Value.Coma,
                bodyPlayingDead: body.HasValue && body.Value.PlayingDead,
                bodyKoTimer: body.HasValue ? body.Value.KoTimer : 0f,
                bodyBeingEaten: body.HasValue && body.Value.BeingEaten);
        }

        private static bool CanAnimalDung(CharacterSnapshot c) =>
            AnimalSalivaMath.CanAnimalDungState(
                deadOrKo: IsAnimalDeadOrKnockedOut(c),
                down: c.Down,
                conscious: c.Conscious,
                standing: c.Standing,
                asleep: c.Asleep,
                inBed: c.InBed,
                imprisoned: c.Imprisoned,
                isCarried: !c.CarriedBy.IsNone);

        private static EffectAnchor BuildFlyAnchor(DungPile p) =>
            EffectAnchor.At(p.GroundPos + new Vector3(0f, p.Height * 0.95f, 0f))
                .Scaled(Math.Clamp(1.05f * p.Scale, 0.50f, 2.2f));

        private static void UpdateDungPilesHost(AnimalDungConfigData cfg, Vector3 camEye, float maxDistSq)
        {
            DungCandidates.Clear();
            if (ActivePiles.Count == 0) return;

            if (!cfg.DungEnabled)
            {
                ClearActivePilesHost();
                return;
            }

            double wallNow = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            float flyRangeSq = MathF.Min(maxDistSq, 160f * 160f);
            bool canFlies = cfg.DungFlies && _context != null && _context.HasEffect("Fly-particle");

            for (int i = ActivePiles.Count - 1; i >= 0; i--)
            {
                var p = ActivePiles[i];
                double age = _simTimeAccum - p.SpawnSimTime;
                if (age < 0.0) age = 0.0;
                if (age >= p.LifetimeSec)
                {
                    StopPileFlies(p);
                    ActivePiles.RemoveAt(i);
                    continue;
                }

                float ageSec = (float)age;
                if (ageSec < 2.6f && !p.OwnerId.IsNone)
                {
                    for (int k = 0; k < Candidates.Count; k++)
                    {
                        if (Candidates[k].Id == p.OwnerId && TrySampleAnimalRump(Candidates[k], out Vector3 liveTip, out _))
                        {
                            p.DropOrigin = new Vector3(liveTip.X, MathF.Max(liveTip.Y, p.GroundPos.Y + 2.0f * p.Scale), liveTip.Z);
                            break;
                        }
                    }
                }

                float freshness = 1.0f - AnimalSalivaMath.SmoothStep(15.0f, 120.0f, ageSec);
                float fadeOut = 1.0f - AnimalSalivaMath.SmoothStep(p.LifetimeSec - 20.0f, p.LifetimeSec, ageSec);
                float distSq = Vector3.DistanceSquared(p.GroundPos, camEye);

                if (canFlies && ageSec > 5.0f && ageSec < p.LifetimeSec - 18.0f && distSq <= flyRangeSq)
                {
                    if (!p.FliesActive || wallNow - p.LastFlyRenewWallSec >= 2.0)
                    {
                        try
                        {
                            p.FliesActive = _context.KeepEffect("Fly-particle", BuildFlyAnchor(p), 4.0f);
                            p.LastFlyRenewWallSec = wallNow;
                        }
                        catch { }
                    }
                }
                else if (p.FliesActive)
                {
                    StopPileFlies(p);
                }

                if (distSq > maxDistSq || fadeOut <= 0.01f) continue;

                var pal = AnimalDiet.GetPalette(p.Diet);
                DungCandidates.Add(new DungRenderEntry
                {
                    GroundPos = p.GroundPos,
                    DropOrigin = p.DropOrigin,
                    FwdXz = p.FwdXz,
                    Scale = p.Scale,
                    Radius = p.Radius,
                    Height = p.Height,
                    AgeSec = ageSec,
                    Freshness = freshness,
                    FadeOut = fadeOut,
                    Seed = p.Seed,
                    Style = p.Style,
                    BaseLinear = pal.BaseLinear,
                    FleckLinear = pal.FleckLinear,
                    SteamTintMix = pal.SteamTintMix,
                    DistSq = distSq,
                });
            }

            if (DungCandidates.Count > 1) DungCandidates.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
        }

        private static void StopPileFlies(DungPile p)
        {
            if (!p.FliesActive || _context == null) return;
            p.FliesActive = false;
            try { _context.StopEffect("Fly-particle", BuildFlyAnchor(p)); } catch { }
        }

        private static void ClearActivePilesHost()
        {
            for (int i = 0; i < ActivePiles.Count; i++) StopPileFlies(ActivePiles[i]);
            ActivePiles.Clear();
            DungCandidates.Clear();
            AnimalSoundEngine.StopLiveStreams();
        }

        private static void DisableRender()
        {
            if (_salivaPass != null) _salivaPass.Enabled = _warmSaliva;
            if (_sweatPass != null) _sweatPass.Enabled = _warmSweat;
            if (_dungPass != null) _dungPass.Enabled = _warmDung;
            AnimalSoundEngine.StopLiveStreams();
            lock (RenderLock)
            {
                _renderAnimalCount = 0;
                _renderSweatCount = 0;
                _renderPileCount = 0;
                _renderLightCount = 0;
            }
            _lastDrawnCount = 0;
            _lastProjectedCount = 0;
            _lastSweatDrawnCount = 0;
            _lastSweatProjectedCount = 0;
            _lastPileCount = ActivePiles.Count;
            _lastDungProjectedCount = 0;
            _lastLightCount = 0;
            _hasNearest = false;
        }

        private static void ResetTracking()
        {
            ActiveAnimalIds.Clear();
            DietMemories.Clear();
            Tracked.Clear();
            ClearActivePilesHost();
            AnimalSoundEngine.StopAll();
            _pendingForceDump = false;
            _pendingForceAllDumps = false;
            _pendingForceDiet = null;
            _pendingClearDung = false;
            DisableRender();
            _lastDetectedCount = 0;
        }

        private static void PruneStaleTracked()
        {
            PruneIds.Clear();
            long cutoff = _frameCounter - 240;
            foreach (var kv in Tracked)
            {
                if (kv.Value.LastSeenFrame < cutoff) PruneIds.Add(kv.Key);
            }
            for (int i = 0; i < PruneIds.Count; i++)
            {
                Tracked.Remove(PruneIds[i]);
                ActiveAnimalIds.TryRemove(PruneIds[i], out _);
                DietMemories.TryRemove(PruneIds[i], out _);
            }
        }

        public static string StatusJson()
        {
            var cfg = AnimalDungConfig.Current;
            object nearestObj = null;
            if (_hasNearest)
            {
                DietMemories.TryGetValue(_lastNearest.Id, out var mem);
                nearestObj = new
                {
                    id = _lastNearest.Id.ToString(),
                    species = _lastNearest.Species.ToString(),
                    style = _lastNearest.DungStyle.ToString(),
                    scale = MathF.Round(_lastNearest.Scale, 3),
                    jaw_gap = MathF.Round(_lastNearest.JawGap, 3),
                    last_eaten = mem?.LastEaten?.ToString(),
                    carried_food = mem?.CarriedFood?.ToString(),
                };
            }

            object latestPileObj = null;
            if (ActivePiles.Count > 0)
            {
                var lp = ActivePiles[^1];
                float age = (float)Math.Max(0.0, _simTimeAccum - lp.SpawnSimTime);
                float fresh = 1.0f - AnimalSalivaMath.SmoothStep(15.0f, 120.0f, age);
                latestPileObj = new
                {
                    species = lp.Species.ToString(),
                    style = lp.Style.ToString(),
                    diet = lp.Diet.ToString(),
                    ground = new[] { MathF.Round(lp.GroundPos.X, 2), MathF.Round(lp.GroundPos.Y, 2), MathF.Round(lp.GroundPos.Z, 2) },
                    drop = new[] { MathF.Round(lp.DropOrigin.X, 2), MathF.Round(lp.DropOrigin.Y, 2), MathF.Round(lp.DropOrigin.Z, 2) },
                    age = MathF.Round(age, 2),
                    fresh = MathF.Round(fresh, 2),
                    radius = MathF.Round(lp.Radius, 2),
                    height = MathF.Round(lp.Height, 2),
                    flies_active = lp.FliesActive,
                    lifetime = MathF.Round(lp.LifetimeSec, 1),
                };
            }

            return JsonSerializer.Serialize(new
            {
                on = cfg.On,
                preset = cfg.Preset,
                garru_yield = _yieldGarruToLegacyMod,
                animals_detected = _lastDetectedCount,
                animals_drawn = _lastDrawnCount,
                projected = _lastProjectedCount,
                pass_enabled = _salivaPass != null && _salivaPass.Enabled,
                pass_fault = _salivaPass?.Fault,
                sweat_enabled = _sweatPass != null && _sweatPass.Enabled,
                sweat_drawn = _lastSweatDrawnCount,
                sweat_projected = _lastSweatProjectedCount,
                sweat_fault = _sweatPass?.Fault,
                dung_enabled = _dungPass != null && _dungPass.Enabled,
                dung_piles = _lastPileCount,
                dung_projected = _lastDungProjectedCount,
                dung_fault = _dungPass?.Fault,
                diet_colors = cfg.DietColorsEnabled,
                forced_diet = cfg.ForcedDiet,
                sun_daylight = MathF.Round(_lastSunDaylight, 3),
                lights_used = _lastLightCount,
                sfx_enabled = cfg.SoundEffectsEnabled,
                dung_sfx_enabled = cfg.DungSoundEnabled,
                sfx_streams = AnimalSoundEngine.ActiveStreamCount,
                nearest = nearestObj,
                latest_pile = latestPileObj,
            });
        }
    }
}

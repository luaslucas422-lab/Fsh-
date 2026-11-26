// Fsh - all tweakable values, built-in + custom presets, and applying them to the headset.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fsh
{
    public enum CamMode { FirstPersonSmooth, ThirdPersonFollow, FixedTripod, Orbit }

    [Serializable]
    public class FshProfile
    {
        public string name = "Custom";
        // Cast camera
        public float camFov = 90f;          // 40 - 130
        public float smoothness = 0.6f;     // 0 (raw) - 0.98 (super smooth)
        public CamMode camMode = CamMode.FirstPersonSmooth;
        // Headset render (system-wide, via setprop)
        public float resScale = 1.0f;       // x 1680x1760 per eye (Quest 3 default)
        public int refreshRate = 90;        // 72 / 80 / 90 / 120
        public int foveation = 2;           // 0 off - 4 max
        public bool dynamicFoveation = true;
        public bool sharpen = true;         // Fsh's own space only (no system prop for this)
        public int cpuLevel = 2;            // 0 - 5
        public int gpuLevel = 3;            // 0 - 5

        public FshProfile Clone() => (FshProfile)MemberwiseClone();
    }

    [Serializable] class CustomList { public List<FshProfile> items = new List<FshProfile>(); }

    public static class FshSettings
    {
        public const int BaseW = 1680, BaseH = 1760;
        public static readonly int[] RefreshRates = { 72, 80, 90, 120 };

        public static readonly FshProfile[] BuiltIn =
        {
            new FshProfile { name = "Smooth",        camFov = 90,  smoothness = 0.85f, camMode = CamMode.FirstPersonSmooth, resScale = 1.0f, refreshRate = 120, foveation = 3, cpuLevel = 3, gpuLevel = 3 },
            new FshProfile { name = "Cinematic",     camFov = 70,  smoothness = 0.95f, camMode = CamMode.Orbit,            resScale = 1.3f, refreshRate = 72,  foveation = 1, cpuLevel = 2, gpuLevel = 5 },
            new FshProfile { name = "Performance",   camFov = 100, smoothness = 0.4f,  camMode = CamMode.FirstPersonSmooth, resScale = 0.9f, refreshRate = 120, foveation = 4, cpuLevel = 5, gpuLevel = 4 },
            new FshProfile { name = "Battery Saver", camFov = 90,  smoothness = 0.6f,  camMode = CamMode.FirstPersonSmooth, resScale = 0.8f, refreshRate = 72,  foveation = 4, cpuLevel = 0, gpuLevel = 1, sharpen = false },
        };

        public static FshProfile Current = BuiltIn[0].Clone();
        public static List<FshProfile> Custom = new List<FshProfile>();

        static string CurPath => Path.Combine(Application.persistentDataPath, "fsh_current.json");
        static string CustomPath => Path.Combine(Application.persistentDataPath, "fsh_presets.json");

        public static void Load()
        {
            try { if (File.Exists(CurPath)) Current = JsonUtility.FromJson<FshProfile>(File.ReadAllText(CurPath)); } catch { }
            try { if (File.Exists(CustomPath)) Custom = JsonUtility.FromJson<CustomList>(File.ReadAllText(CustomPath)).items; } catch { }
        }

        public static void Save()
        {
            File.WriteAllText(CurPath, JsonUtility.ToJson(Current, true));
            File.WriteAllText(CustomPath, JsonUtility.ToJson(new CustomList { items = Custom }, true));
        }

        public static void SaveAsCustom()
        {
            var p = Current.Clone(); p.name = "My Preset " + (Custom.Count + 1);
            Custom.Add(p); Save();
        }

        /// Pushes render settings to the headset. They take effect in the NEXT game you launch.
        public static string ApplyToHeadset(FshProfile p)
        {
            using var adb = new FshAdb();
            if (!adb.Connect()) return "Not connected: " + adb.LastError;
            int w = Mathf.RoundToInt(BaseW * p.resScale), h = Mathf.RoundToInt(BaseH * p.resScale);
            string cmd =
                $"setprop debug.oculus.textureWidth {w}; setprop debug.oculus.textureHeight {h}; " +
                $"setprop debug.oculus.refreshRate {p.refreshRate}; " +
                $"setprop debug.oculus.foveation.level {p.foveation}; setprop debug.oculus.foveation.dynamic {(p.dynamicFoveation ? 1 : 0)}; " +
                $"setprop debug.oculus.cpuLevel {p.cpuLevel}; setprop debug.oculus.gpuLevel {p.gpuLevel}; echo done";
            string r = adb.Shell(cmd);
            return r.Contains("done") ? $"Applied {w}x{h} @ {p.refreshRate}Hz. Relaunch your game." : "Error: " + r;
        }

        public static string ResetHeadset()
        {
            using var adb = new FshAdb();
            if (!adb.Connect()) return "Not connected: " + adb.LastError;
            adb.Shell("for p in textureWidth textureHeight refreshRate foveation.level foveation.dynamic cpuLevel gpuLevel; do setprop debug.oculus.$p 0; done");
            return "Reset to Meta defaults.";
        }
    }
}

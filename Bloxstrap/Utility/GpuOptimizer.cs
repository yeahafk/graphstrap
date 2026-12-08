using System.IO;
using Microsoft.Win32;

namespace Bloxstrap.Utility
{
    public static class GpuOptimizer
    {
        private const string DisplayClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private const string UserGpuPrefsKey = @"Software\Microsoft\DirectX\UserGpuPreferences";

        public record GpuInfo(List<string> Names, bool HasNvidia, bool HasAmd);

        public static GpuInfo DetectGpus()
        {
            var names = new List<string>();
            bool hasNvidia = false;
            bool hasAmd = false;

            try
            {
                using var classKey = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
                if (classKey is not null)
                {
                    foreach (var subName in classKey.GetSubKeyNames())
                    {
                        if (!int.TryParse(subName, out _))
                            continue;

                        using var subKey = classKey.OpenSubKey(subName);
                        string? desc = subKey?.GetValue("DriverDesc") as string;
                        if (string.IsNullOrWhiteSpace(desc))
                            continue;

                        names.Add(desc);
                        if (desc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
                            hasNvidia = true;
                        if (desc.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                            desc.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                            hasAmd = true;
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::DetectGpus", ex);
            }

            return new GpuInfo(names, hasNvidia, hasAmd);
        }

        public static string ApplyMaxQuality()
        {
            var info = DetectGpus();
            var applied = new List<string>();

            // 1. Force Windows High-Performance GPU preference for Roblox & Graphstrap
            if (ApplyHighPerformanceGpuPreference())
                applied.Add("Windows High-Performance GPU preference");

            // 2. Apply NVIDIA quality tweaks if NVIDIA GPU is present
            if (info.HasNvidia && ApplyNvidiaMaxQuality())
                applied.Add("NVIDIA max quality settings");

            // 3. Apply AMD quality tweaks if AMD GPU is present
            if (info.HasAmd && ApplyAmdMaxQuality())
                applied.Add("AMD Radeon max quality settings");

            if (applied.Count == 0)
                return "No NVIDIA or AMD GPU tweaks could be written (check permissions).";

            return $"Applied: {string.Join(", ", applied)}.";
        }

        public static string ResetGpuTweaks()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(UserGpuPrefsKey, writable: true);
                if (key is not null)
                {
                    foreach (var exePath in GetTargetExecutables())
                        key.DeleteValue(exePath, throwOnMissingValue: false);
                }
                return "Cleared Windows GPU preference entries for Roblox.";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ResetGpuTweaks", ex);
                return "Could not reset GPU preferences.";
            }
        }

        private static IEnumerable<string> GetTargetExecutables()
        {
            var list = new List<string>();

            if (!string.IsNullOrEmpty(Paths.Application))
                list.Add(Paths.Application);

            string playerExe = Path.Combine(Paths.Versions, App.RobloxState.Prop.Player.VersionGuid ?? "", "RobloxPlayerBeta.exe");
            if (File.Exists(playerExe))
                list.Add(playerExe);

            return list;
        }

        private static bool ApplyHighPerformanceGpuPreference()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(UserGpuPrefsKey, writable: true);
                if (key is null)
                    return false;

                foreach (var exePath in GetTargetExecutables())
                    key.SetValue(exePath, "GpuPreference=2;", RegistryValueKind.String);

                return true;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ApplyHighPerformanceGpuPreference", ex);
                return false;
            }
        }

        private static bool ApplyNvidiaMaxQuality()
        {
            bool anyWritten = false;

            try
            {
                // Disable NVIDIA Ansel/Telemetry overhead & prefer high quality OpenGL/DX behavior where exposed in HKCU
                using var glKey = Registry.CurrentUser.CreateSubKey(@"Software\NVIDIA Corporation\Global\OpenGL\Settings", writable: true);
                if (glKey is not null)
                {
                    glKey.SetValue("AnisoLevel", 16, RegistryValueKind.DWord);
                    glKey.SetValue("TextureQuality", 2, RegistryValueKind.DWord);
                    anyWritten = true;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ApplyNvidiaMaxQuality(HKCU)", ex);
            }

            try
            {
                using var classKey = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
                if (classKey is not null)
                {
                    foreach (var subName in classKey.GetSubKeyNames())
                    {
                        if (!int.TryParse(subName, out _))
                            continue;

                        using var subKey = classKey.OpenSubKey(subName, writable: true);
                        string? desc = subKey?.GetValue("DriverDesc") as string;
                        if (desc is null || !desc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
                            continue;

                        // Prefer maximum performance & disable power-saving throttling where writable
                        subKey!.SetValue("PerfLevelSrc", 0x2222, RegistryValueKind.DWord);
                        subKey.SetValue("PowerMizerEnable", 1, RegistryValueKind.DWord);
                        subKey.SetValue("PowerMizerLevel", 1, RegistryValueKind.DWord);
                        subKey.SetValue("PowerMizerLevelAC", 1, RegistryValueKind.DWord);
                        anyWritten = true;
                    }
                }
            }
            catch
            {
                // HKLM write requires admin; HKCU preferences still apply cleanly
            }

            return anyWritten;
        }

        private static bool ApplyAmdMaxQuality()
        {
            bool anyWritten = false;

            try
            {
                using var amdKey = Registry.CurrentUser.CreateSubKey(@"Software\AMD\CN", writable: true);
                if (amdKey is not null)
                {
                    amdKey.SetValue("TextureFilteringQuality", 2, RegistryValueKind.DWord); // High Quality
                    amdKey.SetValue("AnisotropicFiltering", 16, RegistryValueKind.DWord);
                    amdKey.SetValue("SurfaceFormatOptimization", 0, RegistryValueKind.DWord); // Off = max quality
                    anyWritten = true;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ApplyAmdMaxQuality(HKCU)", ex);
            }

            try
            {
                using var classKey = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
                if (classKey is not null)
                {
                    foreach (var subName in classKey.GetSubKeyNames())
                    {
                        if (!int.TryParse(subName, out _))
                            continue;

                        using var subKey = classKey.OpenSubKey(subName, writable: true);
                        string? desc = subKey?.GetValue("DriverDesc") as string;
                        if (desc is null || (!desc.Contains("AMD", StringComparison.OrdinalIgnoreCase) && !desc.Contains("Radeon", StringComparison.OrdinalIgnoreCase)))
                            continue;

                        using var umdKey = subKey!.OpenSubKey("UMD", writable: true);
                        if (umdKey is not null)
                        {
                            umdKey.SetValue("AnisoType", EncodingBytes("2"), RegistryValueKind.Binary);      // Override
                            umdKey.SetValue("AnisoDegree", EncodingBytes("16"), RegistryValueKind.Binary);   // 16x
                            umdKey.SetValue("TFQ", EncodingBytes("2"), RegistryValueKind.Binary);            // High Quality
                            umdKey.SetValue("TextureOpt", EncodingBytes("0"), RegistryValueKind.Binary);     // Disable optimizations for max quality
                            anyWritten = true;
                        }
                    }
                }
            }
            catch
            {
                // HKLM write requires admin; HKCU preferences still apply cleanly
            }

            return anyWritten;
        }

        private static byte[] EncodingBytes(string value) => System.Text.Encoding.ASCII.GetBytes(value + "\0");
    }
}

using System.IO;
using Microsoft.Win32;

namespace Bloxstrap.Utility
{
    public static class GpuOptimizer
    {
        private const string DisplayClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private const string UserGpuPrefsKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        private const string AppCompatLayersKey = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
        private const string GameBarKey = @"Software\Microsoft\GameBar";
        private const string GameDvrKey = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
        private const string GameConfigStoreKey = @"System\GameConfigStore";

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

            if (ApplyHighPerformanceGpuPreference())
                applied.Add("High-Performance GPU");

            if (ApplyFullscreenAndDpiCompat())
                applied.Add("Disable Fullscreen Optimizations + High-DPI Override");

            if (ApplyWindowsGamingTweaks())
                applied.Add("Windows Game Mode + GameDVR Off");

            if (info.HasNvidia && ApplyNvidiaMaxQuality())
                applied.Add("NVIDIA quality settings");

            if (info.HasAmd && ApplyAmdMaxQuality())
                applied.Add("AMD Radeon quality settings");

            if (applied.Count == 0)
                return "No Windows or GPU tweaks could be written.";

            return $"Applied: {string.Join(", ", applied)}.";
        }

        public static string ResetGpuTweaks()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(UserGpuPrefsKey, writable: true))
                {
                    if (key is not null)
                    {
                        foreach (var exePath in GetTargetExecutables())
                            key.DeleteValue(exePath, throwOnMissingValue: false);
                    }
                }

                using (var compatKey = Registry.CurrentUser.OpenSubKey(AppCompatLayersKey, writable: true))
                {
                    if (compatKey is not null)
                    {
                        foreach (var exePath in GetTargetExecutables())
                            compatKey.DeleteValue(exePath, throwOnMissingValue: false);
                    }
                }

                return "Cleared Windows GPU, Fullscreen Optimization, and High-DPI compatibility overrides for Roblox.";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ResetGpuTweaks", ex);
                return "Could not reset Windows/GPU preferences.";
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

        private static bool ApplyFullscreenAndDpiCompat()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(AppCompatLayersKey, writable: true);
                if (key is null)
                    return false;

                bool wroteAny = false;
                string playerExe = Path.Combine(Paths.Versions, App.RobloxState.Prop.Player.VersionGuid ?? "", "RobloxPlayerBeta.exe");
                if (File.Exists(playerExe))
                {
                    key.SetValue(playerExe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE", RegistryValueKind.String);
                    wroteAny = true;
                }

                return wroteAny;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ApplyFullscreenAndDpiCompat", ex);
                return false;
            }
        }

        private static bool ApplyWindowsGamingTweaks()
        {
            bool anyWritten = false;

            try
            {
                using var gameBar = Registry.CurrentUser.CreateSubKey(GameBarKey, writable: true);
                if (gameBar is not null)
                {
                    gameBar.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                    gameBar.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
                    anyWritten = true;
                }

                using var gameDvr = Registry.CurrentUser.CreateSubKey(GameDvrKey, writable: true);
                if (gameDvr is not null)
                {
                    gameDvr.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);
                    anyWritten = true;
                }

                using var gameConfig = Registry.CurrentUser.CreateSubKey(GameConfigStoreKey, writable: true);
                if (gameConfig is not null)
                {
                    gameConfig.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                    anyWritten = true;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuOptimizer::ApplyWindowsGamingTweaks", ex);
            }

            return anyWritten;
        }

        private static bool ApplyNvidiaMaxQuality()
        {
            bool anyWritten = false;

            try
            {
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
                    amdKey.SetValue("TextureFilteringQuality", 2, RegistryValueKind.DWord);
                    amdKey.SetValue("AnisotropicFiltering", 16, RegistryValueKind.DWord);
                    amdKey.SetValue("SurfaceFormatOptimization", 0, RegistryValueKind.DWord);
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
                            umdKey.SetValue("AnisoType", EncodingBytes("2"), RegistryValueKind.Binary);
                            umdKey.SetValue("AnisoDegree", EncodingBytes("16"), RegistryValueKind.Binary);
                            umdKey.SetValue("TFQ", EncodingBytes("2"), RegistryValueKind.Binary);
                            umdKey.SetValue("TextureOpt", EncodingBytes("0"), RegistryValueKind.Binary);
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

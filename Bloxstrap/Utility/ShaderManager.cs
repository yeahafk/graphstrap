using System.Net.Http;
using System.Reflection;

namespace Bloxstrap.Utility
{
    public static class ShaderManager
    {
        private const string PresetFileName = "UniShaders.ini";
        private const string EmbeddedResourceName = "Bloxstrap.Resources.UniShaders.ini";
        private const string UnishadeExeUrl = "https://github.com/OMouta/Unishade/releases/download/v0.6.3/Unishade.exe";
        private const string UnishadeUiDllUrl = "https://github.com/OMouta/Unishade/releases/download/v0.6.3/UnishadeUi.dll";

        private static string UnishadeDir => Path.Combine(Paths.Base, "Unishade");
        private static string UnishadeExePath => Path.Combine(UnishadeDir, "Unishade.exe");
        private static string UnishadeUiDllPath => Path.Combine(UnishadeDir, "UnishadeUi.dll");
        private static string EffectsShadersDir => Path.Combine(UnishadeDir, "reshade-shaders", "Shaders");

        public static bool IsUnishadeInstalled =>
            File.Exists(UnishadeExePath) && File.Exists(UnishadeUiDllPath);

        public static bool IsUnishadeRunning =>
            Utilities.GetProcessesSafe().Any(p => p.ProcessName.Equals("Unishade", StringComparison.OrdinalIgnoreCase));

        public static async Task<string> SetEnabledAsync(bool enabled, Action<string>? onProgress = null)
        {
            App.Settings.Prop.ShadersEnabled = enabled;
            App.Settings.Save();

            if (!enabled)
            {
                StopUnishade();
                WriteGamesIni(enabled: false);
                return "Shaders turned OFF (Unishade stopped).";
            }

            try
            {
                Directory.CreateDirectory(UnishadeDir);

                if (!IsUnishadeInstalled)
                {
                    onProgress?.Invoke("Downloading Unishade overlay host (first time only)...");
                    await DownloadFileAsync(UnishadeExeUrl, UnishadeExePath);
                    await DownloadFileAsync(UnishadeUiDllUrl, UnishadeUiDllPath);
                }

                WriteGamesIni(enabled: true);
                WritePresetAndConfig();

                if (!Directory.Exists(EffectsShadersDir))
                {
                    onProgress?.Invoke("Downloading ReShade .fx shaders for UniShaders.ini (first time only)...");
                    await RunInstallEffectsAsync();
                }

                EnsureRunning();
                return "Shaders turned ON! Unishade is active with UniShaders.ini (press Home in Roblox to open the shader menu).";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShaderManager::SetEnabledAsync", ex);
                return $"Could not start shaders: {ex.Message}";
            }
        }

        public static void EnsureRunningIfEnabled()
        {
            if (!App.Settings.Prop.ShadersEnabled)
                return;

            if (!IsUnishadeInstalled)
                return;

            WriteGamesIni(enabled: true);
            WritePresetAndConfig();
            EnsureRunning();
        }

        private static void EnsureRunning()
        {
            if (IsUnishadeRunning || !IsUnishadeInstalled)
                return;

            Process.Start(new ProcessStartInfo
            {
                FileName = UnishadeExePath,
                WorkingDirectory = UnishadeDir,
                UseShellExecute = false
            });
        }

        private static void StopUnishade()
        {
            foreach (var proc in Utilities.GetProcessesSafe()
                .Where(p => p.ProcessName.Equals("Unishade", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    proc.Kill(true);
                }
                catch
                {
                    // Ignore already exited
                }
            }
        }

        private static async Task DownloadFileAsync(string url, string destPath)
        {
            using var response = await App.HttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            string tempPath = destPath + ".tmp";
            await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fs);
            }
            File.Move(tempPath, destPath, true);
        }

        private static async Task RunInstallEffectsAsync()
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = UnishadeExePath,
                Arguments = "--install-effects",
                WorkingDirectory = UnishadeDir,
                CreateNoWindow = true,
                UseShellExecute = false
            });

            if (proc is not null)
                await proc.WaitForExitAsync();
        }

        private static void WriteGamesIni(bool enabled)
        {
            if (!Directory.Exists(UnishadeDir))
                return;

            string gamesIniPath = Path.Combine(UnishadeDir, "games.ini");
            string content =
                "[Games]\r\n" +
                "Count=1\r\n\r\n" +
                "[Game0]\r\n" +
                "Executable=RobloxPlayerBeta.exe\r\n" +
                "Name=Roblox\r\n" +
                $"Enabled={(enabled ? "1" : "0")}\r\n";

            File.WriteAllText(gamesIniPath, content);
        }

        private static void WritePresetAndConfig()
        {
            string presetsDir = Path.Combine(UnishadeDir, "presets");
            string robloxPresetsDir = Path.Combine(presetsDir, "Roblox");
            Directory.CreateDirectory(presetsDir);
            Directory.CreateDirectory(robloxPresetsDir);

            string mainPresetPath = Path.Combine(presetsDir, PresetFileName);
            string robloxPresetPath = Path.Combine(robloxPresetsDir, PresetFileName);

            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResourceName))
            {
                if (stream is not null)
                {
                    using var fs1 = new FileStream(mainPresetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
                    stream.CopyTo(fs1);
                    stream.Position = 0;
                    using var fs2 = new FileStream(robloxPresetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
                    stream.CopyTo(fs2);
                }
            }

            string iniPath = Path.Combine(UnishadeDir, "Unishade.ini");
            var lines = File.Exists(iniPath) ? File.ReadAllLines(iniPath).ToList() : new List<string>();
            SetIniKey(lines, "GENERAL", "PresetPath", $"presets/{PresetFileName}");
            SetIniKey(lines, "GAMEPRESETS", "Roblox", $"presets/Roblox/{PresetFileName}");
            File.WriteAllLines(iniPath, lines);
        }

        private static void SetIniKey(List<string> lines, string section, string key, string value)
        {
            int sectionIdx = -1;
            int nextSectionIdx = lines.Count;

            for (int i = 0; i < lines.Count; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
                {
                    if (sectionIdx != -1)
                    {
                        nextSectionIdx = i;
                        break;
                    }
                    if (trimmed.Equals($"[{section}]", StringComparison.OrdinalIgnoreCase))
                        sectionIdx = i;
                }
            }

            if (sectionIdx == -1)
            {
                if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[^1]))
                    lines.Add("");
                lines.Add($"[{section}]");
                lines.Add($"{key}={value}");
                return;
            }

            for (int i = sectionIdx + 1; i < nextSectionIdx; i++)
            {
                if (lines[i].TrimStart().StartsWith($"{key}=", StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = $"{key}={value}";
                    return;
                }
            }

            lines.Insert(sectionIdx + 1, $"{key}={value}");
        }
    }
}

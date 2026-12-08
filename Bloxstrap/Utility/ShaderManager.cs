using System.IO.Compression;
using System.Net.Http;
using System.Reflection;

namespace Bloxstrap.Utility
{
    public static class ShaderManager
    {
        private static (string FileName, string ResourceName) GetActivePresetInfo()
        {
            string preset = App.Settings.Prop.ShaderPreset;
            if (string.Equals(preset, "InnerBloom", StringComparison.OrdinalIgnoreCase))
                return ("innerbloom.ini", "Bloxstrap.Resources.innerbloom.ini");

            return ("UniShaders.ini", "Bloxstrap.Resources.UniShaders.ini");
        }
        private const string UnishadeExeUrl = "https://github.com/OMouta/Unishade/releases/download/v0.7.0-beta.4/Unishade.exe";
        private const string EffectPackagesUrl = "https://raw.githubusercontent.com/crosire/reshade-shaders/list/EffectPackages.ini";

        private static string UnishadeDir => Path.Combine(Paths.Base, "Unishade");
        private static string UnishadeExePath => Path.Combine(UnishadeDir, "Unishade.exe");
        private static string UnishadeVersionMarker => Path.Combine(UnishadeDir, "unishade_0.7.0-beta.4.ok");
        private static string EffectsShadersDir => Path.Combine(UnishadeDir, "reshade-shaders", "Shaders");

        public static bool IsUnishadeInstalled =>
            File.Exists(UnishadeExePath) && File.Exists(UnishadeVersionMarker);

        public static bool AreEffectsInstalled =>
            Directory.Exists(EffectsShadersDir) &&
            Directory.EnumerateFiles(EffectsShadersDir, "*.fx", SearchOption.AllDirectories).Any();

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
                    onProgress?.Invoke("Downloading Unishade v0.7.0 (built-in ReShade engine)...");
                    StopUnishade();
                    foreach (string legacy in new[] { "UnishadeUi.dll", "dxgi.dll" })
                    {
                        string p = Path.Combine(UnishadeDir, legacy);
                        if (File.Exists(p))
                            File.Delete(p);
                    }
                    await DownloadFileAsync(UnishadeExeUrl, UnishadeExePath);
                    File.WriteAllText(UnishadeVersionMarker, "0.7.0-beta.4");
                }

                if (!AreEffectsInstalled)
                {
                    onProgress?.Invoke("Downloading ReShade .fx shader packages (first time only)...");
                    await InstallAllEffectsAsync(onProgress);
                }

                WriteGamesIni(enabled: true);
                WritePresetAndConfig();
                EnsureRunning();

                int fxCount = Directory.Exists(EffectsShadersDir)
                    ? Directory.GetFiles(EffectsShadersDir, "*.fx", SearchOption.AllDirectories).Length
                    : 0;

                (string presetFileName, _) = GetActivePresetInfo();
                return $"Shaders turned ON! {fxCount} ReShade .fx shaders installed and Unishade is running with {presetFileName} (press Home in Roblox to open the menu).";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShaderManager::SetEnabledAsync", ex);
                return $"Could not start shaders: {ex.Message}";
            }
        }

        public static void EnsureRunningIfEnabled()
        {
            if (!App.Settings.Prop.ShadersEnabled || !IsUnishadeInstalled)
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

        private static async Task InstallAllEffectsAsync(Action<string>? onProgress)
        {
            string iniText = await App.HttpClient.GetStringAsync(EffectPackagesUrl);
            var packages = ParseEffectPackages(iniText);
            if (packages.Count == 0)
                throw new InvalidOperationException("EffectPackages.ini returned no shader packages.");

            Directory.CreateDirectory(EffectsShadersDir);
            Directory.CreateDirectory(Path.Combine(UnishadeDir, "reshade-shaders", "Textures"));

            int done = 0;
            using var gate = new SemaphoreSlim(4);
            var tasks = packages.Select(async pkg =>
            {
                await gate.WaitAsync();
                try
                {
                    using var stream = await App.HttpClient.GetStreamAsync(pkg.DownloadUrl);
                    using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

                    string shaderDest = ResolveRelativePath(pkg.InstallPath, EffectsShadersDir);
                    string texDest = ResolveRelativePath(pkg.TextureInstallPath, Path.Combine(UnishadeDir, "reshade-shaders", "Textures"));

                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name))
                            continue;

                        string normalized = entry.FullName.Replace('\\', '/');
                        string? subPath = null;
                        string? baseDest = null;

                        int shadersIdx = normalized.IndexOf("/Shaders/", StringComparison.OrdinalIgnoreCase);
                        int texIdx = normalized.IndexOf("/Textures/", StringComparison.OrdinalIgnoreCase);

                        if (shadersIdx >= 0)
                        {
                            subPath = normalized[(shadersIdx + "/Shaders/".Length)..];
                            baseDest = shaderDest;
                        }
                        else if (texIdx >= 0)
                        {
                            subPath = normalized[(texIdx + "/Textures/".Length)..];
                            baseDest = texDest;
                        }
                        else if (entry.Name.EndsWith(".fx", StringComparison.OrdinalIgnoreCase) ||
                                 entry.Name.EndsWith(".fxh", StringComparison.OrdinalIgnoreCase))
                        {
                            subPath = entry.Name;
                            baseDest = shaderDest;
                        }

                        if (subPath is null || baseDest is null)
                            continue;

                        string fullOut = Path.GetFullPath(Path.Combine(baseDest, subPath));
                        if (!fullOut.StartsWith(Path.GetFullPath(UnishadeDir), StringComparison.OrdinalIgnoreCase))
                            continue;

                        Directory.CreateDirectory(Path.GetDirectoryName(fullOut)!);
                        using var entryStream = entry.Open();
                        await using var outFs = new FileStream(fullOut, FileMode.Create, FileAccess.Write, FileShare.None);
                        await entryStream.CopyToAsync(outFs);
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine("ShaderManager::InstallAllEffectsAsync", $"Skipped {pkg.Name}: {ex.Message}");
                }
                finally
                {
                    int current = Interlocked.Increment(ref done);
                    onProgress?.Invoke($"Installing ReShade shaders ({current}/{packages.Count}): {pkg.Name}...");
                    gate.Release();
                }
            });

            await Task.WhenAll(tasks);
        }

        private static string ResolveRelativePath(string? iniRelPath, string fallback)
        {
            if (string.IsNullOrWhiteSpace(iniRelPath))
                return fallback;

            string cleaned = iniRelPath.Trim().TrimStart('.', '\\', '/');
            return Path.GetFullPath(Path.Combine(UnishadeDir, cleaned));
        }

        private record EffectPackage(string Name, string DownloadUrl, string? InstallPath, string? TextureInstallPath);

        private static List<EffectPackage> ParseEffectPackages(string text)
        {
            var list = new List<EffectPackage>();
            string? name = null, url = null, install = null, texInstall = null;

            void Flush()
            {
                if (!string.IsNullOrWhiteSpace(url))
                    list.Add(new EffectPackage(name ?? "Package", url, install, texInstall));
                name = url = install = texInstall = null;
            }

            foreach (string rawLine in text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                string line = rawLine.Trim();
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    Flush();
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;

                string k = line[..eq].Trim();
                string v = line[(eq + 1)..].Trim();
                if (k.Equals("PackageName", StringComparison.OrdinalIgnoreCase)) name = v;
                else if (k.Equals("DownloadUrl", StringComparison.OrdinalIgnoreCase)) url = v;
                else if (k.Equals("InstallPath", StringComparison.OrdinalIgnoreCase)) install = v;
                else if (k.Equals("TextureInstallPath", StringComparison.OrdinalIgnoreCase)) texInstall = v;
            }
            Flush();
            return list;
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

        public static string ApplySelectedPreset()
        {
            if (!IsUnishadeInstalled)
                return $"Preset set to {App.Settings.Prop.ShaderPreset}. Turn Shaders On to install and apply it.";

            WritePresetAndConfig();
            (string presetFileName, _) = GetActivePresetInfo();
            return App.Settings.Prop.ShadersEnabled
                ? $"Switched active shader preset to {presetFileName} (restart Unishade or select it in the Home menu if Roblox is already open)."
                : $"Preset set to {presetFileName}. Turn Shaders On to activate.";
        }

        private static void WritePresetAndConfig()
        {
            (string presetFileName, string resourceName) = GetActivePresetInfo();

            string presetsDir = Path.Combine(UnishadeDir, "presets");
            string robloxPresetsDir = Path.Combine(presetsDir, "Roblox");
            Directory.CreateDirectory(presetsDir);
            Directory.CreateDirectory(robloxPresetsDir);

            // Extract both presets so users can also switch between them in-game via Home
            ExtractPresetTo(presetsDir, robloxPresetsDir, "UniShaders.ini", "Bloxstrap.Resources.UniShaders.ini");
            ExtractPresetTo(presetsDir, robloxPresetsDir, "innerbloom.ini", "Bloxstrap.Resources.innerbloom.ini");

            string iniPath = Path.Combine(UnishadeDir, "Unishade.ini");
            var lines = File.Exists(iniPath) ? File.ReadAllLines(iniPath).ToList() : new List<string>();
            SetIniKey(lines, "GENERAL", "PresetPath", $"presets/{presetFileName}");
            SetIniKey(lines, "GENERAL", "EffectSearchPaths", @"reshade-shaders\Shaders\**");
            SetIniKey(lines, "GENERAL", "TextureSearchPaths", @"reshade-shaders\Textures\**");
            SetIniKey(lines, "GAMEPRESETS", "Roblox", $"presets/Roblox/{presetFileName}");
            File.WriteAllLines(iniPath, lines);
        }

        private static void ExtractPresetTo(string presetsDir, string robloxPresetsDir, string fileName, string resourceName)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream is null)
                return;

            using var fs1 = new FileStream(Path.Combine(presetsDir, fileName), FileMode.Create, FileAccess.Write, FileShare.Read);
            stream.CopyTo(fs1);
            stream.Position = 0;
            using var fs2 = new FileStream(Path.Combine(robloxPresetsDir, fileName), FileMode.Create, FileAccess.Write, FileShare.Read);
            stream.CopyTo(fs2);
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

using System.Reflection;

namespace Bloxstrap.Utility
{
    public static class ShaderManager
    {
        private const string PresetFileName = "UniShaders.ini";
        private const string EmbeddedResourceName = "Bloxstrap.Resources.UniShaders.ini";

        public static string? GetActiveRobloxDirectory()
        {
            string? guid = App.RobloxState.Prop.Player.VersionGuid;
            if (!string.IsNullOrEmpty(guid))
            {
                string dir = Path.Combine(Paths.Versions, guid);
                if (Directory.Exists(dir))
                    return dir;
            }

            if (Directory.Exists(Paths.Versions))
            {
                var latest = Directory.GetDirectories(Paths.Versions)
                    .OrderByDescending(Directory.GetLastWriteTimeUtc)
                    .FirstOrDefault(d => File.Exists(Path.Combine(d, App.RobloxPlayerAppName)));

                if (latest is not null)
                    return latest;
            }

            return null;
        }

        public static bool IsReShadePresent(string directory)
        {
            return File.Exists(Path.Combine(directory, "dxgi.dll"))
                || File.Exists(Path.Combine(directory, "d3d11.dll"))
                || File.Exists(Path.Combine(directory, "ReShade64.dll"))
                || File.Exists(Path.Combine(directory, "ReShade.ini"));
        }

        public static string Apply(bool enabled)
        {
            App.Settings.Prop.ShadersEnabled = enabled;
            App.Settings.Save();

            string? targetDir = GetActiveRobloxDirectory();
            if (targetDir is null)
            {
                return enabled
                    ? "Shaders turned ON! UniShaders.ini will be applied automatically on your next Roblox launch."
                    : "Shaders turned OFF and saved.";
            }

            SyncToDirectory(targetDir, enabled);

            if (!enabled)
                return $"Shaders turned OFF (removed UniShaders.ini from {Path.GetFileName(targetDir)}).";

            return IsReShadePresent(targetDir)
                ? $"Shaders turned ON! UniShaders.ini is active in {Path.GetFileName(targetDir)}."
                : $"Shaders turned ON! UniShaders.ini written to {Path.GetFileName(targetDir)}. (Install ReShade/BloxShade dxgi.dll + reshade-shaders in that folder if you haven't already.)";
        }

        public static void SyncToDirectory(string directory, bool enabled)
        {
            try
            {
                if (!Directory.Exists(directory))
                    return;

                string presetPath = Path.Combine(directory, PresetFileName);
                string reshadeIniPath = Path.Combine(directory, "ReShade.ini");

                if (enabled)
                {
                    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResourceName);
                    if (stream is not null)
                    {
                        using var fs = new FileStream(presetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
                        stream.CopyTo(fs);
                    }

                    UpdateReShadeIni(reshadeIniPath, $".\\{PresetFileName}");
                }
                else
                {
                    if (File.Exists(presetPath))
                        File.Delete(presetPath);

                    if (File.Exists(reshadeIniPath))
                        UpdateReShadeIni(reshadeIniPath, "");
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShaderManager::SyncToDirectory", ex);
            }
        }

        private static void UpdateReShadeIni(string iniPath, string presetValue)
        {
            var lines = File.Exists(iniPath)
                ? File.ReadAllLines(iniPath).ToList()
                : new List<string> { "[GENERAL]" };

            SetIniKey(lines, "GENERAL", "PresetPath", presetValue);
            SetIniKey(lines, "GENERAL", "CurrentPresetPath", presetValue);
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

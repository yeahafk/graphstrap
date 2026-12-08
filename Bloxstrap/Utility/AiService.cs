using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json.Nodes;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.Utility
{
    public class AiRecommendedActions
    {
        // Graphics & Rendering
        public int? GraphicsQuality { get; set; }
        public int? FramerateCap { get; set; }
        public string? AntiAliasing { get; set; }
        public string? TextureQuality { get; set; }
        public string? MeshDetail { get; set; }
        public string? GrassDistance { get; set; }
        public string? GraphicsApi { get; set; }
        public string? OptimizationMode { get; set; }
        public int? FrmQualityOverride { get; set; }
        public bool? DisableDpiScale { get; set; }
        public bool? AltEnterFullscreen { get; set; }
        public bool? StillGrass { get; set; }
        public bool? GraySkybox { get; set; }
        public bool? PauseVoxelizer { get; set; }
        public bool? MaxQuality { get; set; }
        public bool? Fullscreen { get; set; }
        public bool? StartMaximized { get; set; }
        public bool? PerformanceStats { get; set; }
        public bool? ReducedMotion { get; set; }
        public bool? VignetteEnabled { get; set; }
        public double? UiTransparency { get; set; }
        public double? MouseSensitivity { get; set; }
        public bool? LockSettings { get; set; }
        public bool? ResetAllGraphics { get; set; }

        // System, Performance & Window
        public bool? HighCpuPriority { get; set; }
        public bool? MultiInstance { get; set; }
        public bool? ApplyGpuTweaks { get; set; }
        public bool? FakeBorderlessFullscreen { get; set; }
        public bool? WindowManipulation { get; set; }

        // General Graphstrap & Roblox Behaviour Settings
        public bool? UseFastFlagManager { get; set; }
        public bool? ConfirmLaunches { get; set; }
        public bool? BackgroundUpdates { get; set; }
        public bool? EnableActivityTracking { get; set; }
        public bool? UseDiscordRichPresence { get; set; }
        public bool? ShowServerDetails { get; set; }
        public bool? UseDisableAppPatch { get; set; }
        public bool? EnableBetterMatchmaking { get; set; }
        public bool? ForceRobloxLanguage { get; set; }
        public bool? WpfSoftwareRender { get; set; }
        public string? Theme { get; set; }
        public string? RobloxTheme { get; set; }
        public string? Channel { get; set; }
        public Dictionary<string, string?>? CustomFastFlags { get; set; }
    }

    public record AiResponseResult(bool Success, string Message, AiRecommendedActions? Actions, string RawError = "");

    public static class AiService
    {
        private const string DefaultModelEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

        private static string EncryptedKeyPath => Path.Combine(Paths.Base, "ai.dat");
        private static string ProxyUrlPath => Path.Combine(Paths.Base, "ai_proxy.txt");

        public static bool HasConfiguredCredentials =>
            !string.IsNullOrWhiteSpace(GetProxyUrl()) || !string.IsNullOrWhiteSpace(GetApiKey());

        private const string BuiltInEncryptedKeyB64 = "jI0TCGeDntaQotFq4mZ6yKqEURvHHSX4kHsldLf86BQ/HoxzeQMlnTlBPyBazstP5yJgD82k9aACSfpoBAqch8AbkrfmozZCesj/NR6yl2A=";
        private const string BuiltInKeyMaterial = "Graphstrap::BuiltIn::2026::KeyMaterial";

        public static string GetCredentialSourceDescription()
        {
            if (!string.IsNullOrWhiteSpace(GetProxyUrl()))
                return "Connected automatically (Built-in Graphstrap AI)";
            if (File.Exists(EncryptedKeyPath))
                return "Connected via your custom local Gemini API key";
            if (!string.IsNullOrWhiteSpace(GetApiKey()))
                return "Connected automatically (Built-in encrypted Gemini API)";
            return "No API key or Proxy URL configured yet";
        }

        private static byte[] DeriveLocalEncryptionKey()
        {
            string sid = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
            string material = $"Graphstrap::{Environment.MachineName}::{Environment.UserName}::{sid}";
            return SHA256.HashData(Encoding.UTF8.GetBytes(material));
        }

        public static void SaveApiKey(string apiKey)
        {
            string trimmed = apiKey.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                if (File.Exists(EncryptedKeyPath))
                    File.Delete(EncryptedKeyPath);
                return;
            }

            Directory.CreateDirectory(Paths.Base);
            using var aes = Aes.Create();
            aes.Key = DeriveLocalEncryptionKey();
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            byte[] plain = Encoding.UTF8.GetBytes(trimmed);
            byte[] cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);

            byte[] payload = new byte[aes.IV.Length + cipher.Length];
            Buffer.BlockCopy(aes.IV, 0, payload, 0, aes.IV.Length);
            Buffer.BlockCopy(cipher, 0, payload, aes.IV.Length, cipher.Length);
            File.WriteAllBytes(EncryptedKeyPath, payload);
        }

        public static string? GetApiKey()
        {
            try
            {
                if (File.Exists(EncryptedKeyPath))
                {
                    byte[] payload = File.ReadAllBytes(EncryptedKeyPath);
                    if (payload.Length > 16)
                    {
                        using var aes = Aes.Create();
                        aes.Key = DeriveLocalEncryptionKey();
                        byte[] iv = new byte[16];
                        byte[] cipher = new byte[payload.Length - 16];
                        Buffer.BlockCopy(payload, 0, iv, 0, 16);
                        Buffer.BlockCopy(payload, 16, cipher, 0, cipher.Length);
                        aes.IV = iv;

                        using var decryptor = aes.CreateDecryptor();
                        byte[] plain = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                        string val = Encoding.UTF8.GetString(plain).Trim();
                        if (!string.IsNullOrEmpty(val))
                            return val;
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AiService::GetApiKey", ex);
            }

            string? envKey = Environment.GetEnvironmentVariable("GRAPHSTRAP_AI_KEY");
            if (!string.IsNullOrWhiteSpace(envKey))
                return envKey.Trim();

            var meta = typeof(AiService).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "GraphstrapAiKey");

            if (!string.IsNullOrWhiteSpace(meta?.Value))
                return meta.Value.Trim();

            return DecryptBuiltInKey();
        }

        private static string? DecryptBuiltInKey()
        {
            try
            {
                byte[] payload = Convert.FromBase64String(BuiltInEncryptedKeyB64);
                if (payload.Length <= 16)
                    return null;

                using var aes = Aes.Create();
                aes.Key = SHA256.HashData(Encoding.UTF8.GetBytes(BuiltInKeyMaterial));
                byte[] iv = new byte[16];
                byte[] cipher = new byte[payload.Length - 16];
                Buffer.BlockCopy(payload, 0, iv, 0, 16);
                Buffer.BlockCopy(payload, 16, cipher, 0, cipher.Length);
                aes.IV = iv;

                using var decryptor = aes.CreateDecryptor();
                byte[] plain = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                string val = Encoding.UTF8.GetString(plain).Trim();
                return string.IsNullOrEmpty(val) ? null : val;
            }
            catch
            {
                return null;
            }
        }

        public static void SaveProxyUrl(string proxyUrl)
        {
            string trimmed = proxyUrl.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                if (File.Exists(ProxyUrlPath))
                    File.Delete(ProxyUrlPath);
                return;
            }

            Directory.CreateDirectory(Paths.Base);
            File.WriteAllText(ProxyUrlPath, trimmed);
        }

        public static string? GetProxyUrl()
        {
            try
            {
                if (File.Exists(ProxyUrlPath))
                {
                    string val = File.ReadAllText(ProxyUrlPath).Trim();
                    if (!string.IsNullOrEmpty(val))
                        return val;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AiService::GetProxyUrl", ex);
            }

            string? envProxy = Environment.GetEnvironmentVariable("GRAPHSTRAP_AI_PROXY");
            if (!string.IsNullOrWhiteSpace(envProxy))
                return envProxy.Trim();

            var meta = typeof(AiService).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "GraphstrapAiProxyUrl");

            return string.IsNullOrWhiteSpace(meta?.Value) ? null : meta.Value.Trim();
        }

        public static string BuildSystemContext()
        {
            var hw = HardwareMonitorInfo.GetSnapshot();
            string gpuText = hw.GpuInfo.Names.Count > 0 ? string.Join(", ", hw.GpuInfo.Names) : "Unknown";
            string quality = App.GlobalSettings.GetUserSetting("token", "SavedQualityLevel") ?? "2";
            string fpsCap = App.GlobalSettings.GetUserSetting("int", "FramerateCap") ?? "60";

            string langPref = string.IsNullOrWhiteSpace(App.Settings.Prop.AiLanguage) ? "English" : App.Settings.Prop.AiLanguage.Trim();
            string langInstruction = langPref.Equals("Auto (Same as Prompt)", StringComparison.OrdinalIgnoreCase)
                ? "Respond concisely in the same language the user writes in."
                : $"Always respond in {langPref} unless the user explicitly asks to switch languages.";

            return
                "You are the built-in AI assistant inside Graphstrap (a Windows Roblox bootstrapper forked from Fishstrap/Bloxstrap, focused on graphics, performance, general configuration, and multi-instance multifarm).\n" +
                $"{langInstruction}\n" +
                "Be realistic and honest when evaluating whether the user's hardware (GPU, RAM, CPU threads) and Monitor Refresh Rate (Hz) / Resolution can actually run what they ask for:\n" +
                "- Roblox is lighter than AAA games, but NOT effortless: heavy experiences, Future lighting, 4K resolution, or 4x/8x MSAA can still bottleneck mid/low GPUs or integrated graphics, and Roblox physics/Luau are heavily single-thread CPU bound.\n" +
                "- Multi-Roblox takes roughly 600 MB to 1.2 GB of RAM and noticeable CPU per open client; calculate realistic account limits from their TotalRamGb and CpuThreads instead of overpromising.\n" +
                "- Match framerateCap realistically to their Monitor Hz (or warn if their GPU/CPU will dip below it in heavy games).\n\n" +
                "User Hardware, Monitor & Current Graphstrap State:\n" +
                $"- Primary Monitor: {hw.Width}x{hw.Height} @ {hw.RefreshRateHz}Hz\n" +
                $"- System RAM: {hw.TotalRamGb:F1} GB\n" +
                $"- Logical CPU Threads: {hw.CpuThreads}\n" +
                $"- GPU(s): {gpuText}\n" +
                $"- OS: {Environment.OSVersion}\n" +
                $"- Current Quality Level: {quality}/10\n" +
                $"- Current FPS Cap: {fpsCap}\n" +
                $"- Fullscreen / StartMaximized: {App.GlobalSettings.GetUserSetting("bool", "Fullscreen") ?? "false"} / {App.GlobalSettings.GetUserSetting("bool", "StartMaximized") ?? "false"}\n" +
                $"- Multi-Instance Mode: {App.Settings.Prop.MultiInstanceLaunching}\n" +
                $"- High CPU Priority: {App.Settings.Prop.RobloxHighPriority}\n" +
                $"- Theme / RobloxTheme / Channel: {App.Settings.Prop.Theme} / {App.Settings.Prop.RobloxTheme} / {App.Settings.Prop.Channel}\n" +
                $"- ActivityTracking / DiscordRPC / ServerDetails / BetterMatchmaking: {App.Settings.Prop.EnableActivityTracking} / {App.Settings.Prop.UseDiscordRichPresence} / {App.Settings.Prop.ShowServerDetails} / {App.Settings.Prop.EnableBetterMatchmaking}\n" +
                $"- ConfirmLaunches / BackgroundUpdates / FastFlagManager / DisableAppPatch: {App.Settings.Prop.ConfirmLaunches} / {App.Settings.Prop.BackgroundUpdatesEnabled} / {App.Settings.Prop.UseFastFlagManager} / {App.Settings.Prop.UseDisableAppPatch}\n" +
                $"- Current FastFlags: {JsonSerializer.Serialize(App.FastFlags.Prop)}\n\n" +
                "IMPORTANT: You can change ALL graphics, display, and general Graphstrap settings using this schema (never invent blocked FastFlags outside Roblox's 0.749 allowlist):\n" +
                "- graphicsQuality: integer 1..10\n" +
                "- framerateCap: integer 15..240 (match monitor Hz or requested FPS)\n" +
                "- antiAliasing: [\"Automatic (Default)\", \"1x (Minimal)\", \"2x MSAA\", \"4x MSAA (Smooth)\", \"8x MSAA (Ultra Sharp)\"]\n" +
                "- textureQuality: [\"Automatic\", \"Low (Best FPS)\", \"Medium\", \"High\", \"Ultra (Sharpest)\"]\n" +
                "- meshDetail: [\"Automatic\", \"Low (Best FPS)\", \"Balanced\", \"Maximum (No Pop-In)\"]\n" +
                "- grassDistance: [\"Automatic\", \"Hidden (Best FPS)\", \"Short (100)\", \"Extended (300)\"]\n" +
                "- graphicsApi: [\"Automatic\", \"Direct3D 11\", \"Vulkan\", \"OpenGL\"]\n" +
                "- optimizationMode: [\"Quality\", \"Efficiency (Performance)\"]\n" +
                "- frmQualityOverride: integer 1..21\n" +
                "- disableDpiScale, altEnterFullscreen, stillGrass, graySkybox, pauseVoxelizer: booleans\n" +
                "- maxQuality, fullscreen, startMaximized, performanceStats, reducedMotion, vignetteEnabled: booleans\n" +
                "- uiTransparency: number 0.0..1.0 | mouseSensitivity: number 0.1..5.0\n" +
                "- lockSettings: boolean (locks GlobalBasicSettings_13.xml read-only) | resetAllGraphics: boolean\n" +
                "- highCpuPriority, multiInstance, applyGpuTweaks, fakeBorderlessFullscreen, windowManipulation: booleans\n" +
                "- useFastFlagManager, confirmLaunches, backgroundUpdates, enableActivityTracking, useDiscordRichPresence, showServerDetails, useDisableAppPatch, enableBetterMatchmaking, forceRobloxLanguage, wpfSoftwareRender: booleans\n" +
                "- theme: [\"Default\", \"Dark\", \"Light\"] | robloxTheme: [\"Default\", \"Dark\", \"Light\"] | channel: string (e.g. \"production\")\n" +
                "- customFastFlags: object { \"FlagName\": \"Value\" } (set value to null to remove; never use blocked legacy flags)\n\n" +
                "When the user asks to optimize, tune, check hardware/Hz compatibility, fix lag, configure multifarm, or change ANY graphics or general settings, include at the end of your reply a single valid JSON block wrapped strictly in <graphstrap_actions>...</graphstrap_actions> containing ONLY the properties to change (use camelCase property names).";
        }

        public static async Task<AiResponseResult> AskAsync(string userPrompt, string scopeHint = "General")
        {
            string? proxyUrl = GetProxyUrl();
            string? apiKey = GetApiKey();

            if (string.IsNullOrWhiteSpace(proxyUrl) && string.IsNullOrWhiteSpace(apiKey))
            {
                return new AiResponseResult(false,
                    "No AI key or proxy is configured yet. Open the AI tab -> Connection Settings to paste a Gemini API key or Proxy URL.",
                    null);
            }

            string endpoint = !string.IsNullOrWhiteSpace(proxyUrl) ? proxyUrl! : DefaultModelEndpoint;

            var payload = new
            {
                systemInstruction = new
                {
                    parts = new[] { new { text = BuildSystemContext() } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = $"[Tab: {scopeHint}] {userPrompt}" } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.4,
                    maxOutputTokens = 1024
                }
            };

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                if (string.IsNullOrWhiteSpace(proxyUrl) && !string.IsNullOrWhiteSpace(apiKey))
                    request.Headers.Add("x-goog-api-key", apiKey);

                string jsonBody = JsonSerializer.Serialize(payload);
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using var response = await App.HttpClient.SendAsync(request);
                string responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    App.Logger.WriteLine("AiService::AskAsync", $"HTTP {(int)response.StatusCode}: {responseBody}");
                    return new AiResponseResult(false, $"AI request failed ({(int)response.StatusCode}). Check your API key or proxy.", null, responseBody);
                }

                string? rawText = ExtractCandidateText(responseBody);
                if (string.IsNullOrWhiteSpace(rawText))
                    return new AiResponseResult(false, "AI returned an empty response.", null, responseBody);

                (string cleanMessage, AiRecommendedActions? actions) = ParseActions(rawText);
                return new AiResponseResult(true, cleanMessage, actions);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AiService::AskAsync", ex);
                return new AiResponseResult(false, $"AI request error: {ex.Message}", null, ex.ToString());
            }
        }

        private static string? ExtractCandidateText(string json)
        {
            var root = JsonNode.Parse(json);
            var textNode = root?["candidates"]?[0]?["content"]?["parts"]?[0]?["text"];
            if (textNode is not null)
                return textNode.GetValue<string>();

            var proxyText = root?["text"];
            return proxyText?.GetValue<string>();
        }

        private static (string CleanMessage, AiRecommendedActions? Actions) ParseActions(string rawText)
        {
            var match = Regex.Match(rawText, @"<graphstrap_actions>\s*([\s\S]*?)\s*</graphstrap_actions>", RegexOptions.IgnoreCase);
            if (!match.Success)
                return (rawText.Trim(), null);

            string clean = Regex.Replace(rawText, @"<graphstrap_actions>[\s\S]*?</graphstrap_actions>", "", RegexOptions.IgnoreCase).Trim();
            string jsonBlock = match.Groups[1].Value.Trim();

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var actions = JsonSerializer.Deserialize<AiRecommendedActions>(jsonBlock, options);
                return (clean, actions);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AiService::ParseActions", ex);
                return (clean, null);
            }
        }

        public static string ApplyActions(AiRecommendedActions actions)
        {
            var applied = new List<string>();

            foreach (var denied in GraphicsViewModel.DeniedLegacyFlags)
                App.FastFlags.SetValue(denied, null);

            if (actions.GraphicsQuality is int q)
            {
                int clamped = Math.Clamp(q, 1, 10);
                int gbs21 = (int)Math.Round(1 + (clamped - 1) * (20.0 / 9.0));
                App.GlobalSettings.SetOrCreateUserSetting("token", "SavedQualityLevel", clamped);
                App.GlobalSettings.SetOrCreateUserSetting("int", "GraphicsQualityLevel", gbs21);
                applied.Add($"Quality={clamped}/10");
            }

            if (actions.FramerateCap is int fps)
            {
                int clamped = Math.Clamp(fps, 15, 240);
                App.GlobalSettings.SetOrCreateUserSetting("int", "FramerateCap", clamped);
                applied.Add($"FPS Cap={clamped}");
            }

            if (!string.IsNullOrWhiteSpace(actions.AntiAliasing))
            {
                string? val = actions.AntiAliasing switch
                {
                    "1x (Minimal)" => "1",
                    "2x MSAA" => "2",
                    "4x MSAA (Smooth)" => "4",
                    "8x MSAA (Ultra Sharp)" => "8",
                    _ => null
                };
                if (val is not null) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FIntDebugForceMSAASamples", val);
                applied.Add($"AA={actions.AntiAliasing}");
            }

            if (!string.IsNullOrWhiteSpace(actions.TextureQuality))
            {
                string? val = actions.TextureQuality switch
                {
                    "Low (Best FPS)" => "0",
                    "Medium" => "1",
                    "High" => "2",
                    "Ultra (Sharpest)" => "3",
                    _ => null
                };
                if (val is null)
                {
                    App.FastFlags.SetValue("DFFlagTextureQualityOverrideEnabled", null);
                    App.FastFlags.SetValue("DFIntTextureQualityOverride", null);
                }
                else
                {
                    App.Settings.Prop.UseFastFlagManager = true;
                    App.FastFlags.SetValue("DFFlagTextureQualityOverrideEnabled", "True");
                    App.FastFlags.SetValue("DFIntTextureQualityOverride", val);
                }
                applied.Add($"Textures={actions.TextureQuality}");
            }

            if (!string.IsNullOrWhiteSpace(actions.MeshDetail))
            {
                string? dist = actions.MeshDetail switch
                {
                    "Low (Best FPS)" => "0",
                    "Balanced" => "500",
                    "Maximum (No Pop-In)" => "1000",
                    _ => null
                };
                if (dist is not null) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistance", dist);
                App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL12", dist);
                App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL23", dist);
                App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL34", dist);
                applied.Add($"Mesh={actions.MeshDetail}");
            }

            if (!string.IsNullOrWhiteSpace(actions.GrassDistance))
            {
                (string? min, string? max) = actions.GrassDistance switch
                {
                    "Hidden (Best FPS)" => ("0", "0"),
                    "Short (100)" => ("50", "100"),
                    "Extended (300)" => ("150", "300"),
                    _ => (null, null)
                };
                if (max is not null) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FIntFRMMinGrassDistance", min);
                App.FastFlags.SetValue("FIntFRMMaxGrassDistance", max);
                applied.Add($"Grass={actions.GrassDistance}");
            }

            if (!string.IsNullOrWhiteSpace(actions.GraphicsApi))
            {
                if (actions.GraphicsApi != "Automatic") App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferD3D11", actions.GraphicsApi == "Direct3D 11" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferVulkan", actions.GraphicsApi == "Vulkan" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferOpenGL", actions.GraphicsApi == "OpenGL" ? "True" : null);
                string gbsMode = actions.GraphicsApi switch
                {
                    "Direct3D 11" => "2",
                    "OpenGL" => "4",
                    "Vulkan" => "6",
                    _ => "1"
                };
                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsMode", gbsMode);
                applied.Add($"API={actions.GraphicsApi}");
            }

            if (!string.IsNullOrWhiteSpace(actions.OptimizationMode))
            {
                string code = actions.OptimizationMode == "Efficiency (Performance)" ? "2" : "1";
                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsOptimizationMode", code);
                applied.Add($"OptMode={actions.OptimizationMode}");
            }

            if (actions.FrmQualityOverride is int frm)
            {
                App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("DFIntDebugFRMQualityLevelOverride", Math.Clamp(frm, 1, 21).ToString());
                applied.Add($"FRM={Math.Clamp(frm, 1, 21)}");
            }

            if (actions.DisableDpiScale is bool dpi)
            {
                if (dpi) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("DFFlagDisableDPIScale", dpi ? "True" : null);
                applied.Add($"DisableDPIScale={dpi}");
            }

            if (actions.AltEnterFullscreen is bool alt)
            {
                if (alt) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FFlagHandleAltEnterFullscreenManually", alt ? "False" : null);
                applied.Add($"AltEnterFullscreen={alt}");
            }

            if (actions.StillGrass is bool still)
            {
                if (still) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FIntGrassMovementReducedMotionFactor", still ? "0" : null);
                applied.Add($"StillGrass={still}");
            }

            if (actions.GraySkybox is bool gray)
            {
                if (gray) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("FFlagDebugSkyGray", gray ? "True" : null);
                applied.Add($"GraySky={gray}");
            }

            if (actions.PauseVoxelizer is bool vox)
            {
                if (vox) App.Settings.Prop.UseFastFlagManager = true;
                App.FastFlags.SetValue("DFFlagDebugPauseVoxelizer", vox ? "True" : null);
                applied.Add($"PauseVoxelizer={vox}");
            }

            if (actions.MaxQuality is bool maxQ)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "MaxQualityEnabled", maxQ ? "true" : "false");
                applied.Add($"MaxQuality={maxQ}");
            }

            if (actions.Fullscreen is bool fs)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "Fullscreen", fs ? "true" : "false");
                applied.Add($"Fullscreen={fs}");
            }

            if (actions.ResetAllGraphics == true)
            {
                if (App.GlobalSettings.Loaded)
                    App.GlobalSettings.SetReadOnly(false);

                string[] flagsToClear = new[]
                {
                    "FIntDebugForceMSAASamples",
                    "DFFlagTextureQualityOverrideEnabled",
                    "DFIntTextureQualityOverride",
                    "DFIntCSGLevelOfDetailSwitchingDistance",
                    "DFIntCSGLevelOfDetailSwitchingDistanceL12",
                    "DFIntCSGLevelOfDetailSwitchingDistanceL23",
                    "DFIntCSGLevelOfDetailSwitchingDistanceL34",
                    "FIntFRMMinGrassDistance",
                    "FIntFRMMaxGrassDistance",
                    "FIntGrassMovementReducedMotionFactor",
                    "FFlagDebugSkyGray",
                    "DFFlagDebugPauseVoxelizer",
                    "DFIntDebugFRMQualityLevelOverride",
                    "DFFlagDisableDPIScale",
                    "FFlagHandleAltEnterFullscreenManually",
                    "FFlagDebugGraphicsPreferD3D11",
                    "FFlagDebugGraphicsPreferVulkan",
                    "FFlagDebugGraphicsPreferOpenGL"
                };
                foreach (var f in flagsToClear)
                    App.FastFlags.SetValue(f, null);

                GpuOptimizer.ResetGpuTweaks();
                applied.Add("ResetGraphics=Done");
            }

            if (actions.StartMaximized is bool sm)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "StartMaximized", sm ? "true" : "false");
                applied.Add($"StartMaximized={sm}");
            }

            if (actions.PerformanceStats is bool ps)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "PerformanceStatsVisible", ps ? "true" : "false");
                applied.Add($"PerfStats={ps}");
            }

            if (actions.ReducedMotion is bool rm)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "ReducedMotion", rm ? "true" : "false");
                applied.Add($"ReducedMotion={rm}");
            }

            if (actions.VignetteEnabled is bool vig)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "VignetteEnabled", vig ? "true" : "false");
                applied.Add($"Vignette={vig}");
            }

            if (actions.UiTransparency is double uiTrans)
            {
                double clamped = Math.Round(Math.Clamp(uiTrans, 0.0, 1.0), 2);
                App.GlobalSettings.SetOrCreateUserSetting("float", "PreferredTransparency", clamped.ToString(System.Globalization.CultureInfo.InvariantCulture));
                applied.Add($"UiTransparency={clamped}");
            }

            if (actions.MouseSensitivity is double sens)
            {
                double clamped = Math.Round(Math.Clamp(sens, 0.1, 5.0), 2);
                App.GlobalSettings.SetOrCreateUserSetting("float", "MouseSensitivity", clamped.ToString(System.Globalization.CultureInfo.InvariantCulture));
                applied.Add($"Sensitivity={clamped}");
            }

            if (actions.HighCpuPriority is bool hp)
            {
                App.Settings.Prop.RobloxHighPriority = hp;
                applied.Add($"HighCPU={hp}");
            }

            if (actions.MultiInstance is bool mi)
            {
                App.Settings.Prop.MultiInstanceLaunching = mi;
                if (mi)
                {
                    App.Settings.Prop.ConfirmLaunches = false;
                    App.Settings.Save();
                    MultiInstanceManager.EnsureHostRunning();
                }
                applied.Add($"MultiInstance={mi}");
            }

            if (actions.FakeBorderlessFullscreen is bool fbf)
            {
                App.Settings.Prop.FakeBorderlessFullscreen = fbf;
                applied.Add($"BorderlessFullscreen={fbf}");
            }

            if (actions.WindowManipulation is bool wm)
            {
                App.Settings.Prop.EnableWindowManipulation = wm;
                applied.Add($"WindowManipulation={wm}");
            }

            if (actions.UseFastFlagManager is bool uff)
            {
                App.Settings.Prop.UseFastFlagManager = uff;
                applied.Add($"FastFlagManager={uff}");
            }

            if (actions.ConfirmLaunches is bool cl)
            {
                App.Settings.Prop.ConfirmLaunches = cl;
                applied.Add($"ConfirmLaunches={cl}");
            }

            if (actions.BackgroundUpdates is bool bu)
            {
                App.Settings.Prop.BackgroundUpdatesEnabled = bu;
                applied.Add($"BackgroundUpdates={bu}");
            }

            if (actions.EnableActivityTracking is bool at)
            {
                App.Settings.Prop.EnableActivityTracking = at;
                applied.Add($"ActivityTracking={at}");
            }

            if (actions.UseDiscordRichPresence is bool drp)
            {
                App.Settings.Prop.UseDiscordRichPresence = drp;
                applied.Add($"DiscordRPC={drp}");
            }

            if (actions.ShowServerDetails is bool ssd)
            {
                App.Settings.Prop.ShowServerDetails = ssd;
                applied.Add($"ServerDetails={ssd}");
            }

            if (actions.UseDisableAppPatch is bool dap)
            {
                App.Settings.Prop.UseDisableAppPatch = dap;
                applied.Add($"DisableAppPatch={dap}");
            }

            if (actions.EnableBetterMatchmaking is bool bm)
            {
                App.Settings.Prop.EnableBetterMatchmaking = bm;
                applied.Add($"BetterMatchmaking={bm}");
            }

            if (actions.ForceRobloxLanguage is bool frl)
            {
                App.Settings.Prop.ForceRobloxLanguage = frl;
                applied.Add($"ForceLanguage={frl}");
            }

            if (actions.WpfSoftwareRender is bool wsr)
            {
                App.Settings.Prop.WPFSoftwareRender = wsr;
                applied.Add($"SoftwareRender={wsr}");
            }

            if (!string.IsNullOrWhiteSpace(actions.Theme) && Enum.TryParse<Theme>(actions.Theme, true, out var parsedTheme))
            {
                App.Settings.Prop.Theme = parsedTheme;
                applied.Add($"Theme={parsedTheme}");
            }

            if (!string.IsNullOrWhiteSpace(actions.RobloxTheme) && Enum.TryParse<RobloxTheme>(actions.RobloxTheme, true, out var parsedRTheme))
            {
                App.Settings.Prop.RobloxTheme = parsedRTheme;
                applied.Add($"RobloxTheme={parsedRTheme}");
            }

            if (!string.IsNullOrWhiteSpace(actions.Channel))
            {
                App.Settings.Prop.Channel = actions.Channel.Trim();
                applied.Add($"Channel={App.Settings.Prop.Channel}");
            }

            if (actions.CustomFastFlags is { Count: > 0 })
            {
                foreach (var kv in actions.CustomFastFlags)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key))
                        continue;

                    if (GraphicsViewModel.DeniedLegacyFlags.Contains(kv.Key, StringComparer.OrdinalIgnoreCase))
                        continue;

                    if (kv.Value is not null)
                        App.Settings.Prop.UseFastFlagManager = true;

                    App.FastFlags.SetValue(kv.Key.Trim(), kv.Value);
                    applied.Add($"Flag:{kv.Key}={kv.Value ?? "removed"}");
                }
            }

            if (actions.LockSettings is bool lk && App.GlobalSettings.Loaded)
            {
                App.GlobalSettings.SetReadOnly(lk);
                applied.Add($"Locked={lk}");
            }

            if (actions.ApplyGpuTweaks == true)
            {
                GpuOptimizer.ApplyMaxQuality();
                applied.Add("GPU/WindowsTweaks=On");
            }

            App.Settings.Save();
            App.FastFlags.Save();
            if (App.GlobalSettings.Loaded)
                App.GlobalSettings.Save();

            return applied.Count > 0 ? $"Applied: {string.Join(", ", applied)}" : "No settings changed.";
        }
    }
}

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
        public bool? PerformanceStats { get; set; }
        public bool? LockSettings { get; set; }
        public bool? HighCpuPriority { get; set; }
        public bool? MultiInstance { get; set; }
        public bool? ApplyGpuTweaks { get; set; }
    }

    public record AiResponseResult(bool Success, string Message, AiRecommendedActions? Actions, string RawError = "");

    public static class AiService
    {
        private const string DefaultModelEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

        private static string EncryptedKeyPath => Path.Combine(Paths.Base, "ai.dat");
        private static string ProxyUrlPath => Path.Combine(Paths.Base, "ai_proxy.txt");

        public static bool HasConfiguredCredentials =>
            !string.IsNullOrWhiteSpace(GetProxyUrl()) || !string.IsNullOrWhiteSpace(GetApiKey());

        public static string GetCredentialSourceDescription()
        {
            if (!string.IsNullOrWhiteSpace(GetProxyUrl()))
                return "Connected via custom AI Proxy URL";
            if (!string.IsNullOrWhiteSpace(GetApiKey()))
                return "Connected via encrypted local Gemini API key";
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

            return string.IsNullOrWhiteSpace(meta?.Value) ? null : meta.Value.Trim();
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
            var gpus = GpuOptimizer.DetectGpus();
            string gpuText = gpus.Names.Count > 0 ? string.Join(", ", gpus.Names) : "Unknown";
            string quality = App.GlobalSettings.GetUserSetting("token", "SavedQualityLevel") ?? "2";
            string fpsCap = App.GlobalSettings.GetUserSetting("int", "FramerateCap") ?? "60";

            return
                "You are the built-in AI assistant inside Graphstrap (a Windows Roblox bootstrapper forked from Fishstrap/Bloxstrap, focused on graphics, performance, and multi-instance multifarm).\n" +
                "Respond concisely in the same language the user writes in (Spanish or English).\n\n" +
                "User Hardware & Current Graphstrap State:\n" +
                $"- GPU(s): {gpuText}\n" +
                $"- Logical CPU Threads: {Environment.ProcessorCount}\n" +
                $"- OS: {Environment.OSVersion}\n" +
                $"- Current Quality Level: {quality}/10\n" +
                $"- Current FPS Cap: {fpsCap}\n" +
                $"- Multi-Instance Mode: {App.Settings.Prop.MultiInstanceLaunching}\n" +
                $"- High CPU Priority: {App.Settings.Prop.RobloxHighPriority}\n" +
                $"- Current FastFlags: {JsonSerializer.Serialize(App.FastFlags.Prop)}\n\n" +
                "IMPORTANT: Roblox enforces a strict FastFlag Allowlist. ONLY recommend or set verified working options from this schema:\n" +
                "- graphicsQuality: integer 1..10\n" +
                "- framerateCap: integer 15..240\n" +
                "- antiAliasing: one of [\"Automatic (Default)\", \"1x (Minimal)\", \"2x MSAA\", \"4x MSAA (Smooth)\", \"8x MSAA (Ultra Sharp)\"]\n" +
                "- textureQuality: one of [\"Automatic\", \"Low (Best FPS)\", \"Medium\", \"High\", \"Ultra (Sharpest)\"]\n" +
                "- meshDetail: one of [\"Automatic\", \"Low (Best FPS)\", \"Balanced\", \"Maximum (No Pop-In)\"]\n" +
                "- grassDistance: one of [\"Automatic\", \"Hidden (Best FPS)\", \"Short (100)\", \"Extended (300)\"]\n" +
                "- graphicsApi: one of [\"Automatic\", \"Direct3D 11\", \"Vulkan\", \"OpenGL\"]\n" +
                "- optimizationMode: one of [\"Quality\", \"Efficiency (Performance)\"]\n" +
                "- frmQualityOverride: integer 1..21 (optional, 1=lowest render distance, 21=max)\n" +
                "- disableDpiScale: boolean\n" +
                "- altEnterFullscreen: boolean\n" +
                "- stillGrass: boolean\n" +
                "- graySkybox: boolean\n" +
                "- pauseVoxelizer: boolean\n" +
                "- maxQuality: boolean\n" +
                "- fullscreen: boolean\n" +
                "- performanceStats: boolean\n" +
                "- lockSettings: boolean (locks GlobalBasicSettings_13.xml read-only so Roblox keeps settings)\n" +
                "- highCpuPriority: boolean\n" +
                "- multiInstance: boolean (enables ROBLOX_singletonMutex/Event multi-instance so 2+ Roblox tabs don't close)\n" +
                "- applyGpuTweaks: boolean (Windows High-Performance GPU, Disable Fullscreen Optimizations, Game Mode, NVIDIA/AMD registry tweaks)\n\n" +
                "When the user asks to optimize, tune, fix lag, configure multifarm, or change graphics/settings, include at the end of your reply a single valid JSON block wrapped strictly in <graphstrap_actions>...</graphstrap_actions> containing ONLY the properties to change (use camelCase property names). Never invent blocked FastFlags.";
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

            if (actions.PerformanceStats is bool ps)
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "PerformanceStatsVisible", ps ? "true" : "false");
                applied.Add($"PerfStats={ps}");
            }

            if (actions.HighCpuPriority is bool hp)
            {
                App.Settings.Prop.RobloxHighPriority = hp;
                applied.Add($"HighCPU={hp}");
            }

            if (actions.MultiInstance is bool mi)
            {
                App.Settings.Prop.MultiInstanceLaunching = mi;
                if (mi) App.Settings.Prop.ConfirmLaunches = false;
                applied.Add($"MultiInstance={mi}");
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

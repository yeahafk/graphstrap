using System.Collections.ObjectModel;
using System.Windows.Input;
using Bloxstrap.Utility;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class GraphicsOptionItem : NotifyPropertyChangedViewModel
    {
        public string Id { get; init; } = "";
        public string Category { get; init; } = "";
        public string Title { get; init; } = "";
        public string Description { get; init; } = "";
        public IReadOnlyDictionary<string, string> Flags { get; init; } = new Dictionary<string, string>();
        public string[] ConflictsWith { get; init; } = Array.Empty<string>();
        public Func<bool>? CustomGetter { get; init; }
        public Action<bool>? CustomSetter { get; init; }
        public Action<string>? OnToggled { get; init; }

        public bool IsEnabled
        {
            get
            {
                if (CustomGetter is not null)
                    return CustomGetter();

                if (Flags.Count == 0)
                    return false;

                return Flags.All(kv => App.FastFlags.GetValue(kv.Key) == kv.Value);
            }
            set
            {
                if (CustomSetter is not null)
                {
                    CustomSetter(value);
                }
                else if (value)
                {
                    App.Settings.Prop.UseFastFlagManager = true;

                    foreach (var conflictKey in ConflictsWith)
                        App.FastFlags.SetValue(conflictKey, null);

                    foreach (var kv in Flags)
                        App.FastFlags.SetValue(kv.Key, kv.Value);
                }
                else
                {
                    foreach (var kv in Flags)
                        App.FastFlags.SetValue(kv.Key, null);
                }

                OnPropertyChanged(nameof(IsEnabled));
                OnToggled?.Invoke($"{Title} {(value ? "enabled" : "disabled")} and saved.");
            }
        }
    }

    public class GraphicsViewModel : NotifyPropertyChangedViewModel
    {
        // Legacy / blocked flags confirmed denied by Roblox client allowlist (0.749+)
        public static readonly string[] DeniedLegacyFlags =
        {
            "DFIntDebugDynamicRenderKiloPixels",
            "DFIntCSGLevelOfDetailSwitchingDistanceStatic",
            "DFIntTaskSchedulerTargetFps",
            "FFlagDisablePostFx",
            "FFlagDebugForceFutureIsBrightPhase3",
            "FFlagDebugForceFutureIsBrightPhase2",
            "FFlagDebugRenderForceTechnologyVoxel",
            "DFIntRenderShadowMapResolution",
            "FIntRenderShadowIntensity",
            "FFlagMaterialServiceUse2022Materials",
            "FIntDebugTextureManagerSkipMips",
            "FFlagDebugDisableFog",
            "FFlagDebugDisableParticleEmitters",
            "DFIntDebugMaxParticleCount",
            "FFlagDebugGraphicsDisableDirect3D11",
            "FFlagGraphicsEnableD3D11v4",
            "FFlagDebugGraphicsDisableDirect3D11FlipModel",
            "FFlagDebugDisplayFPS"
        };

        private bool _suppressAutoSave = false;

        private string _aiPrompt = "";
        public string AiPrompt
        {
            get => _aiPrompt;
            set
            {
                _aiPrompt = value;
                OnPropertyChanged(nameof(AiPrompt));
            }
        }

        private bool _isAiBusy = false;
        public bool IsAiBusy
        {
            get => _isAiBusy;
            set
            {
                _isAiBusy = value;
                OnPropertyChanged(nameof(IsAiBusy));
                OnPropertyChanged(nameof(CanRunAi));
            }
        }

        public bool CanRunAi => !IsAiBusy;

        public ICommand RunAiGraphicsCommand => new RelayCommand(async () => await RunAiGraphicsAsync());

        private string _statusMessage = "";
        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
                OnPropertyChanged(nameof(HasStatusMessage));
            }
        }

        public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

        public ObservableCollection<GraphicsOptionItem> RenderingOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> EnvironmentOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> SystemOptions { get; } = new();

        public ICommand ApplyUltraQualityCommand => new RelayCommand(ApplyUltraQuality);
        public ICommand ApplyBalancedHDCommand => new RelayCommand(ApplyBalancedHD);
        public ICommand ApplyCompetitiveFPSCommand => new RelayCommand(ApplyCompetitiveFPS);
        public ICommand ApplyPotatoLowEndCommand => new RelayCommand(ApplyPotatoLowEnd);
        public ICommand ApplyGpuMaxQualityCommand => new RelayCommand(ApplyGpuMaxQuality);
        public ICommand ResetGpuTweaksCommand => new RelayCommand(ResetGpuTweaks);
        public ICommand ResetAllGraphicsCommand => new RelayCommand(ResetAllGraphics);

        private async Task RunAiGraphicsAsync()
        {
            string prompt = string.IsNullOrWhiteSpace(AiPrompt)
                ? "Analyze my GPU and configure optimal Roblox graphics and performance settings."
                : AiPrompt;

            IsAiBusy = true;
            StatusMessage = "AI is analyzing your hardware and settings...";

            var res = await AiService.AskAsync(prompt, "Graphics");
            if (res.Success && res.Actions is not null)
            {
                string applied = AiService.ApplyActions(res.Actions);
                RefreshFromState();
                StatusMessage = $"AI applied changes ({applied}): {res.Message}";
            }
            else
            {
                StatusMessage = res.Message;
            }

            IsAiBusy = false;
        }

        private readonly List<GraphicsOptionItem> _allOptions = new();

        public string DetectedGpuSummary
        {
            get
            {
                var info = GpuOptimizer.DetectGpus();
                if (info.Names.Count == 0)
                    return "Detected GPU: Generic display adapter";

                string tags = (info.HasNvidia, info.HasAmd) switch
                {
                    (true, true) => "NVIDIA + AMD supported",
                    (true, false) => "NVIDIA supported",
                    (false, true) => "AMD supported",
                    _ => "Windows GPU tweaks supported"
                };
                return $"Detected GPU: {string.Join(", ", info.Names)} ({tags})";
            }
        }

        private static readonly IReadOnlyDictionary<string, string?> AntiAliasingMap = new Dictionary<string, string?>
        {
            { "Automatic (Default)", null },
            { "1x (Minimal)", "1" },
            { "2x MSAA", "2" },
            { "4x MSAA (Smooth)", "4" },
            { "8x MSAA (Ultra Sharp)", "8" }
        };

        public IReadOnlyList<string> AntiAliasingOptions { get; } = AntiAliasingMap.Keys.ToList();

        public string SelectedAntiAliasing
        {
            get
            {
                string? val = App.FastFlags.GetValue("FIntDebugForceMSAASamples");
                return AntiAliasingMap.FirstOrDefault(x => x.Value == val).Key ?? "Automatic (Default)";
            }
            set
            {
                if (value is null || !AntiAliasingMap.TryGetValue(value, out string? val))
                    return;

                if (val is not null)
                    App.Settings.Prop.UseFastFlagManager = true;

                App.FastFlags.SetValue("FIntDebugForceMSAASamples", val);
                OnPropertyChanged(nameof(SelectedAntiAliasing));
                SaveAndNotify($"Anti-Aliasing set to {value}.");
            }
        }

        private static readonly IReadOnlyDictionary<string, string?> TextureQualityMap = new Dictionary<string, string?>
        {
            { "Automatic", null },
            { "Low (Best FPS)", "0" },
            { "Medium", "1" },
            { "High", "2" },
            { "Ultra (Sharpest)", "3" }
        };

        public IReadOnlyList<string> TextureQualityOptions { get; } = TextureQualityMap.Keys.ToList();

        public string SelectedTextureQuality
        {
            get
            {
                if (App.FastFlags.GetValue("DFFlagTextureQualityOverrideEnabled") != "True")
                    return "Automatic";

                string? val = App.FastFlags.GetValue("DFIntTextureQualityOverride");
                return TextureQualityMap.FirstOrDefault(x => x.Value == val).Key ?? "Automatic";
            }
            set
            {
                if (value is null || !TextureQualityMap.TryGetValue(value, out string? val))
                    return;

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
                OnPropertyChanged(nameof(SelectedTextureQuality));
                SaveAndNotify($"Texture Quality set to {value}.");
            }
        }

        public IReadOnlyList<string> MeshDetailOptions { get; } = new[]
        {
            "Automatic",
            "Low (Best FPS)",
            "Balanced",
            "Maximum (No Pop-In)"
        };

        public string SelectedMeshDetail
        {
            get
            {
                return App.FastFlags.GetValue("DFIntCSGLevelOfDetailSwitchingDistance") switch
                {
                    "0" => "Low (Best FPS)",
                    "500" => "Balanced",
                    "1000" => "Maximum (No Pop-In)",
                    _ => "Automatic"
                };
            }
            set
            {
                if (value is null)
                    return;

                if (value == "Automatic")
                {
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistance", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL12", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL23", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL34", null);
                }
                else
                {
                    App.Settings.Prop.UseFastFlagManager = true;
                    string dist = value switch
                    {
                        "Low (Best FPS)" => "0",
                        "Balanced" => "500",
                        _ => "1000"
                    };
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistance", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL12", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL23", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL34", dist);
                }
                OnPropertyChanged(nameof(SelectedMeshDetail));
                SaveAndNotify($"3D Model Detail set to {value}.");
            }
        }

        public IReadOnlyList<string> GrassDistanceOptions { get; } = new[]
        {
            "Automatic",
            "Hidden (Best FPS)",
            "Short (100)",
            "Extended (300)"
        };

        public string SelectedGrassDistance
        {
            get
            {
                return App.FastFlags.GetValue("FIntFRMMaxGrassDistance") switch
                {
                    "0" => "Hidden (Best FPS)",
                    "100" => "Short (100)",
                    "300" => "Extended (300)",
                    _ => "Automatic"
                };
            }
            set
            {
                if (value is null)
                    return;

                if (value == "Automatic")
                {
                    App.FastFlags.SetValue("FIntFRMMinGrassDistance", null);
                    App.FastFlags.SetValue("FIntFRMMaxGrassDistance", null);
                }
                else
                {
                    App.Settings.Prop.UseFastFlagManager = true;
                    (string min, string max) = value switch
                    {
                        "Hidden (Best FPS)" => ("0", "0"),
                        "Short (100)" => ("50", "100"),
                        _ => ("150", "300")
                    };
                    App.FastFlags.SetValue("FIntFRMMinGrassDistance", min);
                    App.FastFlags.SetValue("FIntFRMMaxGrassDistance", max);
                }
                OnPropertyChanged(nameof(SelectedGrassDistance));
                SaveAndNotify($"Terrain Grass set to {value}.");
            }
        }

        public IReadOnlyList<string> GraphicsApiOptions { get; } = new[]
        {
            "Automatic",
            "Direct3D 11",
            "Vulkan",
            "OpenGL"
        };

        public string SelectedGraphicsApi
        {
            get
            {
                if (App.FastFlags.GetValue("FFlagDebugGraphicsPreferD3D11") == "True")
                    return "Direct3D 11";
                if (App.FastFlags.GetValue("FFlagDebugGraphicsPreferVulkan") == "True")
                    return "Vulkan";
                if (App.FastFlags.GetValue("FFlagDebugGraphicsPreferOpenGL") == "True")
                    return "OpenGL";
                return "Automatic";
            }
            set
            {
                if (value is null)
                    return;

                if (value != "Automatic")
                    App.Settings.Prop.UseFastFlagManager = true;

                App.FastFlags.SetValue("FFlagDebugGraphicsPreferD3D11", value == "Direct3D 11" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferVulkan", value == "Vulkan" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferOpenGL", value == "OpenGL" ? "True" : null);

                string gbsMode = value switch
                {
                    "Direct3D 11" => "2",
                    "OpenGL" => "4",
                    "Vulkan" => "6",
                    _ => "1"
                };
                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsMode", gbsMode);

                if (value != "Vulkan")
                    App.Settings.Prop.FakeBorderlessFullscreen = false;

                OnPropertyChanged(nameof(SelectedGraphicsApi));
                SaveAndNotify($"Graphics API set to {value}.");
            }
        }

        private static readonly IReadOnlyDictionary<string, string> OptimizationMap = new Dictionary<string, string>
        {
            { "Quality", "1" },
            { "Efficiency (Performance)", "2" }
        };

        public IReadOnlyList<string> OptimizationOptions { get; } = OptimizationMap.Keys.ToList();

        public string SelectedOptimizationMode
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("token", "GraphicsOptimizationMode");
                return OptimizationMap.FirstOrDefault(x => x.Value == val).Key ?? "Quality";
            }
            set
            {
                if (value is null || !OptimizationMap.TryGetValue(value, out string? code))
                    return;

                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsOptimizationMode", code);
                OnPropertyChanged(nameof(SelectedOptimizationMode));
                SaveAndNotify($"Optimization mode set to {value}.");
            }
        }

        public int GraphicsQuality
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("token", "SavedQualityLevel");
                if (int.TryParse(val, out int q) && q >= 1 && q <= 10)
                    return q;
                return 2;
            }
            set
            {
                int clamped = Math.Clamp(value, 1, 10);
                int gbs21 = (int)Math.Round(1 + (clamped - 1) * (20.0 / 9.0));
                App.GlobalSettings.SetOrCreateUserSetting("token", "SavedQualityLevel", clamped);
                App.GlobalSettings.SetOrCreateUserSetting("int", "GraphicsQualityLevel", gbs21);
                OnPropertyChanged(nameof(GraphicsQuality));
                SaveAndNotify($"Graphics Quality set to {clamped}/10.");
            }
        }

        public int FramerateCap
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("int", "FramerateCap");
                if (int.TryParse(val, out int fps) && fps >= 1)
                    return Math.Clamp(fps, 15, 240);
                return 60;
            }
            set
            {
                int clamped = Math.Clamp(value, 15, 240);
                App.GlobalSettings.SetOrCreateUserSetting("int", "FramerateCap", clamped);
                OnPropertyChanged(nameof(FramerateCap));
                SaveAndNotify($"Framerate Cap set to {clamped} FPS.");
            }
        }

        public bool MaxQualityEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "MaxQualityEnabled")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "MaxQualityEnabled", value ? "true" : "false");
                OnPropertyChanged(nameof(MaxQualityEnabled));
                SaveAndNotify($"Max Quality {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool FullscreenEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "Fullscreen")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "Fullscreen", value ? "true" : "false");
                OnPropertyChanged(nameof(FullscreenEnabled));
                SaveAndNotify($"Fullscreen {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool StartMaximizedEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "StartMaximized")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "StartMaximized", value ? "true" : "false");
                OnPropertyChanged(nameof(StartMaximizedEnabled));
                SaveAndNotify($"Start Maximized {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool PerformanceStatsEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "PerformanceStatsVisible")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "PerformanceStatsVisible", value ? "true" : "false");
                OnPropertyChanged(nameof(PerformanceStatsEnabled));
                SaveAndNotify($"Performance Stats {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool ReducedMotionEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "ReducedMotion")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "ReducedMotion", value ? "true" : "false");
                OnPropertyChanged(nameof(ReducedMotionEnabled));
                SaveAndNotify($"Reduced Motion {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool VignetteEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "VignetteEnabled")?.ToLower() != "false";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "VignetteEnabled", value ? "true" : "false");
                OnPropertyChanged(nameof(VignetteEnabled));
                SaveAndNotify($"Screen Vignette {(value ? "enabled" : "disabled")}.");
            }
        }

        public bool LockGlobalSettingsReadOnly
        {
            get => App.GlobalSettings.GetReadOnly();
            set
            {
                App.GlobalSettings.SetReadOnly(value);
                OnPropertyChanged(nameof(LockGlobalSettingsReadOnly));
                SaveAndNotify($"Settings lock {(value ? "enabled (Roblox cannot reset)" : "disabled")}.");
            }
        }

        public GraphicsViewModel()
        {
            BuildOptions();
        }

        public string ActiveFlagsSummary => $"Quality: {GraphicsQuality}/10  •  FPS Cap: {FramerateCap}  •  Anti-Aliasing: {SelectedAntiAliasing}  •  Locked: {(LockGlobalSettingsReadOnly ? "Yes" : "No")}";

        public void RefreshFromState()
        {
            _suppressAutoSave = true;
            try
            {
                RefreshAllProperties();
            }
            finally
            {
                _suppressAutoSave = false;
            }
        }

        private void SaveAndNotify(string message)
        {
            OnPropertyChanged(nameof(ActiveFlagsSummary));
            if (_suppressAutoSave)
                return;

            SaveAllImmediate();
            StatusMessage = $"{message} Saved!";
        }

        private static void SaveAllImmediate()
        {
            foreach (var denied in DeniedLegacyFlags)
                App.FastFlags.SetValue(denied, null);

            App.Settings.Save();
            App.FastFlags.Save();
            if (App.GlobalSettings.Loaded)
                App.GlobalSettings.Save();
        }

        private void RefreshAllProperties()
        {
            foreach (var opt in _allOptions)
                opt.OnPropertyChanged(nameof(GraphicsOptionItem.IsEnabled));

            OnPropertyChanged(nameof(GraphicsQuality));
            OnPropertyChanged(nameof(FramerateCap));
            OnPropertyChanged(nameof(SelectedGraphicsApi));
            OnPropertyChanged(nameof(SelectedOptimizationMode));
            OnPropertyChanged(nameof(SelectedAntiAliasing));
            OnPropertyChanged(nameof(SelectedTextureQuality));
            OnPropertyChanged(nameof(SelectedMeshDetail));
            OnPropertyChanged(nameof(SelectedGrassDistance));
            OnPropertyChanged(nameof(MaxQualityEnabled));
            OnPropertyChanged(nameof(FullscreenEnabled));
            OnPropertyChanged(nameof(StartMaximizedEnabled));
            OnPropertyChanged(nameof(PerformanceStatsEnabled));
            OnPropertyChanged(nameof(ReducedMotionEnabled));
            OnPropertyChanged(nameof(VignetteEnabled));
            OnPropertyChanged(nameof(LockGlobalSettingsReadOnly));
            OnPropertyChanged(nameof(ActiveFlagsSummary));
        }

        private void AddUniqueOption(ObservableCollection<GraphicsOptionItem> target, GraphicsOptionItem item)
        {
            if (_allOptions.Any(x => x.Id == item.Id))
                return;

            var wrapped = new GraphicsOptionItem
            {
                Id = item.Id,
                Category = item.Category,
                Title = item.Title,
                Description = item.Description,
                Flags = item.Flags,
                ConflictsWith = item.ConflictsWith,
                CustomGetter = item.CustomGetter,
                CustomSetter = item.CustomSetter,
                OnToggled = msg =>
                {
                    if (!_suppressAutoSave)
                    {
                        SaveAllImmediate();
                        StatusMessage = msg;
                    }
                    OnPropertyChanged(nameof(ActiveFlagsSummary));
                }
            };

            _allOptions.Add(wrapped);
            target.Add(wrapped);
        }

        private void BuildOptions()
        {
            // Verified allowlisted rendering flags (confirmed accepted by Roblox 0.749+)
            AddUniqueOption(RenderingOptions, new GraphicsOptionItem
            {
                Id = "max_frm_quality",
                Category = "Rendering",
                Title = "Maximum Render Distance Override (FRM 21)",
                Description = "Forces Roblox's internal FRM quality level to 21 for maximum draw distance.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "21" } },
                ConflictsWith = new[] { "DFIntDebugFRMQualityLevelOverride" }
            });

            AddUniqueOption(RenderingOptions, new GraphicsOptionItem
            {
                Id = "min_frm_quality",
                Category = "Rendering",
                Title = "Minimum Render Distance Override (FRM 1)",
                Description = "Forces Roblox's internal FRM quality level to 1 for lowest GPU usage.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "1" } },
                ConflictsWith = new[] { "DFIntDebugFRMQualityLevelOverride" }
            });

            AddUniqueOption(RenderingOptions, new GraphicsOptionItem
            {
                Id = "disable_dpi_scale",
                Category = "Rendering",
                Title = "Native Crisp Resolution (Disable DPI Scaling)",
                Description = "Stops Windows display scaling from making Roblox look blurry on 1440p and 4K screens.",
                Flags = new Dictionary<string, string> { { "DFFlagDisableDPIScale", "True" } }
            });

            AddUniqueOption(RenderingOptions, new GraphicsOptionItem
            {
                Id = "alt_enter_fullscreen",
                Category = "Rendering",
                Title = "Native Alt+Enter Exclusive Fullscreen",
                Description = "Allows Alt+Enter to trigger lower-latency exclusive fullscreen mode.",
                Flags = new Dictionary<string, string> { { "FFlagHandleAltEnterFullscreenManually", "False" } }
            });

            // Verified allowlisted environment flags
            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "still_grass",
                Category = "Environment",
                Title = "Stop Grass Wind Animation",
                Description = "Disables terrain grass swaying animation to save CPU and GPU cycles.",
                Flags = new Dictionary<string, string> { { "FIntGrassMovementReducedMotionFactor", "0" } }
            });

            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "gray_skybox",
                Category = "Environment",
                Title = "Plain Gray Skybox",
                Description = "Replaces complex skies with a flat gray sky to reduce GPU fill-rate.",
                Flags = new Dictionary<string, string> { { "FFlagDebugSkyGray", "True" } }
            });

            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "pause_voxelizer",
                Category = "Environment",
                Title = "Pause Lighting Voxelizer",
                Description = "Stops dynamic voxel lighting updates for maximum FPS on low-end PCs.",
                Flags = new Dictionary<string, string> { { "DFFlagDebugPauseVoxelizer", "True" } }
            });

            // Verified Windows & Process tweaks
            AddUniqueOption(SystemOptions, new GraphicsOptionItem
            {
                Id = "high_cpu_priority",
                Category = "System",
                Title = "High CPU Priority for Roblox",
                Description = "Automatically sets RobloxPlayerBeta.exe process priority to High on launch.",
                CustomGetter = () => App.Settings.Prop.RobloxHighPriority,
                CustomSetter = val => App.Settings.Prop.RobloxHighPriority = val
            });

            AddUniqueOption(SystemOptions, new GraphicsOptionItem
            {
                Id = "fake_borderless",
                Category = "System",
                Title = "Borderless Fullscreen (Vulkan)",
                Description = "Enables Graphstrap's borderless fullscreen mode when Vulkan is active.",
                CustomGetter = () => App.Settings.Prop.FakeBorderlessFullscreen,
                CustomSetter = val => App.Settings.Prop.FakeBorderlessFullscreen = val
            });

            AddUniqueOption(SystemOptions, new GraphicsOptionItem
            {
                Id = "window_manipulation",
                Category = "System",
                Title = "Window Positioning Tweaks",
                Description = "Enables Graphstrap's automatic window sizing and positioning helpers.",
                CustomGetter = () => App.Settings.Prop.EnableWindowManipulation,
                CustomSetter = val => App.Settings.Prop.EnableWindowManipulation = val
            });
        }

        private void ApplyGpuMaxQuality()
        {
            StatusMessage = GpuOptimizer.ApplyMaxQuality();
        }

        private void ResetGpuTweaks()
        {
            StatusMessage = GpuOptimizer.ResetGpuTweaks();
        }

        private void ApplyProfile(
            string profileName,
            int qualityLevel,
            int fpsCap,
            bool maxQuality,
            string optMode,
            string apiMode,
            string aaMode,
            string texMode,
            string meshMode,
            string grassMode,
            bool highPriority,
            bool applyWindowsGpuTweaks,
            bool lockGbs,
            params string[] optionIds)
        {
            _suppressAutoSave = true;
            try
            {
                ResetAllGraphicsInternal();
                App.Settings.Prop.UseFastFlagManager = true;

                GraphicsQuality = qualityLevel;
                FramerateCap = fpsCap;
                MaxQualityEnabled = maxQuality;
                SelectedOptimizationMode = optMode;
                SelectedGraphicsApi = apiMode;
                SelectedAntiAliasing = aaMode;
                SelectedTextureQuality = texMode;
                SelectedMeshDetail = meshMode;
                SelectedGrassDistance = grassMode;
                App.Settings.Prop.RobloxHighPriority = highPriority;

                var idSet = new HashSet<string>(optionIds);
                foreach (var opt in _allOptions.Where(o => idSet.Contains(o.Id)))
                    opt.IsEnabled = true;

                if (App.GlobalSettings.Loaded)
                    App.GlobalSettings.SetReadOnly(lockGbs);

                SaveAllImmediate();
                RefreshAllProperties();
            }
            finally
            {
                _suppressAutoSave = false;
            }

            string gpuNote = applyWindowsGpuTweaks ? " " + GpuOptimizer.ApplyMaxQuality() : "";
            StatusMessage = $"{profileName} saved & applied (Quality {qualityLevel}/10, {fpsCap} FPS, Locked={(lockGbs ? "Yes" : "No")}).{gpuNote}";
        }

        private void ApplyUltraQuality() => ApplyProfile(
            "Ultra Quality",
            10, 240, true, "Quality", "Direct3D 11",
            "8x MSAA (Ultra Sharp)", "Ultra (Sharpest)", "Maximum (No Pop-In)", "Extended (300)",
            true, true, true,
            "max_frm_quality", "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyBalancedHD() => ApplyProfile(
            "Balanced HD",
            7, 144, false, "Quality", "Direct3D 11",
            "4x MSAA (Smooth)", "High", "Balanced", "Short (100)",
            true, true, true,
            "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyCompetitiveFPS() => ApplyProfile(
            "Competitive / Max FPS",
            2, 240, false, "Efficiency (Performance)", "Direct3D 11",
            "Automatic (Default)", "Low (Best FPS)", "Low (Best FPS)", "Hidden (Best FPS)",
            true, true, true,
            "min_frm_quality", "still_grass", "pause_voxelizer", "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyPotatoLowEnd() => ApplyProfile(
            "Potato / Low-End PC",
            1, 60, false, "Efficiency (Performance)", "Direct3D 11",
            "1x (Minimal)", "Low (Best FPS)", "Low (Best FPS)", "Hidden (Best FPS)",
            true, true, true,
            "min_frm_quality", "still_grass", "gray_skybox", "pause_voxelizer"
        );

        private void ResetAllGraphicsInternal()
        {
            foreach (var denied in DeniedLegacyFlags)
                App.FastFlags.SetValue(denied, null);

            foreach (var opt in _allOptions)
            {
                if (opt.CustomSetter is not null)
                    continue;

                foreach (var key in opt.Flags.Keys)
                    App.FastFlags.SetValue(key, null);
            }

            SelectedAntiAliasing = "Automatic (Default)";
            SelectedTextureQuality = "Automatic";
            SelectedMeshDetail = "Automatic";
            SelectedGrassDistance = "Automatic";
            SelectedGraphicsApi = "Automatic";
            App.FastFlags.SetValue("DFIntDebugFRMQualityLevelOverride", null);
        }

        private void ResetAllGraphics()
        {
            _suppressAutoSave = true;
            try
            {
                ResetAllGraphicsInternal();
                GraphicsQuality = 2;
                FramerateCap = 60;
                MaxQualityEnabled = false;
                SelectedOptimizationMode = "Quality";
                App.Settings.Prop.RobloxHighPriority = false;
                if (App.GlobalSettings.Loaded)
                    App.GlobalSettings.SetReadOnly(false);

                SaveAllImmediate();
                RefreshAllProperties();
            }
            finally
            {
                _suppressAutoSave = false;
            }

            StatusMessage = "All graphics settings reset to defaults and saved.";
        }
    }
}

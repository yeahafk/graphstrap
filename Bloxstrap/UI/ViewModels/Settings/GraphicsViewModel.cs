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
        public Action? OnToggled { get; init; }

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
                OnToggled?.Invoke();
            }
        }
    }

    public class GraphicsViewModel : NotifyPropertyChangedViewModel
    {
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

        // Verified allowlisted FastFlag dropdowns
        public IReadOnlyDictionary<string, string?> AntiAliasingModes { get; } = new Dictionary<string, string?>
        {
            { "Automatic (Default)", null },
            { "1x (Minimal)", "1" },
            { "2x MSAA", "2" },
            { "4x MSAA (Smooth)", "4" },
            { "8x MSAA (Ultra Sharp)", "8" }
        };

        public string SelectedAntiAliasing
        {
            get
            {
                string? val = App.FastFlags.GetValue("FIntDebugForceMSAASamples");
                return AntiAliasingModes.FirstOrDefault(x => x.Value == val).Key ?? "Automatic (Default)";
            }
            set
            {
                if (AntiAliasingModes.TryGetValue(value, out string? val))
                {
                    App.FastFlags.SetValue("FIntDebugForceMSAASamples", val);
                    OnPropertyChanged(nameof(SelectedAntiAliasing));
                    OnPropertyChanged(nameof(ActiveFlagsSummary));
                }
            }
        }

        public IReadOnlyDictionary<string, string?> TextureQualityModes { get; } = new Dictionary<string, string?>
        {
            { "Automatic", null },
            { "Low (Best FPS)", "0" },
            { "Medium", "1" },
            { "High", "2" },
            { "Ultra (Sharpest)", "3" }
        };

        public string SelectedTextureQuality
        {
            get
            {
                if (App.FastFlags.GetValue("DFFlagTextureQualityOverrideEnabled") != "True")
                    return "Automatic";

                string? val = App.FastFlags.GetValue("DFIntTextureQualityOverride");
                return TextureQualityModes.FirstOrDefault(x => x.Value == val).Key ?? "Automatic";
            }
            set
            {
                if (TextureQualityModes.TryGetValue(value, out string? val))
                {
                    if (val is null)
                    {
                        App.FastFlags.SetValue("DFFlagTextureQualityOverrideEnabled", null);
                        App.FastFlags.SetValue("DFIntTextureQualityOverride", null);
                    }
                    else
                    {
                        App.FastFlags.SetValue("DFFlagTextureQualityOverrideEnabled", "True");
                        App.FastFlags.SetValue("DFIntTextureQualityOverride", val);
                    }
                    OnPropertyChanged(nameof(SelectedTextureQuality));
                    OnPropertyChanged(nameof(ActiveFlagsSummary));
                }
            }
        }

        public IReadOnlyDictionary<string, string?> RenderResolutionModes { get; } = new Dictionary<string, string?>
        {
            { "Automatic (Native)", null },
            { "Potato (256 KP)", "256" },
            { "720p Scale (518 KP)", "518" },
            { "1080p Scale (1036 KP)", "1036" },
            { "1440p Scale (3686 KP)", "3686" },
            { "4K Scale (8294 KP)", "8294" }
        };

        public string SelectedRenderResolution
        {
            get
            {
                string? val = App.FastFlags.GetValue("DFIntDebugDynamicRenderKiloPixels");
                return RenderResolutionModes.FirstOrDefault(x => x.Value == val).Key ?? "Automatic (Native)";
            }
            set
            {
                if (RenderResolutionModes.TryGetValue(value, out string? val))
                {
                    App.FastFlags.SetValue("DFIntDebugDynamicRenderKiloPixels", val);
                    OnPropertyChanged(nameof(SelectedRenderResolution));
                    OnPropertyChanged(nameof(ActiveFlagsSummary));
                }
            }
        }

        public IReadOnlyList<string> MeshDetailModes { get; } = new[]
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
                return App.FastFlags.GetValue("DFIntCSGLevelOfDetailSwitchingDistanceStatic") switch
                {
                    "0" => "Low (Best FPS)",
                    "2" => "Balanced",
                    "3" => "Maximum (No Pop-In)",
                    _ => "Automatic"
                };
            }
            set
            {
                if (value == "Automatic")
                {
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceStatic", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistance", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL12", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL23", null);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL34", null);
                }
                else
                {
                    (string stat, string dist) = value switch
                    {
                        "Low (Best FPS)" => ("0", "0"),
                        "Balanced" => ("2", "500"),
                        _ => ("3", "1000")
                    };
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceStatic", stat);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistance", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL12", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL23", dist);
                    App.FastFlags.SetValue("DFIntCSGLevelOfDetailSwitchingDistanceL34", dist);
                }
                OnPropertyChanged(nameof(SelectedMeshDetail));
                OnPropertyChanged(nameof(ActiveFlagsSummary));
            }
        }

        public IReadOnlyList<string> GrassDistanceModes { get; } = new[]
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
                string? max = App.FastFlags.GetValue("FIntFRMMaxGrassDistance");
                return max switch
                {
                    "0" => "Hidden (Best FPS)",
                    "100" => "Short (100)",
                    "300" => "Extended (300)",
                    _ => "Automatic"
                };
            }
            set
            {
                if (value == "Automatic")
                {
                    App.FastFlags.SetValue("FIntFRMMinGrassDistance", null);
                    App.FastFlags.SetValue("FIntFRMMaxGrassDistance", null);
                }
                else
                {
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
                OnPropertyChanged(nameof(ActiveFlagsSummary));
            }
        }

        public IReadOnlyList<string> GraphicsApiModes { get; } = new[]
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
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferD3D11", value == "Direct3D 11" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferVulkan", value == "Vulkan" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferOpenGL", value == "OpenGL" ? "True" : null);

                // Sync GlobalBasicSettings GraphicsMode token too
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
                RefreshAll();
            }
        }

        // Verified GlobalBasicSettings_13.xml engine controls
        public IReadOnlyDictionary<string, string> OptimizationModes { get; } = new Dictionary<string, string>
        {
            { "Quality", "1" },
            { "Efficiency (Performance)", "2" }
        };

        public string SelectedOptimizationMode
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("token", "GraphicsOptimizationMode");
                return OptimizationModes.FirstOrDefault(x => x.Value == val).Key ?? "Quality";
            }
            set
            {
                if (OptimizationModes.TryGetValue(value, out string? code))
                {
                    App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsOptimizationMode", code);
                    OnPropertyChanged(nameof(SelectedOptimizationMode));
                }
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
                OnPropertyChanged(nameof(ActiveFlagsSummary));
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
                OnPropertyChanged(nameof(ActiveFlagsSummary));
            }
        }

        public bool MaxQualityEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "MaxQualityEnabled")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "MaxQualityEnabled", value ? "true" : "false");
                OnPropertyChanged(nameof(MaxQualityEnabled));
            }
        }

        public bool FullscreenEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "Fullscreen")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "Fullscreen", value ? "true" : "false");
                OnPropertyChanged(nameof(FullscreenEnabled));
            }
        }

        public bool StartMaximizedEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "StartMaximized")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "StartMaximized", value ? "true" : "false");
                OnPropertyChanged(nameof(StartMaximizedEnabled));
            }
        }

        public bool PerformanceStatsEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "PerformanceStatsVisible")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "PerformanceStatsVisible", value ? "true" : "false");
                OnPropertyChanged(nameof(PerformanceStatsEnabled));
            }
        }

        public bool ReducedMotionEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "ReducedMotion")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "ReducedMotion", value ? "true" : "false");
                OnPropertyChanged(nameof(ReducedMotionEnabled));
            }
        }

        public bool VignetteEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "VignetteEnabled")?.ToLower() != "false";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "VignetteEnabled", value ? "true" : "false");
                OnPropertyChanged(nameof(VignetteEnabled));
            }
        }

        public bool LockGlobalSettingsReadOnly
        {
            get => App.GlobalSettings.GetReadOnly();
            set
            {
                App.GlobalSettings.SetReadOnly(value);
                OnPropertyChanged(nameof(LockGlobalSettingsReadOnly));
            }
        }

        public GraphicsViewModel()
        {
            BuildOptions();
        }

        public string ActiveFlagsSummary => $"Graphics Quality: {GraphicsQuality}/10  •  FPS Cap: {FramerateCap}  •  Anti-Aliasing: {SelectedAntiAliasing}";

        private void RefreshAll()
        {
            foreach (var opt in _allOptions)
                opt.OnPropertyChanged(nameof(GraphicsOptionItem.IsEnabled));

            OnPropertyChanged(nameof(GraphicsQuality));
            OnPropertyChanged(nameof(FramerateCap));
            OnPropertyChanged(nameof(SelectedGraphicsApi));
            OnPropertyChanged(nameof(SelectedOptimizationMode));
            OnPropertyChanged(nameof(SelectedAntiAliasing));
            OnPropertyChanged(nameof(SelectedTextureQuality));
            OnPropertyChanged(nameof(SelectedRenderResolution));
            OnPropertyChanged(nameof(SelectedMeshDetail));
            OnPropertyChanged(nameof(SelectedGrassDistance));
            OnPropertyChanged(nameof(MaxQualityEnabled));
            OnPropertyChanged(nameof(FullscreenEnabled));
            OnPropertyChanged(nameof(StartMaximizedEnabled));
            OnPropertyChanged(nameof(PerformanceStatsEnabled));
            OnPropertyChanged(nameof(ReducedMotionEnabled));
            OnPropertyChanged(nameof(VignetteEnabled));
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
                OnToggled = RefreshAll
            };

            _allOptions.Add(wrapped);
            target.Add(wrapped);
        }

        private void BuildOptions()
        {
            // Verified allowlisted rendering flags
            AddUniqueOption(RenderingOptions, new GraphicsOptionItem
            {
                Id = "max_frm_quality",
                Category = "Rendering",
                Title = "Maximum Render Distance Override (FRM 21)",
                Description = "Forces Roblox's internal FRM quality level to 21 for maximum draw distance.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "21" } }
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

            // Verified Windows, Process & Launcher tweaks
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
            string resMode,
            string meshMode,
            string grassMode,
            bool highPriority,
            bool applyWindowsGpuTweaks,
            params string[] optionIds)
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
            SelectedRenderResolution = resMode;
            SelectedMeshDetail = meshMode;
            SelectedGrassDistance = grassMode;
            App.Settings.Prop.RobloxHighPriority = highPriority;

            var idSet = new HashSet<string>(optionIds);
            foreach (var opt in _allOptions.Where(o => idSet.Contains(o.Id)))
                opt.IsEnabled = true;

            string gpuNote = "";
            if (applyWindowsGpuTweaks)
                gpuNote = " " + GpuOptimizer.ApplyMaxQuality();

            RefreshAll();
            StatusMessage = $"{profileName} applied (Quality {qualityLevel}/10, {fpsCap} FPS).{gpuNote} Click Save to apply.";
        }

        private void ApplyUltraQuality() => ApplyProfile(
            "Ultra Quality",
            10, 240, true, "Quality", "Direct3D 11",
            "8x MSAA (Ultra Sharp)", "Ultra (Sharpest)", "Automatic (Native)", "Maximum (No Pop-In)", "Extended (300)",
            true, true,
            "max_frm_quality", "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyBalancedHD() => ApplyProfile(
            "Balanced HD",
            7, 144, false, "Quality", "Direct3D 11",
            "4x MSAA (Smooth)", "High", "Automatic (Native)", "Balanced", "Short (100)",
            true, true,
            "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyCompetitiveFPS() => ApplyProfile(
            "Competitive / Max FPS",
            2, 240, false, "Efficiency (Performance)", "Direct3D 11",
            "Automatic (Default)", "Low (Best FPS)", "1080p Scale (1036 KP)", "Low (Best FPS)", "Hidden (Best FPS)",
            true, true,
            "still_grass", "pause_voxelizer", "disable_dpi_scale", "alt_enter_fullscreen"
        );

        private void ApplyPotatoLowEnd() => ApplyProfile(
            "Potato / Low-End PC",
            1, 60, false, "Efficiency (Performance)", "Direct3D 11",
            "1x (Minimal)", "Low (Best FPS)", "720p Scale (518 KP)", "Low (Best FPS)", "Hidden (Best FPS)",
            true, false,
            "still_grass", "gray_skybox", "pause_voxelizer"
        );

        private void ResetAllGraphicsInternal()
        {
            foreach (var opt in _allOptions)
            {
                if (opt.CustomSetter is not null)
                    continue;

                foreach (var key in opt.Flags.Keys)
                    App.FastFlags.SetValue(key, null);
            }

            SelectedAntiAliasing = "Automatic (Default)";
            SelectedTextureQuality = "Automatic";
            SelectedRenderResolution = "Automatic (Native)";
            SelectedMeshDetail = "Automatic";
            SelectedGrassDistance = "Automatic";
            SelectedGraphicsApi = "Automatic";
            App.FastFlags.SetValue("DFIntDebugFRMQualityLevelOverride", null);
        }

        private void ResetAllGraphics()
        {
            ResetAllGraphicsInternal();
            GraphicsQuality = 2;
            FramerateCap = 60;
            MaxQualityEnabled = false;
            SelectedOptimizationMode = "Quality";
            App.Settings.Prop.RobloxHighPriority = false;
            RefreshAll();
            StatusMessage = "All graphics settings reset to defaults. Click Save to apply.";
        }
    }
}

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

        public ObservableCollection<GraphicsOptionItem> LightingOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> EnvironmentOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> RendererOptions { get; } = new();

        public ICommand ApplyUltraCinematicCommand => new RelayCommand(ApplyUltraCinematic);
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
                    _ => "Generic adapter"
                };
                return $"Detected GPU: {string.Join(", ", info.Names)} ({tags})";
            }
        }

        // User-friendly dropdowns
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

        public IReadOnlyList<string> LightingModes { get; } = new[]
        {
            "Automatic (Game Default)",
            "Future (Most Realistic)",
            "ShadowMap (Balanced)",
            "Voxel (Fastest)"
        };

        public string SelectedLightingMode
        {
            get
            {
                if (App.FastFlags.GetValue("FFlagDebugForceFutureIsBrightPhase3") == "True")
                    return "Future (Most Realistic)";
                if (App.FastFlags.GetValue("FFlagDebugForceFutureIsBrightPhase2") == "True")
                    return "ShadowMap (Balanced)";
                if (App.FastFlags.GetValue("FFlagDebugRenderForceTechnologyVoxel") == "True")
                    return "Voxel (Fastest)";
                return "Automatic (Game Default)";
            }
            set
            {
                App.FastFlags.SetValue("FFlagDebugForceFutureIsBrightPhase3", value == "Future (Most Realistic)" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugForceFutureIsBrightPhase2", value == "ShadowMap (Balanced)" ? "True" : null);
                App.FastFlags.SetValue("FFlagDebugRenderForceTechnologyVoxel", value == "Voxel (Fastest)" ? "True" : null);
                OnPropertyChanged(nameof(SelectedLightingMode));
                OnPropertyChanged(nameof(ActiveFlagsSummary));
            }
        }

        public IReadOnlyList<string> ShadowQualityModes { get; } = new[]
        {
            "Automatic",
            "Disabled (Best FPS)",
            "High (1024px)",
            "Ultra (2048px)"
        };

        public string SelectedShadowQuality
        {
            get
            {
                if (App.FastFlags.GetValue("FIntRenderShadowIntensity") == "0")
                    return "Disabled (Best FPS)";
                string? res = App.FastFlags.GetValue("DFIntRenderShadowMapResolution");
                if (res == "2048") return "Ultra (2048px)";
                if (res == "1024") return "High (1024px)";
                return "Automatic";
            }
            set
            {
                App.FastFlags.SetValue("FIntRenderShadowIntensity", value == "Disabled (Best FPS)" ? "0" : null);
                App.FastFlags.SetValue("DFIntRenderShadowMapResolution", value switch
                {
                    "Ultra (2048px)" => "2048",
                    "High (1024px)" => "1024",
                    _ => null
                });
                OnPropertyChanged(nameof(SelectedShadowQuality));
                OnPropertyChanged(nameof(ActiveFlagsSummary));
            }
        }

        public IReadOnlyList<string> MeshDetailModes { get; } = new[]
        {
            "Automatic",
            "Low (Potato)",
            "Balanced",
            "Maximum (No Pop-In)"
        };

        public string SelectedMeshDetail
        {
            get
            {
                return App.FastFlags.GetValue("DFIntCSGLevelOfDetailSwitchingDistanceStatic") switch
                {
                    "0" => "Low (Potato)",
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
                        "Low (Potato)" => ("0", "0"),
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

        public IReadOnlyDictionary<string, string> GraphicsModes { get; } = new Dictionary<string, string>
        {
            { "Automatic", "1" },
            { "Direct3D 11", "2" },
            { "OpenGL", "4" },
            { "Vulkan", "6" }
        };

        public string SelectedGraphicsMode
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("token", "GraphicsMode");
                return GraphicsModes.FirstOrDefault(x => x.Value == val).Key ?? "Automatic";
            }
            set
            {
                if (GraphicsModes.TryGetValue(value, out string? code))
                {
                    App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsMode", code);
                    OnPropertyChanged(nameof(SelectedGraphicsMode));
                }
            }
        }

        public int GraphicsQuality
        {
            get
            {
                string? val = App.GlobalSettings.GetUserSetting("token", "SavedQualityLevel")
                              ?? App.GlobalSettings.GetUserSetting("token", "QualityLevel");
                if (int.TryParse(val, out int q) && q >= 1 && q <= 10)
                    return q;
                return 2;
            }
            set
            {
                int clamped = Math.Clamp(value, 1, 10);
                App.GlobalSettings.SetOrCreateUserSetting("token", "SavedQualityLevel", clamped);
                App.GlobalSettings.SetOrCreateUserSetting("token", "QualityLevel", clamped);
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
                    return fps;
                return 60;
            }
            set
            {
                int clamped = Math.Clamp(value, 1, 999);
                App.GlobalSettings.SetOrCreateUserSetting("int", "FramerateCap", clamped);
                App.FastFlags.SetValue("DFIntTaskSchedulerTargetFps", clamped.ToString());
                OnPropertyChanged(nameof(FramerateCap));
                OnPropertyChanged(nameof(ActiveFlagsSummary));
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

        public bool PerformanceStatsEnabled
        {
            get => App.GlobalSettings.GetUserSetting("bool", "PerformanceStatsVisible")?.ToLower() == "true";
            set
            {
                App.GlobalSettings.SetOrCreateUserSetting("bool", "PerformanceStatsVisible", value ? "true" : "false");
                OnPropertyChanged(nameof(PerformanceStatsEnabled));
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
            OnPropertyChanged(nameof(SelectedGraphicsMode));
            OnPropertyChanged(nameof(SelectedAntiAliasing));
            OnPropertyChanged(nameof(SelectedTextureQuality));
            OnPropertyChanged(nameof(SelectedLightingMode));
            OnPropertyChanged(nameof(SelectedShadowQuality));
            OnPropertyChanged(nameof(SelectedMeshDetail));
            OnPropertyChanged(nameof(FullscreenEnabled));
            OnPropertyChanged(nameof(PerformanceStatsEnabled));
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
            // Visual Effects & Materials
            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "disable_postfx",
                Category = "Lighting",
                Title = "Disable Bloom & Blur Effects",
                Description = "Turns off post-processing glow, motion blur, and sun rays for a cleaner image.",
                Flags = new Dictionary<string, string> { { "FFlagDisablePostFx", "True" } }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "pbr_2022_materials",
                Category = "Lighting",
                Title = "Modern 2022 Surface Materials",
                Description = "Enables realistic physically-based textures on wood, metal, stone, and grass.",
                Flags = new Dictionary<string, string> { { "FFlagMaterialServiceUse2022Materials", "True" } }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "sharp_mipmaps",
                Category = "Lighting",
                Title = "Extra Sharp Distant Textures",
                Description = "Keeps textures crisp at long distances instead of blurring them.",
                Flags = new Dictionary<string, string> { { "FIntDebugTextureManagerSkipMips", "0" } }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "max_frm_quality",
                Category = "Lighting",
                Title = "Maximum Draw Distance",
                Description = "Forces the highest possible render distance regardless of the in-game slider.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "21" } }
            });

            // World & Environment
            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "disable_fog",
                Category = "Environment",
                Title = "Remove Distance Fog",
                Description = "Clears world fog so you can see all the way across the map.",
                Flags = new Dictionary<string, string> { { "FFlagDebugDisableFog", "True" } }
            });

            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "disable_grass",
                Category = "Environment",
                Title = "Hide Terrain Grass",
                Description = "Removes animated ground grass for cleaner visibility and higher FPS.",
                Flags = new Dictionary<string, string>
                {
                    { "FIntFRMMinGrassDistance", "0" },
                    { "FIntFRMMaxGrassDistance", "0" }
                }
            });

            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "gray_skybox",
                Category = "Environment",
                Title = "Plain Gray Sky",
                Description = "Replaces complex skies with a flat gray background to save GPU power.",
                Flags = new Dictionary<string, string> { { "FFlagDebugSkyGray", "True" } }
            });

            AddUniqueOption(EnvironmentOptions, new GraphicsOptionItem
            {
                Id = "disable_particles",
                Category = "Environment",
                Title = "Hide Particle Effects",
                Description = "Hides fire, smoke, sparkles, and heavy particle bursts.",
                Flags = new Dictionary<string, string>
                {
                    { "FFlagDebugDisableParticleEmitters", "True" },
                    { "DFIntDebugMaxParticleCount", "0" }
                }
            });

            // Renderer & Display
            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_d3d11",
                Category = "Renderer",
                Title = "Use Direct3D 11",
                Description = "Best overall stability and compatibility on Windows.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferD3D11", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferVulkan" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_vulkan",
                Category = "Renderer",
                Title = "Use Vulkan",
                Description = "Modern graphics API that can improve performance on newer GPUs.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferVulkan", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferD3D11" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "d3d11_flipmodel",
                Category = "Renderer",
                Title = "Low-Latency Frame Pacing",
                Description = "Keeps DXGI FlipModel enabled for smoother frame delivery and less input lag.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsDisableDirect3D11FlipModel", "False" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "disable_dpi_scale",
                Category = "Renderer",
                Title = "Native Crisp Resolution",
                Description = "Stops Windows scaling from making Roblox look blurry on 1440p and 4K screens.",
                Flags = new Dictionary<string, string> { { "DFFlagDisableDPIScale", "True" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "show_fps_counter",
                Category = "Renderer",
                Title = "Show In-Game FPS Counter",
                Description = "Displays a live FPS counter in the top-left corner while playing.",
                Flags = new Dictionary<string, string> { { "FFlagDebugDisplayFPS", "True" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "fake_borderless",
                Category = "Renderer",
                Title = "Borderless Fullscreen (Vulkan)",
                Description = "Enables Graphstrap's borderless fullscreen mode when Vulkan is active.",
                CustomGetter = () => App.Settings.Prop.FakeBorderlessFullscreen,
                CustomSetter = val => App.Settings.Prop.FakeBorderlessFullscreen = val
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "window_manipulation",
                Category = "Renderer",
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
            string gbsMode,
            string aaMode,
            string texMode,
            string lightMode,
            string shadowMode,
            string meshMode,
            bool applyGpuQuality,
            params string[] optionIds)
        {
            ResetAllGraphicsInternal();
            App.Settings.Prop.UseFastFlagManager = true;

            GraphicsQuality = qualityLevel;
            FramerateCap = fpsCap;
            SelectedGraphicsMode = gbsMode;
            SelectedAntiAliasing = aaMode;
            SelectedTextureQuality = texMode;
            SelectedLightingMode = lightMode;
            SelectedShadowQuality = shadowMode;
            SelectedMeshDetail = meshMode;

            var idSet = new HashSet<string>(optionIds);
            foreach (var opt in _allOptions.Where(o => idSet.Contains(o.Id)))
                opt.IsEnabled = true;

            string gpuNote = "";
            if (applyGpuQuality)
            {
                var info = GpuOptimizer.DetectGpus();
                if (info.HasNvidia || info.HasAmd)
                    gpuNote = " " + GpuOptimizer.ApplyMaxQuality();
            }

            RefreshAll();
            StatusMessage = $"{profileName} applied (Quality {qualityLevel}/10, {fpsCap} FPS).{gpuNote} Click Save to apply.";
        }

        private void ApplyUltraCinematic() => ApplyProfile(
            "Ultra Cinematic",
            10, 144, "Direct3D 11",
            "8x MSAA (Ultra Sharp)", "Ultra (Sharpest)", "Future (Most Realistic)", "Ultra (2048px)", "Maximum (No Pop-In)",
            true,
            "pbr_2022_materials", "sharp_mipmaps", "max_frm_quality", "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale"
        );

        private void ApplyBalancedHD() => ApplyProfile(
            "Balanced HD",
            7, 120, "Direct3D 11",
            "4x MSAA (Smooth)", "High", "ShadowMap (Balanced)", "High (1024px)", "Balanced",
            true,
            "sharp_mipmaps", "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale"
        );

        private void ApplyCompetitiveFPS() => ApplyProfile(
            "Competitive / Max FPS",
            3, 240, "Direct3D 11",
            "Automatic (Default)", "Medium", "Voxel (Fastest)", "Disabled (Best FPS)", "Balanced",
            false,
            "disable_postfx", "disable_grass", "disable_fog", "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale", "show_fps_counter"
        );

        private void ApplyPotatoLowEnd() => ApplyProfile(
            "Potato / Low-End PC",
            1, 60, "Direct3D 11",
            "Automatic (Default)", "Low (Best FPS)", "Voxel (Fastest)", "Disabled (Best FPS)", "Low (Potato)",
            false,
            "disable_postfx", "disable_grass", "gray_skybox", "disable_particles", "prefer_d3d11"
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
            SelectedLightingMode = "Automatic (Game Default)";
            SelectedShadowQuality = "Automatic";
            SelectedMeshDetail = "Automatic";
            App.FastFlags.SetValue("DFIntTaskSchedulerTargetFps", null);
            App.FastFlags.SetValue("DFIntDebugFRMQualityLevelOverride", null);
        }

        private void ResetAllGraphics()
        {
            ResetAllGraphicsInternal();
            GraphicsQuality = 2;
            FramerateCap = 60;
            SelectedGraphicsMode = "Automatic";
            RefreshAll();
            StatusMessage = "All graphics settings reset to defaults. Click Save to apply.";
        }
    }
}

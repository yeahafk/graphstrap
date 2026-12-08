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
        public ObservableCollection<GraphicsOptionItem> TextureOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> GeometryOptions { get; } = new();
        public ObservableCollection<GraphicsOptionItem> RendererOptions { get; } = new();

        public ICommand ApplyUltraCinematicCommand => new RelayCommand(ApplyUltraCinematic);
        public ICommand ApplyBalancedHDCommand => new RelayCommand(ApplyBalancedHD);
        public ICommand ApplyCompetitiveFPSCommand => new RelayCommand(ApplyCompetitiveFPS);
        public ICommand ApplyPotatoLowEndCommand => new RelayCommand(ApplyPotatoLowEnd);
        public ICommand ApplyGpuMaxQualityCommand => new RelayCommand(ApplyGpuMaxQuality);
        public ICommand ResetGpuTweaksCommand => new RelayCommand(ResetGpuTweaks);
        public ICommand ResetAllGraphicsCommand => new RelayCommand(ResetAllGraphics);

        public string DetectedGpuSummary
        {
            get
            {
                var info = GpuOptimizer.DetectGpus();
                if (info.Names.Count == 0)
                    return "Detected GPU: None / Generic";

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

        private readonly List<GraphicsOptionItem> _allOptions = new();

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

        public string ActiveFlagsSummary
        {
            get
            {
                var uniqueKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var opt in _allOptions)
                {
                    if (opt.IsEnabled)
                    {
                        foreach (var key in opt.Flags.Keys)
                            uniqueKeys.Add(key);
                    }
                }
                return $"Graphics Quality: {GraphicsQuality}/10  •  FPS Cap: {FramerateCap}  •  Active unique flags: {uniqueKeys.Count}";
            }
        }

        private void RefreshAll()
        {
            foreach (var opt in _allOptions)
                opt.OnPropertyChanged(nameof(GraphicsOptionItem.IsEnabled));

            OnPropertyChanged(nameof(GraphicsQuality));
            OnPropertyChanged(nameof(FramerateCap));
            OnPropertyChanged(nameof(SelectedGraphicsMode));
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
            // Lighting & Shadows
            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "future_lighting",
                Category = "Lighting",
                Title = "Future Is Bright Phase 3",
                Description = "Enables Roblox's highest-tier Future lighting for realistic shadows and specular reflections.",
                Flags = new Dictionary<string, string> { { "FFlagDebugForceFutureIsBrightPhase3", "True" } },
                ConflictsWith = new[] { "FFlagDebugForceFutureIsBrightPhase2", "FFlagDebugRenderForceTechnologyVoxel" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "shadowmap_lighting",
                Category = "Lighting",
                Title = "ShadowMap Lighting (Phase 2)",
                Description = "Uses balanced ShadowMap lighting for crisp shadows with better performance than Future.",
                Flags = new Dictionary<string, string> { { "FFlagDebugForceFutureIsBrightPhase2", "True" } },
                ConflictsWith = new[] { "FFlagDebugForceFutureIsBrightPhase3", "FFlagDebugRenderForceTechnologyVoxel" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "voxel_lighting",
                Category = "Lighting",
                Title = "Voxel Lighting",
                Description = "Forces lightweight classic Voxel lighting for maximum frame rate.",
                Flags = new Dictionary<string, string> { { "FFlagDebugRenderForceTechnologyVoxel", "True" } },
                ConflictsWith = new[] { "FFlagDebugForceFutureIsBrightPhase3", "FFlagDebugForceFutureIsBrightPhase2" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "ultra_shadows",
                Category = "Lighting",
                Title = "Ultra Shadow Map Resolution (2048px)",
                Description = "Increases dynamic shadow map resolution for sharper shadow edges.",
                Flags = new Dictionary<string, string> { { "DFIntRenderShadowMapResolution", "2048" } },
                ConflictsWith = new[] { "FIntRenderShadowIntensity" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "disable_shadows",
                Category = "Lighting",
                Title = "Disable Dynamic Shadows",
                Description = "Sets shadow intensity to 0 to eliminate shadow rendering overhead.",
                Flags = new Dictionary<string, string> { { "FIntRenderShadowIntensity", "0" } },
                ConflictsWith = new[] { "DFIntRenderShadowMapResolution" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "disable_postfx",
                Category = "Lighting",
                Title = "Disable Post-Processing Effects",
                Description = "Disables Bloom, Blur, SunRays, and ColorCorrection shaders.",
                Flags = new Dictionary<string, string> { { "FFlagDisablePostFx", "True" } }
            });

            // Textures, Materials & Environment
            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "ultra_textures",
                Category = "Textures",
                Title = "Ultra Texture Quality (Level 3)",
                Description = "Forces maximum texture resolution across all surfaces and avatars.",
                Flags = new Dictionary<string, string>
                {
                    { "DFFlagTextureQualityOverrideEnabled", "True" },
                    { "DFIntTextureQualityOverride", "3" }
                }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "low_textures",
                Category = "Textures",
                Title = "Low Texture Quality (Level 0)",
                Description = "Forces lowest texture resolution to minimize VRAM and memory usage.",
                Flags = new Dictionary<string, string>
                {
                    { "DFFlagTextureQualityOverrideEnabled", "True" },
                    { "DFIntTextureQualityOverride", "0" }
                }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "pbr_2022_materials",
                Category = "Textures",
                Title = "2022 PBR Materials",
                Description = "Enables modern physically-based rendering materials globally.",
                Flags = new Dictionary<string, string> { { "FFlagMaterialServiceUse2022Materials", "True" } }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "sharp_mipmaps",
                Category = "Textures",
                Title = "Maximum Texture Sharpness",
                Description = "Prevents Roblox from skipping high-detail texture mip levels at distance.",
                Flags = new Dictionary<string, string> { { "FIntDebugTextureManagerSkipMips", "0" } }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "disable_grass",
                Category = "Textures",
                Title = "Disable Terrain Grass",
                Description = "Sets grass render distance to 0 for cleaner visibility and higher FPS.",
                Flags = new Dictionary<string, string>
                {
                    { "FIntFRMMinGrassDistance", "0" },
                    { "FIntFRMMaxGrassDistance", "0" }
                }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "gray_skybox",
                Category = "Textures",
                Title = "Solid Gray Skybox",
                Description = "Replaces complex skyboxes with a flat gray sky to reduce GPU fill-rate.",
                Flags = new Dictionary<string, string> { { "FFlagDebugSkyGray", "True" } }
            });

            // Geometry, Fog & Effects
            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "disable_fog",
                Category = "Geometry",
                Title = "Disable World Fog",
                Description = "Removes distance fog so distant terrain and structures remain visible.",
                Flags = new Dictionary<string, string> { { "FFlagDebugDisableFog", "True" } }
            });

            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "max_mesh_lod",
                Category = "Geometry",
                Title = "Maximum Mesh Detail (Zero Pop-In)",
                Description = "Sets mesh LOD switching distances to 1000 so models stay high-poly at distance.",
                Flags = new Dictionary<string, string>
                {
                    { "DFIntCSGLevelOfDetailSwitchingDistanceStatic", "3" },
                    { "DFIntCSGLevelOfDetailSwitchingDistance", "1000" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "1000" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "1000" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "1000" }
                }
            });

            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "potato_mesh_lod",
                Category = "Geometry",
                Title = "Lowest Mesh Detail (Performance)",
                Description = "Sets mesh LOD switching distances to 0 to reduce polygon count.",
                Flags = new Dictionary<string, string>
                {
                    { "DFIntCSGLevelOfDetailSwitchingDistanceStatic", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistance", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" }
                }
            });

            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "disable_particles",
                Category = "Geometry",
                Title = "Disable Particle Emitters",
                Description = "Disables fire, smoke, sparkles, and ability particle effects.",
                Flags = new Dictionary<string, string>
                {
                    { "FFlagDebugDisableParticleEmitters", "True" },
                    { "DFIntDebugMaxParticleCount", "0" }
                }
            });

            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "max_frm_quality",
                Category = "Geometry",
                Title = "Maximum Render Distance Override (Level 21)",
                Description = "Forces internal FRM quality level to 21 for maximum draw distance.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "21" } }
            });

            // Renderer, Window & Display Pipeline
            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_d3d11",
                Category = "Renderer",
                Title = "Prefer Direct3D 11 Renderer",
                Description = "Uses Direct3D 11 for optimal Windows stability and compatibility.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferD3D11", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferVulkan" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_vulkan",
                Category = "Renderer",
                Title = "Prefer Vulkan Renderer",
                Description = "Uses the Vulkan graphics API for modern GPUs.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferVulkan", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferD3D11" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "d3d11_flipmodel",
                Category = "Renderer",
                Title = "Direct3D 11 FlipModel Frame Pacing",
                Description = "Keeps DXGI FlipModel enabled for lower input latency and smoother frames.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsDisableDirect3D11FlipModel", "False" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "disable_dpi_scale",
                Category = "Renderer",
                Title = "Disable DPI Scaling (Native Resolution)",
                Description = "Prevents Windows DPI scaling from blurring Roblox on high-DPI screens.",
                Flags = new Dictionary<string, string> { { "DFFlagDisableDPIScale", "True" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "show_fps_counter",
                Category = "Renderer",
                Title = "Show Debug FPS Counter",
                Description = "Displays Roblox's built-in FPS overlay in the top-left corner.",
                Flags = new Dictionary<string, string> { { "FFlagDebugDisplayFPS", "True" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "fake_borderless",
                Category = "Renderer",
                Title = "Borderless Fullscreen (Vulkan)",
                Description = "Enables Fishstrap's borderless fullscreen mode when using Vulkan.",
                CustomGetter = () => App.Settings.Prop.FakeBorderlessFullscreen,
                CustomSetter = val => App.Settings.Prop.FakeBorderlessFullscreen = val
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "window_manipulation",
                Category = "Renderer",
                Title = "Window Manipulation Tweaks",
                Description = "Enables Fishstrap window positioning and resizing enhancements.",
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

        private void ApplyProfile(string profileName, int qualityLevel, int fpsCap, string gbsMode, bool applyGpuQuality, params string[] optionIds)
        {
            ResetAllGraphicsInternal();
            App.Settings.Prop.UseFastFlagManager = true;

            GraphicsQuality = qualityLevel;
            FramerateCap = fpsCap;
            SelectedGraphicsMode = gbsMode;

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
            10, 144, "Direct3D 11", true,
            "future_lighting", "ultra_shadows", "ultra_textures", "pbr_2022_materials",
            "sharp_mipmaps", "max_mesh_lod", "max_frm_quality", "prefer_d3d11", "d3d11_flipmodel"
        );

        private void ApplyBalancedHD() => ApplyProfile(
            "Balanced HD",
            7, 120, "Direct3D 11", true,
            "shadowmap_lighting", "ultra_textures", "sharp_mipmaps", "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale"
        );

        private void ApplyCompetitiveFPS() => ApplyProfile(
            "Competitive / Max FPS",
            3, 240, "Direct3D 11", false,
            "disable_shadows", "disable_postfx", "disable_grass", "disable_fog",
            "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale", "show_fps_counter"
        );

        private void ApplyPotatoLowEnd() => ApplyProfile(
            "Potato / Low-End PC",
            1, 60, "Direct3D 11", false,
            "voxel_lighting", "disable_shadows", "disable_postfx", "low_textures",
            "disable_grass", "gray_skybox", "potato_mesh_lod", "disable_particles", "prefer_d3d11"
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
            StatusMessage = "All graphics settings and flags reset to defaults. Click Save to apply.";
        }
    }
}

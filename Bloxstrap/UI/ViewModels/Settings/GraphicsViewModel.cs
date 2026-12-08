using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class GraphicsOptionItem : NotifyPropertyChangedViewModel
    {
        public string Id { get; init; } = "";
        public string Category { get; init; } = "";
        public string Title { get; init; } = "";
        public string Description { get; init; } = "";
        public string Warning { get; init; } = "";
        public IReadOnlyDictionary<string, string> Flags { get; init; } = new Dictionary<string, string>();
        public string[] ConflictsWith { get; init; } = Array.Empty<string>();
        public Action? OnToggled { get; init; }

        public bool IsEnabled
        {
            get
            {
                if (Flags.Count == 0)
                    return false;

                return Flags.All(kv => App.FastFlags.GetValue(kv.Key) == kv.Value);
            }
            set
            {
                if (value)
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
        public ICommand ResetAllGraphicsCommand => new RelayCommand(ResetAllGraphics);

        private readonly List<GraphicsOptionItem> _allOptions = new();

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
                return $"Active unique graphics flags: {uniqueKeys.Count} (deduplicated)";
            }
        }

        private void RefreshAll()
        {
            foreach (var opt in _allOptions)
                opt.OnPropertyChanged(nameof(GraphicsOptionItem.IsEnabled));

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
                Warning = item.Warning,
                Flags = item.Flags,
                ConflictsWith = item.ConflictsWith,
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
                Title = "Future Is Bright Phase 3 (Realistic Lighting)",
                Description = "Forces Roblox's highest-tier Future lighting technology for realistic shadows and reflections.",
                Warning = "WARNING: Very high GPU & VRAM usage. May cause severe FPS drops or crashes on integrated graphics.",
                Flags = new Dictionary<string, string> { { "FFlagDebugForceFutureIsBrightPhase3", "True" } },
                ConflictsWith = new[] { "FFlagDebugRenderForceTechnologyVoxel" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "voxel_lighting",
                Category = "Lighting",
                Title = "Force Voxel Lighting (Classic / Lightweight)",
                Description = "Forces lightweight Voxel lighting instead of ShadowMap or Future.",
                Warning = "WARNING: Incompatible with Future Phase 3; reduces visual realism in modern games.",
                Flags = new Dictionary<string, string> { { "FFlagDebugRenderForceTechnologyVoxel", "True" } },
                ConflictsWith = new[] { "FFlagDebugForceFutureIsBrightPhase3" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "ultra_shadows",
                Category = "Lighting",
                Title = "Ultra Shadow Map Resolution (2048px)",
                Description = "Increases dynamic shadow map resolution for sharper, cleaner shadows.",
                Warning = "WARNING: Increases VRAM consumption significantly; may cause micro-stutters on <4GB GPUs.",
                Flags = new Dictionary<string, string> { { "DFIntRenderShadowMapResolution", "2048" } },
                ConflictsWith = new[] { "FIntRenderShadowIntensity" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "disable_shadows",
                Category = "Lighting",
                Title = "Disable Dynamic Shadows",
                Description = "Sets shadow intensity to 0 to eliminate shadow rendering overhead.",
                Warning = "WARNING: Removes all dynamic shadows; games may look flat and less immersive.",
                Flags = new Dictionary<string, string> { { "FIntRenderShadowIntensity", "0" } },
                ConflictsWith = new[] { "DFIntRenderShadowMapResolution" }
            });

            AddUniqueOption(LightingOptions, new GraphicsOptionItem
            {
                Id = "disable_postfx",
                Category = "Lighting",
                Title = "Disable Post-Processing Effects (Bloom / Blur / SunRays)",
                Description = "Turns off Roblox post-processing shaders for maximum clarity and lower GPU load.",
                Warning = "WARNING: Disables atmospheric lighting effects; some horror or cinematic games may look broken.",
                Flags = new Dictionary<string, string> { { "FFlagDisablePostFx", "True" } }
            });

            // Textures & Materials
            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "ultra_textures",
                Category = "Textures",
                Title = "Ultra Texture Quality Override (Level 3)",
                Description = "Forces maximum texture resolution across all surfaces and avatars.",
                Warning = "WARNING: High VRAM usage; can cause texture pop-in or crashes on low-memory systems.",
                Flags = new Dictionary<string, string>
                {
                    { "DFFlagTextureQualityOverrideEnabled", "True" },
                    { "DFIntTextureQualityOverride", "3" }
                }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "pbr_2022_materials",
                Category = "Textures",
                Title = "Force 2022 PBR Materials",
                Description = "Enables modern physically-based rendering materials globally.",
                Warning = "WARNING: Overrides classic game textures; may alter intended art style in older experiences.",
                Flags = new Dictionary<string, string> { { "FFlagMaterialServiceUse2022Materials", "True" } }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "sharp_mipmaps",
                Category = "Textures",
                Title = "Maximum Texture Sharpness (Zero MipMap Skip)",
                Description = "Prevents Roblox from skipping high-detail texture mip levels at distance.",
                Warning = "WARNING: Increases GPU memory bandwidth usage and may cause shimmering without MSAA.",
                Flags = new Dictionary<string, string> { { "FIntDebugTextureManagerSkipMips", "0" } }
            });

            AddUniqueOption(TextureOptions, new GraphicsOptionItem
            {
                Id = "disable_grass",
                Category = "Textures",
                Title = "Disable Terrain Grass & Foliage",
                Description = "Sets grass render distance to 0 for cleaner visibility and better FPS.",
                Warning = "WARNING: Removes all animated terrain grass; may affect gameplay in stealth/bush games.",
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
                Warning = "WARNING: Replaces all custom skies and day/night visuals with plain gray.",
                Flags = new Dictionary<string, string> { { "FFlagDebugSkyGray", "True" } }
            });

            // Geometry, Fog & Visibility
            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "disable_fog",
                Category = "Geometry",
                Title = "Disable World Fog",
                Description = "Removes distance fog so distant terrain and structures remain visible.",
                Warning = "WARNING: May expose unfinished map edges and slightly reduce FPS in large open worlds.",
                Flags = new Dictionary<string, string> { { "FFlagDebugDisableFog", "True" } }
            });

            AddUniqueOption(GeometryOptions, new GraphicsOptionItem
            {
                Id = "max_mesh_lod",
                Category = "Geometry",
                Title = "Maximum Mesh Detail (Zero Pop-In)",
                Description = "Sets CSG/Mesh LOD switching distances to 1000 so models stay high-poly at distance.",
                Warning = "WARNING: Heavy CPU & GPU load in detailed maps; may cause frame drops.",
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
                Id = "disable_particles",
                Category = "Geometry",
                Title = "Disable Particle Emitters",
                Description = "Disables particle effects such as fire, smoke, sparkles, and explosions.",
                Warning = "WARNING: Hides important visual combat or hazard cues in many games.",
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
                Title = "Maximum Render Quality Override (Level 21)",
                Description = "Forces Roblox's internal FRM quality level to maximum (21).",
                Warning = "WARNING: Overrides in-game graphics slider and demands maximum GPU performance.",
                Flags = new Dictionary<string, string> { { "DFIntDebugFRMQualityLevelOverride", "21" } }
            });

            // Renderer & Display Pipeline
            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_d3d11",
                Category = "Renderer",
                Title = "Force Direct3D 11 Renderer",
                Description = "Uses Microsoft Direct3D 11 for best Windows stability and compatibility.",
                Warning = "WARNING: Mutually exclusive with Vulkan. Recommended for most Windows GPUs.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferD3D11", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferVulkan" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "prefer_vulkan",
                Category = "Renderer",
                Title = "Force Vulkan Renderer (Experimental)",
                Description = "Uses the Vulkan graphics API for potentially higher throughput on modern GPUs.",
                Warning = "WARNING: Experimental on Windows; may cause black screens, artifacts, or crashes on older drivers.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsPreferVulkan", "True" } },
                ConflictsWith = new[] { "FFlagDebugGraphicsPreferD3D11" }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "d3d11_flipmodel",
                Category = "Renderer",
                Title = "Direct3D 11 FlipModel Frame Pacing",
                Description = "Keeps modern DXGI FlipModel enabled for lower input latency and smoother frame pacing.",
                Warning = "WARNING: May cause minor screen tearing if VSync is disabled in your GPU driver.",
                Flags = new Dictionary<string, string> { { "FFlagDebugGraphicsDisableDirect3D11FlipModel", "False" } }
            });

            AddUniqueOption(RendererOptions, new GraphicsOptionItem
            {
                Id = "disable_dpi_scale",
                Category = "Renderer",
                Title = "Disable DPI Scaling (Native Crisp Resolution)",
                Description = "Prevents Windows DPI scaling from blurring Roblox on high-resolution displays.",
                Warning = "WARNING: In-game UI and text may appear very small on 4K or 1440p monitors.",
                Flags = new Dictionary<string, string> { { "DFFlagDisableDPIScale", "True" } }
            });
        }

        private void ApplyProfile(string profileName, params string[] optionIds)
        {
            ResetAllGraphicsInternal();
            App.Settings.Prop.UseFastFlagManager = true;

            var idSet = new HashSet<string>(optionIds);
            foreach (var opt in _allOptions.Where(o => idSet.Contains(o.Id)))
                opt.IsEnabled = true;

            RefreshAll();
            StatusMessage = $"{profileName} applied without duplicate flags. Click Save to apply changes.";
        }

        private void ApplyUltraCinematic() => ApplyProfile(
            "Ultra Cinematic Profile",
            "future_lighting", "ultra_shadows", "ultra_textures", "pbr_2022_materials",
            "sharp_mipmaps", "max_mesh_lod", "max_frm_quality", "prefer_d3d11", "d3d11_flipmodel"
        );

        private void ApplyBalancedHD() => ApplyProfile(
            "Balanced HD Profile",
            "ultra_textures", "sharp_mipmaps", "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale"
        );

        private void ApplyCompetitiveFPS() => ApplyProfile(
            "Competitive / Max FPS Profile",
            "disable_shadows", "disable_postfx", "disable_grass", "disable_fog",
            "prefer_d3d11", "d3d11_flipmodel", "disable_dpi_scale"
        );

        private void ResetAllGraphicsInternal()
        {
            foreach (var opt in _allOptions)
            {
                foreach (var key in opt.Flags.Keys)
                    App.FastFlags.SetValue(key, null);
            }
        }

        private void ResetAllGraphics()
        {
            ResetAllGraphicsInternal();
            RefreshAll();
            StatusMessage = "All custom graphics flags cleared. Click Save to apply changes.";
        }
    }
}

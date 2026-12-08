using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Enums.FlagPresets;
using System.Windows;
using Bloxstrap.UI.Elements.Settings.Pages;
using Wpf.Ui.Mvvm.Contracts;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        private Dictionary<string, object>? _preResetFlags;

        private string _multifarmStatus = "";
        public string MultifarmStatus
        {
            get => _multifarmStatus;
            set
            {
                _multifarmStatus = value;
                OnPropertyChanged(nameof(MultifarmStatus));
                OnPropertyChanged(nameof(HasMultifarmStatus));
            }
        }

        public bool HasMultifarmStatus => !string.IsNullOrEmpty(MultifarmStatus);

        public ICommand OptimizeMultifarmCommand => new RelayCommand(() => ApplyMultifarmOptimization(ultra: false));
        public ICommand OptimizeUltraMultifarmCommand => new RelayCommand(() => ApplyMultifarmOptimization(ultra: true));
        public ICommand ResetMultifarmCommand => new RelayCommand(ResetMultifarmOptimization);

        public event EventHandler? RequestPageReloadEvent;
        
        public event EventHandler? OpenFlagEditorEvent;

        private void OpenFastFlagEditor() => OpenFlagEditorEvent?.Invoke(this, EventArgs.Empty);

        public ICommand OpenFastFlagEditorCommand => new RelayCommand(OpenFastFlagEditor);

        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }

        public IReadOnlyDictionary<MSAAMode, string?> MSAALevels => FastFlagManager.MSAAModes;

        public MSAAMode SelectedMSAALevel
        {
            get => MSAALevels.FirstOrDefault(x => x.Value == App.FastFlags.GetPreset("Rendering.MSAA")).Key;
            set => App.FastFlags.SetPreset("Rendering.MSAA", MSAALevels[value]);
        }

        public IReadOnlyDictionary<RenderingMode, string> RenderingModes => FastFlagManager.RenderingModes;

        public RenderingMode SelectedRenderingMode
        {
            get => App.FastFlags.GetPresetEnum(RenderingModes, "Rendering.Mode", "True");
            set
            {
                if (value != RenderingMode.Vulkan)
                    App.Settings.Prop.FakeBorderlessFullscreen = false; // vulkan exclusive

                App.FastFlags.SetPresetEnum("Rendering.Mode", value.ToString(), "True");
            }
        }

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
        }

        private static readonly string[] LODLevels = { "L0", "L12", "L23", "L34" };

        public bool FRMQualityOverrideEnabled
        {
            get => App.FastFlags.GetPreset("Rendering.FRMQualityOverride") != null;
            set
            {
                if (value)
                    FRMQualityOverride = 21;
                else
                    App.FastFlags.SetPreset("Rendering.FRMQualityOverride", null);

                OnPropertyChanged(nameof(FRMQualityOverride));
                OnPropertyChanged(nameof(FRMQualityOverrideEnabled));
            }
        }

        public int FRMQualityOverride
        {
            get => int.TryParse(App.FastFlags.GetPreset("Rendering.FRMQualityOverride"), out var x) ? x : 21;
            set
            {
                App.FastFlags.SetPreset("Rendering.FRMQualityOverride", value);

                OnPropertyChanged(nameof(FRMQualityOverride));
            }
        }

        public bool MeshQualityEnabled
        {
            get => App.FastFlags.GetPreset("Geometry.MeshLOD.Static") != null;
            set
            {
                if (value)
                {
                    // we enable level 3 by default
                    MeshQuality = 3;
                }
                else
                {
                    foreach (string level in LODLevels)
                        App.FastFlags.SetPreset($"Geometry.MeshLOD.{level}", null);

                    App.FastFlags.SetPreset("Geometry.MeshLOD.Static", null);
                }

                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }

        public int MeshQuality
        {
            get => int.TryParse(App.FastFlags.GetPreset("Geometry.MeshLOD.Static"), out var x) ? x : 0;
            set
            {
                // holy..
                int clamped = Math.Clamp(value, 0, LODLevels.Length - 1);

                for (int i = 0; i < LODLevels.Length; i++)
                {
                    int lodValue = (Math.Clamp(clamped - i, 0, 3) + 1) * 250;
                    string lodLevel = LODLevels[i];

                    App.FastFlags.SetPreset($"Geometry.MeshLOD.{lodLevel}", lodValue);
                }

                App.FastFlags.SetPreset("Geometry.MeshLOD.Static", clamped);
                OnPropertyChanged(nameof(MeshQuality));
                OnPropertyChanged(nameof(MeshQualityEnabled));
            }
        }

        private void ApplyMultifarmOptimization(bool ultra)
        {
            App.Settings.Prop.UseFastFlagManager = true;

            var multifarmFlags = new Dictionary<string, string>
            {
                { "DFIntDebugFRMQualityLevelOverride", "1" },
                { "FFlagDisablePostFx", "True" },
                { "DFFlagTextureQualityOverrideEnabled", "True" },
                { "DFIntTextureQualityOverride", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceStatic", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistance", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" },
                { "FIntDebugForceMSAASamples", "1" },
                { "FFlagDebugSkyGray", "True" },
                { "FIntRenderShadowIntensity", "0" },
                { "FIntFRMMinGrassDistance", "0" },
                { "FIntFRMMaxGrassDistance", "0" },
                { "DFIntTaskSchedulerTargetFps", ultra ? "15" : "30" }
            };

            if (ultra)
            {
                multifarmFlags["FFlagDebugDisableParticleEmitters"] = "True";
                multifarmFlags["DFIntDebugMaxParticleCount"] = "0";
                multifarmFlags["FFlagDebugRenderForceTechnologyVoxel"] = "True";
            }
            else
            {
                App.FastFlags.SetValue("FFlagDebugDisableParticleEmitters", null);
                App.FastFlags.SetValue("DFIntDebugMaxParticleCount", null);
                App.FastFlags.SetValue("FFlagDebugRenderForceTechnologyVoxel", null);
            }

            foreach (var kv in multifarmFlags)
                App.FastFlags.SetValue(kv.Key, kv.Value);

            if (App.GlobalSettings.Loaded)
            {
                App.GlobalSettings.SetPreset("Rendering.FramerateCap", ultra ? 15 : 30);
                App.GlobalSettings.SetPreset("Rendering.SavedQualityLevel", "1");
            }

            OnPropertyChanged(nameof(UseFastFlagManager));
            OnPropertyChanged(nameof(FRMQualityOverrideEnabled));
            OnPropertyChanged(nameof(FRMQualityOverride));
            OnPropertyChanged(nameof(MeshQualityEnabled));
            OnPropertyChanged(nameof(MeshQuality));
            OnPropertyChanged(nameof(SelectedMSAALevel));

            MultifarmStatus = ultra
                ? "Ultra Potato Multifarm (15 FPS) applied! Click Save to persist changes."
                : "Optimize Roblox to Multifarm (30 FPS) applied! Click Save to persist changes.";
        }

        private void ResetMultifarmOptimization()
        {
            string[] keysToClear =
            {
                "DFIntDebugFRMQualityLevelOverride",
                "FFlagDisablePostFx",
                "DFFlagTextureQualityOverrideEnabled",
                "DFIntTextureQualityOverride",
                "DFIntCSGLevelOfDetailSwitchingDistanceStatic",
                "DFIntCSGLevelOfDetailSwitchingDistance",
                "DFIntCSGLevelOfDetailSwitchingDistanceL12",
                "DFIntCSGLevelOfDetailSwitchingDistanceL23",
                "DFIntCSGLevelOfDetailSwitchingDistanceL34",
                "FIntDebugForceMSAASamples",
                "FFlagDebugSkyGray",
                "FIntRenderShadowIntensity",
                "FIntFRMMinGrassDistance",
                "FIntFRMMaxGrassDistance",
                "DFIntTaskSchedulerTargetFps",
                "FFlagDebugDisableParticleEmitters",
                "DFIntDebugMaxParticleCount",
                "FFlagDebugRenderForceTechnologyVoxel"
            };

            foreach (var key in keysToClear)
                App.FastFlags.SetValue(key, null);

            if (App.GlobalSettings.Loaded)
                App.GlobalSettings.SetPreset("Rendering.FramerateCap", 60);

            RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            MultifarmStatus = "Multifarm optimization flags cleared. Click Save to persist changes.";
        }

        public bool ResetConfiguration
        {
            get => _preResetFlags is not null;

            set
            {
                if (value)
                {
                    _preResetFlags = new(App.FastFlags.Prop);
                    App.FastFlags.Prop.Clear();
                }
                else
                {
                    App.FastFlags.Prop = _preResetFlags!;
                    _preResetFlags = null;
                }

                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}

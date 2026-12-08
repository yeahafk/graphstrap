using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Bloxstrap.Enums.FlagPresets;
using Bloxstrap.Utility;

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
        public ICommand RunAiMultifarmCommand => new RelayCommand(async () => await RunAiMultifarmAsync());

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

        public bool MultiInstanceEnabled
        {
            get => App.Settings.Prop.MultiInstanceLaunching;
            set
            {
                App.Settings.Prop.MultiInstanceLaunching = value;
                if (value)
                    App.Settings.Prop.ConfirmLaunches = false;
                App.Settings.Save();
                OnPropertyChanged(nameof(MultiInstanceEnabled));
                if (value)
                    Bloxstrap.Utility.MultiInstanceManager.EnsureHostRunning();
                MultifarmStatus = value
                    ? "Multi-Instance enabled & unlocked! You can now launch 2+ Roblox windows simultaneously."
                    : "Multi-Instance disabled & saved.";
            }
        }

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
                    App.Settings.Prop.FakeBorderlessFullscreen = false;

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

        private async Task RunAiMultifarmAsync()
        {
            string prompt = string.IsNullOrWhiteSpace(AiPrompt)
                ? "Configure Graphstrap for multifarming multiple Roblox accounts simultaneously with Multi-Instance enabled."
                : AiPrompt;

            IsAiBusy = true;
            MultifarmStatus = "AI is analyzing your hardware and configuring Multifarm & FastFlags...";

            try
            {
                var res = await AiService.AskAsync(prompt, "FastFlags & Multifarm");
                if (res.Success && res.Actions is not null)
                {
                    string applied = AiService.ApplyActions(res.Actions);
                    OnPropertyChanged(nameof(MultiInstanceEnabled));
                    OnPropertyChanged(nameof(UseFastFlagManager));
                    MultifarmStatus = $"{res.Message}\n\n[{applied}]";
                }
                else
                {
                    MultifarmStatus = string.IsNullOrWhiteSpace(res.Message)
                        ? "AI returned an empty response."
                        : res.Message;
                }
            }
            catch (Exception ex)
            {
                MultifarmStatus = $"AI error: {ex.Message}";
            }
            finally
            {
                IsAiBusy = false;
            }
        }

        private void ApplyMultifarmOptimization(bool ultra)
        {
            App.Settings.Prop.UseFastFlagManager = true;
            App.Settings.Prop.MultiInstanceLaunching = true;
            App.Settings.Prop.ConfirmLaunches = false;

            foreach (var deniedKey in GraphicsViewModel.DeniedLegacyFlags)
                App.FastFlags.SetValue(deniedKey, null);

            // Only verified allowlisted FastFlags confirmed accepted by Roblox
            var multifarmFlags = new Dictionary<string, string>
            {
                { "DFIntDebugFRMQualityLevelOverride", "1" },
                { "DFFlagTextureQualityOverrideEnabled", "True" },
                { "DFIntTextureQualityOverride", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistance", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" },
                { "FIntDebugForceMSAASamples", "1" },
                { "FFlagDebugSkyGray", "True" },
                { "FIntFRMMinGrassDistance", "0" },
                { "FIntFRMMaxGrassDistance", "0" },
                { "FIntGrassMovementReducedMotionFactor", "0" }
            };

            if (ultra)
                multifarmFlags["DFFlagDebugPauseVoxelizer"] = "True";
            else
                App.FastFlags.SetValue("DFFlagDebugPauseVoxelizer", null);

            foreach (var kv in multifarmFlags)
                App.FastFlags.SetValue(kv.Key, kv.Value);

            if (App.GlobalSettings.Loaded)
            {
                App.GlobalSettings.SetOrCreateUserSetting("int", "FramerateCap", ultra ? 15 : 30);
                App.GlobalSettings.SetOrCreateUserSetting("token", "SavedQualityLevel", 1);
                App.GlobalSettings.SetOrCreateUserSetting("int", "GraphicsQualityLevel", 1);
                App.GlobalSettings.SetOrCreateUserSetting("bool", "MaxQualityEnabled", "false");
                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsOptimizationMode", "2");
                App.GlobalSettings.SetReadOnly(true);
                App.GlobalSettings.Save();
            }

            App.Settings.Save();
            App.FastFlags.Save();

            Bloxstrap.Utility.MultiInstanceManager.EnsureHostRunning();

            OnPropertyChanged(nameof(UseFastFlagManager));
            OnPropertyChanged(nameof(MultiInstanceEnabled));
            MultifarmStatus = ultra
                ? "Ultra Potato Multifarm (15 FPS + Multi-Instance ON) saved! Any running Roblox windows are unlocked — you can open 2+ windows."
                : "Optimize Roblox to Multifarm (30 FPS + Multi-Instance ON) saved! Any running Roblox windows are unlocked — you can open 2+ windows.";
        }

        private void ResetMultifarmOptimization()
        {
            foreach (var deniedKey in GraphicsViewModel.DeniedLegacyFlags)
                App.FastFlags.SetValue(deniedKey, null);

            string[] keysToClear =
            {
                "DFIntDebugFRMQualityLevelOverride",
                "DFFlagTextureQualityOverrideEnabled",
                "DFIntTextureQualityOverride",
                "DFIntCSGLevelOfDetailSwitchingDistance",
                "DFIntCSGLevelOfDetailSwitchingDistanceL12",
                "DFIntCSGLevelOfDetailSwitchingDistanceL23",
                "DFIntCSGLevelOfDetailSwitchingDistanceL34",
                "FIntDebugForceMSAASamples",
                "FFlagDebugSkyGray",
                "FIntFRMMinGrassDistance",
                "FIntFRMMaxGrassDistance",
                "FIntGrassMovementReducedMotionFactor",
                "DFFlagDebugPauseVoxelizer"
            };

            foreach (var key in keysToClear)
                App.FastFlags.SetValue(key, null);

            if (App.GlobalSettings.Loaded)
            {
                App.GlobalSettings.SetOrCreateUserSetting("int", "FramerateCap", 60);
                App.GlobalSettings.SetOrCreateUserSetting("token", "SavedQualityLevel", 2);
                App.GlobalSettings.SetOrCreateUserSetting("int", "GraphicsQualityLevel", 2);
                App.GlobalSettings.SetOrCreateUserSetting("token", "GraphicsOptimizationMode", "1");
                App.GlobalSettings.SetReadOnly(false);
                App.GlobalSettings.Save();
            }

            App.Settings.Prop.MultiInstanceLaunching = false;
            App.Settings.Save();
            App.FastFlags.Save();

            OnPropertyChanged(nameof(MultiInstanceEnabled));
            RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            MultifarmStatus = "Multifarm optimization & Multi-Instance cleared and saved.";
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

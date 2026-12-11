using System.Windows;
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
                    MultiInstanceManager.EnsureHostRunning();
                MultifarmStatus = value
                    ? "Multi-Instance enabled & unlocked! You can now launch 2+ Roblox windows simultaneously."
                    : "Multi-Instance disabled & saved.";
            }
        }

        public event EventHandler? RequestPageReloadEvent;
        
        public event EventHandler? OpenFlagEditorEvent;

        private void OpenFastFlagEditor() => OpenFlagEditorEvent?.Invoke(this, EventArgs.Empty);

        public ICommand OpenFastFlagEditorCommand => new RelayCommand(OpenFastFlagEditor);

        public Visibility CanShowFastFlagEditor => App.IsStudioInstalled ? Visibility.Visible : Visibility.Collapsed;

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

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
        }

        public IReadOnlyDictionary<TextureQuality, string?> TextureQualities => FastFlagManager.TextureQualityLevels;

        public TextureQuality SelectedTextureQuality
        {
            get => TextureQualities.Where(x => x.Value == App.FastFlags.GetPreset("Rendering.TextureQuality.Level")).FirstOrDefault().Key;
            set
            {
                if (value == TextureQuality.Default)
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality", null);
                }
                else
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality.OverrideEnabled", "True");
                    App.FastFlags.SetPreset("Rendering.TextureQuality.Level", TextureQualities[value]);
                }
            }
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

        private void ApplyMultifarmOptimization(bool ultra)
        {
            App.Settings.Prop.UseFastFlagManager = true;
            App.Settings.Prop.MultiInstanceLaunching = true;
            App.Settings.Prop.ConfirmLaunches = false;

            foreach (var deniedKey in GraphicsViewModel.DeniedLegacyFlags)
                App.FastFlags.SetValue(deniedKey, null);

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

            MultiInstanceManager.EnsureHostRunning();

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
    }
}

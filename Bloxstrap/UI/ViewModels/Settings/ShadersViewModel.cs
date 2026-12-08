using Bloxstrap.Utility;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class ShadersViewModel : NotifyPropertyChangedViewModel
    {
        private bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged(nameof(IsBusy));
                OnPropertyChanged(nameof(CanToggle));
            }
        }

        public bool CanToggle => !IsBusy;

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

        public string CompatibilityVerdict { get; }
        public string HardwareSummary { get; }

        public ShadersViewModel()
        {
            var hw = HardwareMonitorInfo.GetSnapshot();
            string gpuText = hw.GpuInfo.Names.Count > 0
                ? string.Join(", ", hw.GpuInfo.Names)
                : "Generic display adapter";

            HardwareSummary = $"GPU: {gpuText} | Monitor: {hw.Width}x{hw.Height} @ {hw.RefreshRateHz}Hz | RAM: {hw.TotalRamGb:F0} GB | CPU: {hw.CpuThreads} threads";
            CompatibilityVerdict = EvaluateShaderCompatibility(hw, gpuText);
        }

        private static string EvaluateShaderCompatibility(HardwareMonitorInfo.SystemHardwareSnapshot hw, string gpuText)
        {
            string upper = gpuText.ToUpperInvariant();
            bool hasDedicated =
                upper.Contains("RTX") || upper.Contains("GTX") ||
                upper.Contains("RX ") || upper.Contains("RADEON RX") ||
                upper.Contains("ARC A") || upper.Contains("ARC B");

            bool looksIntegrated =
                !hasDedicated && (upper.Contains("INTEL") || upper.Contains("UHD") || upper.Contains("IRIS") ||
                upper.Contains("VEGA") || upper.Contains("RADEON(TM) GRAPHICS") || upper.Contains("BASIC RENDER"));

            if (looksIntegrated || hw.TotalRamGb < 7.5 || hw.CpuThreads < 4)
            {
                return "Low / May Struggle: UniShaders uses heavy ReShade passes (SSR, SSDO, RCAO, ADOF, Bloom). Integrated graphics or low RAM may drop below 25-30 FPS. Turn off AO/DOF in the Home menu if it lags.";
            }

            bool highEnd =
                upper.Contains("RTX 30") || upper.Contains("RTX 40") || upper.Contains("RTX 50") ||
                upper.Contains("RX 67") || upper.Contains("RX 68") || upper.Contains("RX 69") ||
                upper.Contains("RX 77") || upper.Contains("RX 78") || upper.Contains("RX 79");

            if (highEnd && hw.TotalRamGb >= 15.5)
            {
                string resNote = hw.Width >= 3840
                    ? "At 4K, heavy passes like SSDO/DOF may dip below 60 FPS in demanding games."
                    : "Should run smoothly at 60+ FPS in 1080p/1440p.";
                return $"Can Run Smoothly: Dedicated high-end GPU + sufficient RAM detected. {resNote}";
            }

            return "Can Run (Medium FPS): Dedicated/mid-range GPU detected. Expect 45-60 FPS at 1080p with UniShaders; disable ADOF or SSDO in the Home menu for higher FPS.";
        }

        public IReadOnlyList<string> AvailablePresets { get; } = new[]
        {
            "UniShaders",
            "InnerBloom"
        };

        public string SelectedPreset
        {
            get => string.IsNullOrWhiteSpace(App.Settings.Prop.ShaderPreset) ? "UniShaders" : App.Settings.Prop.ShaderPreset;
            set
            {
                if (App.Settings.Prop.ShaderPreset == value)
                    return;

                App.Settings.Prop.ShaderPreset = value;
                App.Settings.Save();
                OnPropertyChanged(nameof(SelectedPreset));
                StatusMessage = ShaderManager.ApplySelectedPreset();
            }
        }

        public bool ShadersEnabled
        {
            get => App.Settings.Prop.ShadersEnabled;
            set
            {
                if (App.Settings.Prop.ShadersEnabled == value || IsBusy)
                    return;

                _ = ToggleShadersAsync(value);
            }
        }

        private async Task ToggleShadersAsync(bool enabled)
        {
            IsBusy = true;
            StatusMessage = enabled
                ? "Installing & enabling UniShaders (downloading Unishade + all ReShade .fx shaders if needed)..."
                : "Disabling UniShaders...";

            string result = await ShaderManager.SetEnabledAsync(enabled, msg => StatusMessage = msg);
            StatusMessage = result;
            OnPropertyChanged(nameof(ShadersEnabled));
            IsBusy = false;
        }
    }
}

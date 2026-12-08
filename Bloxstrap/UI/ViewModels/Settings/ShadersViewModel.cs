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
            StatusMessage = enabled ? "Enabling UniShaders..." : "Disabling UniShaders...";

            string result = await ShaderManager.SetEnabledAsync(enabled, msg => StatusMessage = msg);
            StatusMessage = result;
            OnPropertyChanged(nameof(ShadersEnabled));
            IsBusy = false;
        }
    }
}

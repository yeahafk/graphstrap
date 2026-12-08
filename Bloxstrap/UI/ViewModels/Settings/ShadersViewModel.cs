using Bloxstrap.Utility;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class ShadersViewModel : NotifyPropertyChangedViewModel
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

        public bool ShadersEnabled
        {
            get => App.Settings.Prop.ShadersEnabled;
            set
            {
                if (App.Settings.Prop.ShadersEnabled == value)
                    return;

                StatusMessage = ShaderManager.Apply(value);
                OnPropertyChanged(nameof(ShadersEnabled));
            }
        }
    }
}

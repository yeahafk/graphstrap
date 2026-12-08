using System.Windows.Input;
using Bloxstrap.Utility;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class AiAssistantViewModel : NotifyPropertyChangedViewModel
    {
        private string _promptText = "";
        public string PromptText
        {
            get => _promptText;
            set
            {
                _promptText = value;
                OnPropertyChanged(nameof(PromptText));
            }
        }

        private string _responseText = "Ask me anything about Roblox graphics, FPS, GPU optimization, FastFlags, or Multifarm. I can inspect your hardware and apply settings automatically.";
        public string ResponseText
        {
            get => _responseText;
            set
            {
                _responseText = value;
                OnPropertyChanged(nameof(ResponseText));
            }
        }

        private bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged(nameof(IsBusy));
                OnPropertyChanged(nameof(CanSend));
            }
        }

        public bool CanSend => !IsBusy;

        private AiRecommendedActions? _pendingActions;
        public bool HasPendingActions => _pendingActions is not null;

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

        private string _apiKeyInput = "";
        public string ApiKeyInput
        {
            get => _apiKeyInput;
            set
            {
                _apiKeyInput = value;
                OnPropertyChanged(nameof(ApiKeyInput));
            }
        }

        private string _proxyUrlInput = AiService.GetProxyUrl() ?? "";
        public string ProxyUrlInput
        {
            get => _proxyUrlInput;
            set
            {
                _proxyUrlInput = value;
                OnPropertyChanged(nameof(ProxyUrlInput));
            }
        }

        public string CredentialStatus => AiService.GetCredentialSourceDescription();

        public IReadOnlyList<string> AiLanguages { get; } = new[]
        {
            "English",
            "Español",
            "Français",
            "Português",
            "Deutsch",
            "Auto (Same as Prompt)"
        };

        public string SelectedAiLanguage
        {
            get => string.IsNullOrWhiteSpace(App.Settings.Prop.AiLanguage) ? "English" : App.Settings.Prop.AiLanguage;
            set
            {
                if (App.Settings.Prop.AiLanguage == value)
                    return;
                App.Settings.Prop.AiLanguage = value;
                App.Settings.Save();
                OnPropertyChanged(nameof(SelectedAiLanguage));
                StatusMessage = $"AI response language set to {value}.";
            }
        }

        public ICommand SendPromptCommand => new RelayCommand(async () => await SendPromptAsync(PromptText));
        public ICommand QuickMaxQualityCommand => new RelayCommand(async () => await SendPromptAsync("Analyze my GPU and configure Roblox for maximum graphics quality and sharpness."));
        public ICommand QuickMaxFpsCommand => new RelayCommand(async () => await SendPromptAsync("Optimize Roblox for maximum FPS and lowest input lag."));
        public ICommand QuickMultifarmCommand => new RelayCommand(async () => await SendPromptAsync("Configure Graphstrap and Roblox for multifarming multiple accounts at once with multi-instance enabled and minimal CPU/RAM usage."));
        public ICommand QuickFixLagCommand => new RelayCommand(async () => await SendPromptAsync("Check my current settings and fix stuttering, lag, or conflicting tweaks."));
        public ICommand ApplyPendingActionsCommand => new RelayCommand(ApplyPendingActions);
        public ICommand SaveCredentialsCommand => new RelayCommand(SaveCredentials);

        private async Task SendPromptAsync(string prompt)
        {
            if (IsBusy || string.IsNullOrWhiteSpace(prompt))
                return;

            IsBusy = true;
            _pendingActions = null;
            OnPropertyChanged(nameof(HasPendingActions));
            StatusMessage = "";
            ResponseText = "Thinking...";

            var result = await AiService.AskAsync(prompt, "AI Assistant");
            ResponseText = result.Message;
            _pendingActions = result.Actions;
            OnPropertyChanged(nameof(HasPendingActions));

            if (!result.Success && !string.IsNullOrEmpty(result.RawError))
                StatusMessage = result.Message;

            IsBusy = false;
        }

        private void ApplyPendingActions()
        {
            if (_pendingActions is null)
                return;

            string summary = AiService.ApplyActions(_pendingActions);
            _pendingActions = null;
            OnPropertyChanged(nameof(HasPendingActions));
            StatusMessage = summary;
        }

        private void SaveCredentials()
        {
            if (!string.IsNullOrWhiteSpace(ApiKeyInput))
            {
                AiService.SaveApiKey(ApiKeyInput);
                ApiKeyInput = "";
            }

            AiService.SaveProxyUrl(ProxyUrlInput);
            OnPropertyChanged(nameof(CredentialStatus));
            StatusMessage = $"AI connection settings saved ({AiService.GetCredentialSourceDescription()}).";
        }
    }
}

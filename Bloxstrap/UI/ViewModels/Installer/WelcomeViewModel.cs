namespace Bloxstrap.UI.ViewModels.Installer
{
    public class WelcomeViewModel : NotifyPropertyChangedViewModel
    {
        // formatting is done here instead of in xaml, it's just a bit easier
        public string MainText => String.Format(
            Strings.Installer_Welcome_MainText,
            "[github.com/yeahafk/graphstrap](https://github.com/yeahafk/graphstrap)",
            "[github.com/yeahafk/graphstrap/releases](https://github.com/yeahafk/graphstrap/releases)"
        );

        public bool CanContinue { get; set; } = false;
    }
}

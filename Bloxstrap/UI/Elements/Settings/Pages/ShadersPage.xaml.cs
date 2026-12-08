using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class ShadersPage
    {
        public ShadersPage()
        {
            DataContext = new ShadersViewModel();
            InitializeComponent();
        }
    }
}

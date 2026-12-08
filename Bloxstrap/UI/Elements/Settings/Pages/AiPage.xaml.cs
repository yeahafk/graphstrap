using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class AiPage
    {
        public AiPage()
        {
            DataContext = new AiAssistantViewModel();
            InitializeComponent();
        }
    }
}

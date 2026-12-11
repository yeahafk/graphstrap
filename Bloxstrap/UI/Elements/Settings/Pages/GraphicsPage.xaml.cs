using System.Windows;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class GraphicsPage
    {
        private bool _initialLoad = false;
        private readonly GraphicsViewModel _viewModel;

        public GraphicsPage()
        {
            _viewModel = new GraphicsViewModel();
            DataContext = _viewModel;
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_initialLoad)
            {
                _initialLoad = true;
                return;
            }

            _viewModel.RefreshFromState();
        }
    }
}

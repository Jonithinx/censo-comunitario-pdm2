using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class MapaPage : ContentPage
{
    public MapaPage(MapaViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


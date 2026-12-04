using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class PendientesPage : ContentPage
{
    public PendientesPage(PendientesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


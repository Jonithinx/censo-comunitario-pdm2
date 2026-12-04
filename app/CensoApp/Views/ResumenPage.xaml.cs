using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class ResumenPage : ContentPage
{
    public ResumenPage(ResumenViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


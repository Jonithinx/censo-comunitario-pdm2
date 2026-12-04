using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class PersonaDetailPage : ContentPage
{
    public PersonaDetailPage(PersonaDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


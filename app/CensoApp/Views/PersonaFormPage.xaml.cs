using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class PersonaFormPage : ContentPage
{
    public PersonaFormPage(PersonaFormViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


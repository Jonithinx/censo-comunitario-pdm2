using CensoApp.ViewModels;

namespace CensoApp.Views;

public partial class PersonasListPage : ContentPage
{
    public PersonasListPage(PersonasListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}


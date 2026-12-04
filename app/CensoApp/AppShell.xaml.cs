using CensoApp.Views;

namespace CensoApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("personaDetalle", typeof(PersonaDetailPage));
        Routing.RegisterRoute("personaForm", typeof(PersonaFormPage));
        Routing.RegisterRoute("pendientes", typeof(PendientesPage));
        Routing.RegisterRoute("resumen", typeof(ResumenPage));
        Routing.RegisterRoute("mapa", typeof(MapaPage));
    }
}

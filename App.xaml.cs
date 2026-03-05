using System.Configuration;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace DemonstrativoAferição;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Força formato brasileiro (vírgula como separador decimal)
        var ptBR = new CultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = ptBR;
        CultureInfo.DefaultThreadCurrentUICulture = ptBR;

        // Garante que StringFormat nos bindings XAML também use pt-BR
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                XmlLanguage.GetLanguage(ptBR.IetfLanguageTag)));

        base.OnStartup(e);
    }
}


using System.Windows;
using WorkshopApp.Data;

namespace WorkshopApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Database.Initialize();
    }
}

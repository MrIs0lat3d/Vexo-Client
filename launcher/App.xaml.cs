using System.Windows;
namespace Vexo;
public partial class App : Application
{
    private System.Threading.Mutex? mutex;
    protected override void OnStartup(StartupEventArgs e)
    {
        mutex=new System.Threading.Mutex(true,"Local\\VexoNativeLauncher",out bool first);
        if(!first){Shutdown();return;}
        DispatcherUnhandledException+=(s,a)=>{MessageBox.Show("Vexo encountered an error. Reopen the launcher if necessary.","Vexo Client",MessageBoxButton.OK,MessageBoxImage.Error);a.Handled=true;};
        base.OnStartup(e);
    }
    protected override void OnExit(ExitEventArgs e){mutex?.Dispose();base.OnExit(e);}
}
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
namespace Vexo;
public partial class App : Application
{
    private System.Threading.Mutex? mutex;
    private bool reporting;
    protected override void OnStartup(StartupEventArgs e)
    {
        mutex=new System.Threading.Mutex(true,"Local\\VexoNativeLauncher",out bool first);
        if(!first){Shutdown();return;}
        StartupDiagnostics.Begin();
        ShutdownMode=ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException+=(s,a)=>{
            a.Handled=true;
            Report(a.Exception,"Dispatcher");
            if(!StartupDiagnostics.Ready)Shutdown(1);
        };
        try{
            if(e.Args.Contains("--safe-rendering",StringComparer.OrdinalIgnoreCase)){
                RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
                StartupDiagnostics.Mark("Software rendering requested");
            }
            base.OnStartup(e);
            StartupDiagnostics.Mark("Constructing main window");
            var window=new MainWindow();
            MainWindow=window;
            ShutdownMode=ShutdownMode.OnMainWindowClose;
            StartupDiagnostics.Mark("Showing main window");
            window.Show();
        }catch(Exception ex){Report(ex,"Startup");Shutdown(1);}
    }
    private void Report(Exception ex,string context){
        StartupDiagnostics.Failure(context,ex);
        if(reporting)return;
        reporting=true;
        try{
            var cause=ex.GetBaseException();
            string details=StartupDiagnostics.Ready?cause.GetType().Name:cause.GetType().Name+": "+cause.Message;
            MessageBox.Show("Vexo "+(StartupDiagnostics.Ready?"encountered an error":"could not start")+".\n\nStep: "+StartupDiagnostics.Phase+"\n"+details+"\n\nDiagnostic log:\n"+StartupDiagnostics.LogPath,"Vexo Client",MessageBoxButton.OK,MessageBoxImage.Error);
        }finally{reporting=false;}
    }
    protected override void OnExit(ExitEventArgs e){mutex?.Dispose();base.OnExit(e);}
}
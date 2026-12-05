using System.IO;
using System.Text;
namespace Vexo;
internal static class StartupDiagnostics
{
    internal static string LogPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vexo Client","startup.log");
    internal static string Phase {get;private set;}="Application initialization";
    internal static bool Ready {get;private set;}
    static readonly object Gate=new();
    internal static void Begin(){try{lock(Gate){Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);File.WriteAllText(LogPath,"Vexo startup "+DateTimeOffset.Now.ToString("O")+Environment.NewLine,Encoding.UTF8);}}catch{}}
    internal static void Mark(string phase){Phase=phase;Write("STEP "+phase);}
    internal static void Complete(){Ready=true;Mark("Launcher ready");}
    internal static void Failure(string context,Exception ex){
        // Keep detailed startup exceptions local. After startup, avoid arbitrary
        // exception messages because network/game errors can contain credentials.
        var text=new StringBuilder("ERROR "+context+" / "+Phase);
        for(Exception? e=ex;e!=null;e=e.InnerException){
            text.AppendLine().Append(e.GetType().FullName).Append(": ");
            if(!Ready)text.Append(e.Message);
            else text.Append("(message omitted after startup)");
            text.AppendLine().Append(e.StackTrace);
        }
        Write(text.ToString());
    }
    static void Write(string s){try{lock(Gate){Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);File.AppendAllText(LogPath,DateTimeOffset.Now.ToString("HH:mm:ss.fff")+" "+s+Environment.NewLine,Encoding.UTF8);}}catch{}}
}
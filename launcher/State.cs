using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace Vexo;
public sealed class Instance
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public string Name {get;set;}="Minecraft";
    public string Version {get;set;}="1.21.1";
    public string Loader {get;set;}="fabric";
    public string LoaderVersion {get;set;}="";
    public string Icon {get;set;}="default";
    public long Seconds {get;set;}
    public override string ToString()=>Name+" • "+Version+" / "+Loader;
}
public sealed class Settings
{
    public List<Instance> Instances {get;set;}=new();
    public List<string> Servers {get;set;}=new();
    public int Ram {get;set;}=4096;
    public string Java {get;set;}="auto";
    public int Render {get;set;}=12;
    public int Simulation {get;set;}=8;
    public bool AutoRotate {get;set;}=true;
    public string Accent {get;set;}="#FF7C1D";
    public bool ReduceMotion {get;set;}
    public string StageTheme {get;set;}="Ember";
    public Guid? SelectedInstance {get;set;}
}
public static class Store
{
    public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vexo Client");
    public static readonly JsonSerializerOptions Options=new(){PropertyNameCaseInsensitive=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase,WriteIndented=true};
    public static string InstanceDir(Instance i)=>Path.Combine(Root,"instances",i.Id.ToString());
    public static Settings Load(){Directory.CreateDirectory(Root);var file=Path.Combine(Root,"settings.json");if(!File.Exists(file))return new();try{return JsonSerializer.Deserialize<Settings>(File.ReadAllText(file),Options)??new();}catch{File.Copy(file,file+".recovery-"+DateTime.UtcNow.Ticks);return new();}}
    public static void Save(Settings s)=>Write(Path.Combine(Root,"settings.json"),JsonSerializer.Serialize(s,Options));
    public static void Write(string file,string value){Directory.CreateDirectory(Path.GetDirectoryName(file)!);string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(tmp,value);File.Move(tmp,file,true);}
    public static JsonObject Config(Instance i){var file=Path.Combine(InstanceDir(i),"config","vexo.json");return File.Exists(file)?JsonNode.Parse(File.ReadAllText(file))?.AsObject()??new():new();}
    public static void SaveConfig(Instance i,JsonObject c)=>Write(Path.Combine(InstanceDir(i),"config","vexo.json"),c.ToJsonString(Options));
    public static JsonObject Project(){
        var file=Path.Combine(AppContext.BaseDirectory,"config","project.json");
        try{return JsonNode.Parse(File.ReadAllText(file))?.AsObject()??new JsonObject();}
        catch(Exception ex){StartupDiagnostics.Failure("Reading project configuration; sign-in disabled",ex);return new JsonObject();}
    }
    public static bool InRange(string s)=>System.Text.RegularExpressions.Regex.IsMatch(s,@"^\d+\.\d+(\.\d+)?$")&&Version.TryParse(s,out var v)&&v>=new Version(1,13);
    public static string? Module(Instance i)=>(i.Version,i.Loader) switch {("1.21.1","fabric")=>"vexo-ingame-1.21.1.jar",("1.20.1","fabric")=>"vexo-fabric-1.20.1.jar",("1.21.1","forge")=>"vexo-forge-1.21.1.jar",_=>null};
}
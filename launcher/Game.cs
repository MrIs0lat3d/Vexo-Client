using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Installer.Forge;
using CmlLib.Core.Installer.NeoForge;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Vexo;
public static class Game
{
    internal static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(60)};
    static Game(){Http.DefaultRequestHeaders.UserAgent.ParseAdd("Vexo-Client/0.7.0 (github.com/MrIs0lat3d/Vexo-Client)");}
    public static async Task<JsonNode> Json(string url,CancellationToken ct=default)=>await Http.GetFromJsonAsync<JsonNode>(url,ct)??throw new IOException("Empty server response.");
    public static async Task<string[]> Versions(){
        var manifest=await Json("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
        return manifest["versions"]!.AsArray().Where(v=>v?["type"]?.ToString()=="release").Select(v=>v!["id"]!.ToString()).Where(Store.InRange).Distinct().OrderByDescending(v=>System.Version.Parse(v)).ToArray();
    }
    public static async Task Play(Instance i,Settings settings,GameAccount account,string clientId,Action<string> progress,CancellationToken ct)
    {
        if(account.Expires<=DateTimeOffset.UtcNow.AddMinutes(1))throw new InvalidOperationException("Please sign in again.");
        if(!Store.InRange(i.Version))throw new InvalidOperationException("Version outside supported launcher range.");
        string directory=Store.InstanceDir(i);
        var (version,launcher)=await Prepare(i,settings,directory,progress,ct);
        if(account.Expires<=DateTimeOffset.UtcNow.AddMinutes(1))throw new InvalidOperationException("Session expired during installation. Sign in again.");
        var launch=new MLaunchOption{Session=new MSession{Username=account.Name,UUID=account.Uuid,AccessToken=account.Token,Xuid=account.Xuid},MaximumRamMb=settings.Ram,MinimumRamMb=512,GameLauncherName="Vexo Client",GameLauncherVersion="0.7.0",ClientId=clientId};
        if(settings.Java!="auto")launch.JavaPath=settings.Java;
        var process=await launcher.BuildProcessAsync(version,launch);
        using(process){
            process.StartInfo.UseShellExecute=false;process.StartInfo.RedirectStandardOutput=true;process.StartInfo.RedirectStandardError=true;
            process.StartInfo.Environment.Remove("_JAVA_OPTIONS");process.StartInfo.Environment.Remove("JAVA_TOOL_OPTIONS");process.StartInfo.Environment.Remove("JDK_JAVA_OPTIONS");
            process.OutputDataReceived+=(_,__)=>{};process.ErrorDataReceived+=(_,__)=>{};
            var started=DateTime.UtcNow;process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
            progress("Minecraft is running");await process.WaitForExitAsync();i.Seconds+=(long)(DateTime.UtcNow-started).TotalSeconds;progress("Minecraft exited ("+process.ExitCode+")");
        }
    }
    internal static async Task<(string Version,MinecraftLauncher Launcher)> Prepare(Instance i,Settings settings,string installRoot,Action<string> progress,CancellationToken ct){
        string directory=Store.InstanceDir(i);Directory.CreateDirectory(directory);Directory.CreateDirectory(installRoot);
        var path=new MinecraftPath(installRoot);var launcher=new MinecraftLauncher(path);
        string version=i.Version;
        progress("Preparing "+i.Loader+" "+i.Version+"…");
        if(i.Loader=="fabric"){
            if(System.Version.Parse(i.Version)<new System.Version(1,14))throw new InvalidOperationException("Fabric requires a supported game version.");
            var entries=(await Json("https://meta.fabricmc.net/v2/versions/loader/"+Uri.EscapeDataString(i.Version),ct)).AsArray();
            var entry=string.IsNullOrWhiteSpace(i.LoaderVersion)?entries.FirstOrDefault(e=>e?["loader"]?["stable"]?.GetValue<bool>()==true)??entries.FirstOrDefault():entries.FirstOrDefault(e=>e?["loader"]?["version"]?.ToString()==i.LoaderVersion);
            if(entry==null)throw new InvalidOperationException("No compatible Fabric loader.");
            string lv=entry["loader"]!["version"]!.ToString();
            var profile=await Json("https://meta.fabricmc.net/v2/versions/loader/"+Uri.EscapeDataString(i.Version)+"/"+Uri.EscapeDataString(lv)+"/profile/json",ct);
            version=Catalog.SafeName(profile["id"]!.ToString());
            Store.Write(Path.Combine(installRoot,"versions",version,version+".json"),profile.ToJsonString());
            launcher=new MinecraftLauncher(path);
        }else if(i.Loader=="forge"){
            var forge=new ForgeInstaller(launcher);
            var options=new ForgeInstallOptions{CancellationToken=ct,JavaPath=settings.Java=="auto"?null:settings.Java};
            version=string.IsNullOrWhiteSpace(i.LoaderVersion)?await forge.Install(i.Version,options):await forge.Install(i.Version,i.LoaderVersion,options);
        }else if(i.Loader=="neoforge"){
            var forge=new NeoForgeInstaller(launcher);
            var options=new ForgeInstallOptions{CancellationToken=ct,JavaPath=settings.Java=="auto"?null:settings.Java};
            version=string.IsNullOrWhiteSpace(i.LoaderVersion)?await forge.Install(i.Version,options):await forge.Install(i.Version,i.LoaderVersion,options);
        }else if(i.Loader=="quilt"){
            // Use Quilt's official loader metadata. The generated profile is consumed by CmlLib.
            var entries=(await Json("https://meta.quiltmc.org/v3/versions/loader/"+Uri.EscapeDataString(i.Version),ct)).AsArray();
            var entry=string.IsNullOrWhiteSpace(i.LoaderVersion)?entries.FirstOrDefault():entries.FirstOrDefault(v=>v?["loader"]?["version"]?.ToString()==i.LoaderVersion);
            if(entry==null)throw new InvalidOperationException("No compatible Quilt loader.");
            string lv=entry["loader"]!["version"]!.ToString();
            var profile=await Json("https://meta.quiltmc.org/v3/versions/loader/"+Uri.EscapeDataString(i.Version)+"/"+Uri.EscapeDataString(lv)+"/profile/json",ct);
            version=Catalog.SafeName(profile["id"]!.ToString());Store.Write(Path.Combine(installRoot,"versions",version,version+".json"),profile.ToJsonString());
            launcher=new MinecraftLauncher(path);
        }else if(i.Loader!="vanilla")throw new InvalidOperationException("Unknown loader.");
        ct.ThrowIfCancellationRequested();
        progress("Downloading Minecraft files and Java…");
        await launcher.InstallAsync(version);
        ct.ThrowIfCancellationRequested();
        string? module=Store.Module(i);
        if(module!=null&&File.Exists(Path.Combine(AppContext.BaseDirectory,"modules",module))){
            if(i.Loader=="fabric")await Catalog.Install(i,"mod","P7dR8mSH",ct);
            string mods=Path.Combine(directory,"mods");Directory.CreateDirectory(mods);File.Copy(Path.Combine(AppContext.BaseDirectory,"modules",module),Path.Combine(mods,module),true);
        }
        string opts=Path.Combine(directory,"options.txt");
        var lines=File.Exists(opts)?File.ReadAllLines(opts).Where(l=>!l.StartsWith("renderDistance:")&&!l.StartsWith("simulationDistance:")).ToList():new List<string>();
        lines.Add("renderDistance:"+settings.Render);lines.Add("simulationDistance:"+settings.Simulation);Store.Write(opts,string.Join("\n",lines)+"\n");
        return (version,launcher);
    }
}

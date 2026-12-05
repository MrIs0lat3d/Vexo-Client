using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace Vexo;
internal static class OfficialLauncher
{
    internal static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),".minecraft");
    internal static string[] Profiles()=>new[]{"launcher_profiles.json","launcher_profiles_microsoft_store.json"}.Select(n=>Path.Combine(Root,n)).Where(File.Exists).ToArray();
    internal static bool Running()=>Process.GetProcesses().Any(p=>{try{return p.ProcessName.Equals("MinecraftLauncher",StringComparison.OrdinalIgnoreCase)||p.ProcessName.Equals("Minecraft",StringComparison.OrdinalIgnoreCase);}catch{return false;}finally{p.Dispose();}});
    internal static async Task Prepare(Instance instance,Settings settings,Action<string> progress,CancellationToken ct){
        if(Profiles().Length==0)throw new IOException("Open the official Minecraft Launcher and sign in first, then close it.");
        if(Running())throw new IOException("Close the official Minecraft Launcher before preparing the installation.");
        var (version,_)=await Game.Prepare(instance,settings,Root,progress,ct);
        ct.ThrowIfCancellationRequested();
        if(Running())throw new IOException("Close the official launcher and try again. Minecraft files have been prepared.");
        // Do not access account storage, session files or tokens. Back up the installation
        // profile file, preserve unrelated installations, and write only the Vexo entry.
        foreach(string file in Profiles()){
            var root=JsonNode.Parse(await File.ReadAllTextAsync(file,ct))?.AsObject()??throw new IOException("Invalid Minecraft installation profile file.");
            if(root["profiles"] is not JsonObject profiles)throw new IOException("Unrecognized Minecraft installation profile format.");
            string key="vexo-"+instance.Id.ToString("N");
            var item=profiles[key] as JsonObject??new JsonObject();
            item["name"]="Vexo - "+instance.Name;item["type"]="custom";item["lastVersionId"]=version;item["gameDir"]=Store.InstanceDir(instance);
            item["javaArgs"]="-Xmx"+Math.Clamp(settings.Ram,1024,32768)+"M";if(settings.Java!="auto")item["javaDir"]=settings.Java;else item.Remove("javaDir");
            if(item["created"]==null)item["created"]=DateTime.UtcNow.ToString("O");
            if(item["icon"]==null)item["icon"]="Furnace";
            if(profiles[key]==null)profiles[key]=item;
            File.Copy(file,file+".vexo-backup-"+DateTime.UtcNow.Ticks);
            Store.Write(file,root.ToJsonString(Store.Options));
        }
    }
}
public partial class MainWindow
{
    void ShowOfficialAccount(){
        var w=new Window{Owner=this,Title="Minecraft account",Width=470,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brush("#1C2029"),Foreground=Brush("#EDF0F5"),ResizeMode=ResizeMode.NoResize};
        var panel=Stack(Text("Play with your Microsoft account",21,true),Text("Use the official Minecraft Launcher to sign in and launch a Vexo installation. This does not require an Azure registration from you, and Vexo never reads your Microsoft tokens.",13,margin:new Thickness(0,12,0,10)),Text("Direct Vexo sign-in still requires an authorized application ID. The official launcher stays responsible for account and game ownership checks.",12,muted:true),Row(Button("Get Minecraft Launcher",()=>Open("https://www.minecraft.net/download")),Button("Prepare instance",()=>{w.Close();PrepareOfficial();},true)));
        panel.Margin=new Thickness(22);w.Content=panel;w.ShowDialog();
    }
    void PrepareOfficial(){
        if(busy)return;
        if(selected==null){CreateInstance();return;}
        var i=selected;
        if(MessageBox.Show(this,"Prepare a Vexo installation in the official Minecraft Launcher? Close the official launcher first. Your Vexo worlds and mods stay in their own instance folder. You will sign in and press Play in the official launcher.","Prepare Minecraft installation",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        Run(async()=>{await OfficialLauncher.Prepare(i,settings,SetStatus,lifetime.Token);SetStatus("Vexo installation prepared");MessageBox.Show(this,"Open the official Minecraft Launcher, select Vexo - "+i.Name+" under Installations, and press Play. Sign in there using your own Microsoft account.","Vexo installation",MessageBoxButton.OK,MessageBoxImage.Information);});
    }
}
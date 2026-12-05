using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
namespace Vexo;
public record ReleaseAsset(Version Version,Uri Url,long Size,string Sha256);
public static class Updater
{
    public static async Task<ReleaseAsset?> Check(CancellationToken ct){
        var r=await Game.Json("https://api.github.com/repos/MrIs0lat3d/Vexo-Client/releases/latest",ct);
        string tag=r["tag_name"]?.ToString()??"";
        if(!System.Text.RegularExpressions.Regex.IsMatch(tag,@"^v\d+\.\d+\.\d+$")||!Version.TryParse(tag[1..],out var v)||v<=new Version(0,7,0))return null;
        string name="Vexo-Client-Setup-"+v+".exe";var asset=r["assets"]!.AsArray().FirstOrDefault(a=>a?["name"]?.ToString()==name);if(asset==null)throw new IOException("Release missing installer.");
        var url=new Uri(asset["browser_download_url"]!.ToString());if(url.AbsoluteUri!="https://github.com/MrIs0lat3d/Vexo-Client/releases/download/"+tag+"/"+name)throw new IOException("Unexpected update origin.");
        string digest=asset["digest"]?.ToString()??"";long size=asset["size"]!.GetValue<long>();if(!System.Text.RegularExpressions.Regex.IsMatch(digest,@"^sha256:[a-fA-F0-9]{64}$")||size<=0||size>1_000_000_000)throw new IOException("Missing update integrity metadata.");
        return new(v,url,size,digest[7..]);
    }
    public static async Task Install(ReleaseAsset asset,Action<string> progress,CancellationToken ct){
        string dir=Path.Combine(Store.Root,"updates");Directory.CreateDirectory(dir);string dest=Path.Combine(dir,"Vexo-Client-Setup-"+asset.Version+".exe"),tmp=dest+".download";
        try{using var response=await Game.Http.GetAsync(asset.Url,HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();await using(var input=await response.Content.ReadAsStreamAsync(ct))await using(var output=File.Create(tmp)){byte[] b=new byte[65536];long n=0;int k;while((k=await input.ReadAsync(b,ct))>0){n+=k;if(n>asset.Size)throw new IOException("Invalid update length.");await output.WriteAsync(b.AsMemory(0,k),ct);progress("Downloading update "+n*100/asset.Size+"%");}if(n!=asset.Size)throw new IOException("Incomplete update.");}await using(var file=File.OpenRead(tmp)){if(!Convert.ToHexString(await SHA256.HashDataAsync(file,ct)).Equals(asset.Sha256,StringComparison.OrdinalIgnoreCase))throw new IOException("Update checksum mismatch.");}File.Move(tmp,dest,true);Process.Start(new ProcessStartInfo(dest){UseShellExecute=true});}finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
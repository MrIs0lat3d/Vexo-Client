using System.IO;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
namespace Vexo;
public record ContentItem(string Id,string Title,string Description,string? Icon,long Downloads);
public static class Catalog
{
    static readonly Dictionary<string,string> Folders=new(){{"mod","mods"},{"resourcepack","resourcepacks"},{"shader","shaderpacks"}};
    const string Api="https://api.modrinth.com/v2/";
    public static string SafeName(string name){if(string.IsNullOrWhiteSpace(name)||name=="."||name==".."||name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.EndsWith(".")||name.EndsWith(" "))throw new IOException("Unsafe file name.");return name;}
    public static string Folder(Instance i,string kind){string d=Path.Combine(Store.InstanceDir(i),Folders[kind]);Directory.CreateDirectory(d);return d;}
    public static async Task<List<ContentItem>> Search(Instance i,string kind,string query,CancellationToken ct){
        var facets=new JsonArray(new JsonArray("project_type:"+kind),new JsonArray("versions:"+i.Version));
        if(kind=="mod"){if(i.Loader=="vanilla")return new();facets.Add(new JsonArray("categories:"+i.Loader));}
        var j=await Game.Json(Api+"search?limit=30&query="+Uri.EscapeDataString(query)+"&facets="+Uri.EscapeDataString(facets.ToJsonString()),ct);
        return j["hits"]!.AsArray().Select(v=>new ContentItem(v!["project_id"]!.ToString(),v["title"]!.ToString(),v["description"]?.ToString()??"",v["icon_url"]?.ToString(),v["downloads"]?.GetValue<long>()??0)).ToList();
    }
    public static Task Install(Instance i,string kind,string project,CancellationToken ct)=>InstallOne(i,kind,project,null,new HashSet<string>(),ct);
    static async Task InstallOne(Instance i,string kind,string project,string? version,HashSet<string> seen,CancellationToken ct){
        if(!System.Text.RegularExpressions.Regex.IsMatch(project,@"^[A-Za-z0-9_-]+$"))throw new IOException("Invalid project ID.");
        if(!seen.Add(project))return;
        if(seen.Count>64)throw new IOException("Too many dependencies.");
        string route=Api+"project/"+project+"/version?game_versions="+Uri.EscapeDataString(new JsonArray(i.Version).ToJsonString());
        if(kind=="mod")route+="&loaders="+Uri.EscapeDataString(new JsonArray(i.Loader).ToJsonString());
        var versions=(await Game.Json(route,ct)).AsArray();
        var v=version!=null?versions.FirstOrDefault(x=>x?["id"]?.ToString()==version):versions.FirstOrDefault(x=>x?["version_type"]?.ToString()=="release")??versions.FirstOrDefault();
        if(v==null)throw new IOException("No matching "+project+" release for this version and loader.");
        foreach(var dep in v["dependencies"]?.AsArray()??new JsonArray()){
            if(dep?["dependency_type"]?.ToString()!="required")continue;
            string? id=dep["project_id"]?.ToString(),vid=dep["version_id"]?.ToString();
            if(id==null&&vid!=null)id=(await Game.Json(Api+"version/"+Uri.EscapeDataString(vid),ct))["project_id"]?.ToString();
            if(id==null)throw new IOException("A required dependency must be installed manually.");
            await InstallOne(i,kind,id,vid,seen,ct);
        }
        var files=v["files"]!.AsArray();var file=files.FirstOrDefault(x=>x?["primary"]?.GetValue<bool>()==true)??files.FirstOrDefault()??throw new IOException("Missing download.");
        string name=SafeName(file["filename"]!.ToString());
        if(!name.EndsWith(kind=="mod"?".jar":".zip",StringComparison.OrdinalIgnoreCase))throw new IOException("Unexpected file extension.");
        var url=new Uri(file["url"]!.ToString());if(url.Scheme!="https"||url.Host!="cdn.modrinth.com")throw new IOException("Unexpected download host.");
        long size=file["size"]!.GetValue<long>();string hash=file["hashes"]!["sha512"]!.ToString();
        if(size<1||size>300_000_000||hash.Length!=128)throw new IOException("Invalid download metadata.");
        string dest=Path.Combine(Folder(i,kind),name),tmp=dest+"."+Guid.NewGuid().ToString("N")+".download";
        try{
            using var response=await Game.Http.GetAsync(url,System.Net.Http.HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();
            await using(var input=await response.Content.ReadAsStreamAsync(ct))
            await using(var output=File.Create(tmp)){
                byte[] buffer=new byte[65536];long n=0;int read;
                while((read=await input.ReadAsync(buffer,ct))>0){n+=read;if(n>size)throw new IOException("Unexpected file size.");await output.WriteAsync(buffer.AsMemory(0,read),ct);}
                if(n!=size)throw new IOException("Incomplete download.");
            }
            await using(var data=File.OpenRead(tmp)){if(!Convert.ToHexString(await SHA512.HashDataAsync(data,ct)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new IOException("Download checksum mismatch.");}
            if(File.Exists(dest)){await using var data=File.OpenRead(dest);if(!Convert.ToHexString(await SHA512.HashDataAsync(data,ct)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new IOException("A different file with that name already exists.");}
            else File.Move(tmp,dest);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
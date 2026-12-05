using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
namespace Vexo;
internal record FeaturedServer(string Name,string Address,bool? Online,int Players);
internal static class ServerDirectory
{
    static readonly (string Name,string Address)[] List={("Hypixel","mc.hypixel.net"),("Wynncraft","play.wynncraft.com"),("CubeCraft","play.cubecraft.net"),("Donut SMP","donutsmp.net"),("MCC Island","play.mccisland.net"),("Complex Gaming","hub.mc-complex.com")};
    static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(8)};
    internal static async Task<FeaturedServer[]> Load(CancellationToken ct){
        var items=await Task.WhenAll(List.Select(async item=>{
            try{var data=await Http.GetFromJsonAsync<JsonObject>("https://api.mcsrvstat.us/3/"+item.Address,ct);return new FeaturedServer(item.Name,item.Address,data?["online"]?.GetValue<bool>(),data?["players"]?["online"]?.GetValue<int>()??0);}
            catch{return new FeaturedServer(item.Name,item.Address,null,0);}
        }));return items.OrderByDescending(s=>s.Online==true).ThenByDescending(s=>s.Players).ToArray();
    }
}
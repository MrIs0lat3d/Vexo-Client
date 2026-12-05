using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json;
namespace Vexo;
public sealed record GameAccount(string Name,string Uuid,string Token,string Xuid,string? Skin,bool Slim,DateTimeOffset Expires,string Refresh);
public sealed class AccountService
{
    static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(30)};
    const string Auth="https://login.microsoftonline.com/consumers/oauth2/v2.0/";
    static string FileName=>Path.Combine(Store.Root,"account.dpapi");
    public string ClientId {get;}=Environment.GetEnvironmentVariable("VEXO_MICROSOFT_CLIENT_ID")?.Trim()??Store.Project()["microsoftClientId"]?.GetValue<string>()??"";
    public bool IsConfigured=>Guid.TryParse(ClientId,out _);
    static string B64(byte[] b)=>Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');
    static async Task<JsonObject> Post(string url,HttpContent content,CancellationToken ct){using var r=await Http.PostAsync(url,content,ct);if(!r.IsSuccessStatusCode)throw new InvalidOperationException("Authentication failed ("+(int)r.StatusCode+"). Check account permissions and application approval.");return (await r.Content.ReadFromJsonAsync<JsonObject>(cancellationToken:ct))!;}
    async Task<GameAccount> Exchange(JsonObject token,string fallback,CancellationToken ct){
        var x=await Post("https://user.auth.xboxlive.com/user/authenticate",JsonContent.Create(new{Properties=new{AuthMethod="RPS",SiteName="user.auth.xboxlive.com",RpsTicket="d="+token["access_token"]!.GetValue<string>()},RelyingParty="http://auth.xboxlive.com",TokenType="JWT"},options:new JsonSerializerOptions()),ct);
        var y=await Post("https://xsts.auth.xboxlive.com/xsts/authorize",JsonContent.Create(new{Properties=new{SandboxId="RETAIL",UserTokens=new[]{x["Token"]!.GetValue<string>()}},RelyingParty="rp://api.minecraftservices.com/",TokenType="JWT"},options:new JsonSerializerOptions()),ct);
        var claims=y["DisplayClaims"]!["xui"]![0]!;
        var m=await Post("https://api.minecraftservices.com/authentication/login_with_xbox",JsonContent.Create(new{identityToken="XBL3.0 x="+claims["uhs"]!.GetValue<string>()+";"+y["Token"]!.GetValue<string>()}),ct);
        string access=m["access_token"]!.GetValue<string>();
        using var request=new HttpRequestMessage(HttpMethod.Get,"https://api.minecraftservices.com/minecraft/profile");request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",access);
        using var response=await Http.SendAsync(request,ct);if(!response.IsSuccessStatusCode)throw new InvalidOperationException("A valid Minecraft Java profile is required.");
        var p=(await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken:ct))!;
        var skin=p["skins"]?.AsArray().FirstOrDefault(s=>s?["state"]?.ToString()=="ACTIVE");
        var a=new GameAccount(p["name"]!.GetValue<string>(),p["id"]!.GetValue<string>(),access,claims["xid"]?.ToString()??"",skin?["url"]?.ToString(),skin?["variant"]?.ToString()=="SLIM",DateTimeOffset.UtcNow.AddSeconds(m["expires_in"]!.GetValue<int>()),token["refresh_token"]?.ToString()??fallback);
        if(!string.IsNullOrEmpty(a.Refresh)){try{File.WriteAllBytes(FileName,ProtectedData.Protect(Encoding.UTF8.GetBytes(a.Refresh),Encoding.UTF8.GetBytes(ClientId),DataProtectionScope.CurrentUser));}catch{/* Session remains in memory. */}}
        return a;
    }
    public async Task<GameAccount?> Restore(CancellationToken ct){if(!Guid.TryParse(ClientId,out _)||!File.Exists(FileName))return null;try{var refresh=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName),Encoding.UTF8.GetBytes(ClientId),DataProtectionScope.CurrentUser));var t=await Post(Auth+"token",new FormUrlEncodedContent(new Dictionary<string,string>{{"client_id",ClientId},{"grant_type","refresh_token"},{"refresh_token",refresh},{"scope","XboxLive.signin offline_access"}}),ct);return await Exchange(t,refresh,ct);}catch{return null;}}
    public async Task<GameAccount> SignIn(CancellationToken ct){
        if(!Guid.TryParse(ClientId,out _))throw new InvalidOperationException("Microsoft sign-in is not configured in this development build. No paid subscription is required by Vexo; the project still needs an authorized application.");
        var verifier=B64(RandomNumberGenerator.GetBytes(48));var state=B64(RandomNumberGenerator.GetBytes(32));
        // Reserve a loopback port then immediately bind the HTTP listener.
        var tcp=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);tcp.Start();int port=((IPEndPoint)tcp.LocalEndpoint).Port;tcp.Stop();
        string redirect=$"http://127.0.0.1:{port}/callback/";
        using var server=new HttpListener();server.Prefixes.Add(redirect);server.Start();
        string Q(Dictionary<string,string> v)=>string.Join("&",v.Select(k=>Uri.EscapeDataString(k.Key)+"="+Uri.EscapeDataString(k.Value)));
        Process.Start(new ProcessStartInfo(Auth+"authorize?"+Q(new(){{"client_id",ClientId},{"response_type","code"},{"redirect_uri",redirect},{"response_mode","query"},{"scope","XboxLive.signin offline_access"},{"state",state},{"code_challenge",B64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))},{"code_challenge_method","S256"},{"prompt","select_account"}})){UseShellExecute=true});
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromMinutes(3));
        string? code=null;
        while(code==null){var c=await server.GetContextAsync().WaitAsync(timeout.Token);bool valid=c.Request.HttpMethod=="GET"&&c.Request.QueryString["state"]==state;var msg=Encoding.UTF8.GetBytes(valid?"Return to Vexo Client. You may close this tab.":"Invalid request.");c.Response.StatusCode=valid?200:400;c.Response.ContentType="text/plain; charset=utf-8";c.Response.Headers["Cache-Control"]="no-store";await c.Response.OutputStream.WriteAsync(msg,timeout.Token);c.Response.Close();if(valid){code=c.Request.QueryString["code"]??throw new InvalidOperationException("Sign-in was cancelled.");}}
        var token=await Post(Auth+"token",new FormUrlEncodedContent(new Dictionary<string,string>{{"client_id",ClientId},{"grant_type","authorization_code"},{"code",code},{"redirect_uri",redirect},{"code_verifier",verifier}}),timeout.Token);
        return await Exchange(token,"",timeout.Token);
    }
    public void SignOut(){if(File.Exists(FileName))File.Delete(FileName);}
}
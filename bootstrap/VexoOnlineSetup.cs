using System;
using System.IO;
using System.Net;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Web.Script.Serialization;

internal sealed class SetupWindow : Form
{
    const string Repo = "https://api.github.com/repos/MrIs0lat3d/Vexo-Client/releases/latest";
    const string AssetPrefix = "https://github.com/MrIs0lat3d/Vexo-Client/releases/download/";
    readonly Label state = new Label();
    readonly ProgressBar bar = new ProgressBar();
    readonly Button install = new Button();
    bool downloading;
    public SetupWindow()
    {
        Text = "Vexo Client Setup"; ClientSize = new Size(480, 236);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(21,24,31); ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var title = new Label { Text="VEXO CLIENT", Font=new Font("Segoe UI",24,FontStyle.Bold), ForeColor=Color.FromArgb(255,124,29), AutoSize=true, Location=new Point(24,22) };
        var subtitle = new Label { Text="Your Game. Evolved.", AutoSize=true, Location=new Point(28,68) };
        state.Location=new Point(28,108); state.Size=new Size(424,46); state.Text="Download the newest published Vexo installer from GitHub.";
        bar.Location=new Point(28,159); bar.Size=new Size(424,9);
        install.Location=new Point(316,185); install.Size=new Size(136,32); install.Text="Download & install"; install.BackColor=Color.FromArgb(255,124,29); install.ForeColor=Color.Black; install.FlatStyle=FlatStyle.Flat;
        Controls.AddRange(new Control[]{title,subtitle,state,bar,install});
        install.Click+=async (sender,args)=>await Download();
        FormClosing+=(sender,args)=>{if(downloading){args.Cancel=true;state.Text="Please finish the download or close it after an error.";}}; 
    }
    async System.Threading.Tasks.Task Download()
    {
        install.Enabled=false; downloading=true; string local=null;
        try
        {
            ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
            using(var client=new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent]="Vexo-Online-Setup/1.0";
                client.Headers[HttpRequestHeader.Accept]="application/vnd.github+json";
                state.Text="Checking latest stable release...";
                var json=await client.DownloadStringTaskAsync(new Uri(Repo));
                var serializer=new JavaScriptSerializer { MaxJsonLength=4000000 };
                var release=serializer.DeserializeObject(json) as Dictionary<string,object>;
                var tag=Convert.ToString(release["tag_name"]);
                if(!Regex.IsMatch(tag,@"^v[0-9]+\.[0-9]+\.[0-9]+$"))throw new Exception("No stable versioned release found.");
                var name="Vexo-Client-Setup-"+tag.Substring(1)+".exe";
                Dictionary<string,object> asset=null;
                foreach(var item in (object[])release["assets"]){var candidate=item as Dictionary<string,object>;if(candidate!=null&&Convert.ToString(candidate["name"])==name){asset=candidate;break;}}
                if(asset==null)throw new Exception("This release has no Windows installer.");
                var digest=asset.ContainsKey("digest")?Convert.ToString(asset["digest"]):"";
                if(!Regex.IsMatch(digest,@"^sha256:[a-fA-F0-9]{64}$"))throw new Exception("GitHub did not supply a valid SHA-256 digest.");
                var expectedUrl=AssetPrefix+tag+"/"+name;
                if(Convert.ToString(asset["browser_download_url"])!=expectedUrl)throw new Exception("Unexpected release download address.");
                var size=Convert.ToInt64(asset["size"]);
                if(size<=0||size>2000000000L)throw new Exception("Invalid installer size.");
                var folder=Path.Combine(Path.GetTempPath(),"VexoSetup-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder); local=Path.Combine(folder,name);
                client.Headers[HttpRequestHeader.Accept]="application/octet-stream";
                client.DownloadProgressChanged+=(s,e)=>{bar.Value=Math.Max(0,Math.Min(100,e.ProgressPercentage));state.Text="Downloading Vexo "+tag+" — "+bar.Value+"%";};
                await client.DownloadFileTaskAsync(new Uri(expectedUrl),local);
                state.Text="Verifying installer integrity...";
                if(new FileInfo(local).Length!=size)throw new Exception("Installer download size mismatch.");
                string actual;using(var hash=SHA256.Create())using(var file=File.OpenRead(local))actual=BitConverter.ToString(hash.ComputeHash(file)).Replace("-","").ToLowerInvariant();
                if(!String.Equals(actual,digest.Substring(7),StringComparison.OrdinalIgnoreCase))throw new Exception("Installer checksum mismatch.");
                downloading=false;
                if(MessageBox.Show(this,"Download verified against the GitHub release. Open the Vexo installer?","Vexo Client",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(local){UseShellExecute=true}); Close();return;
                }
                state.Text="Download cancelled before installation.";
            }
        }
        catch(Exception e){state.Text=e.Message;if(local!=null)try{File.Delete(local);}catch{}}
        finally{downloading=false;install.Enabled=true;}
    }
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new SetupWindow());}
}
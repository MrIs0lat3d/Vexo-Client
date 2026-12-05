using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Vexo;
public partial class MainWindow:Window
{
    readonly Settings settings;
    readonly AccountService accounts;
    readonly CancellationTokenSource lifetime=new();
    readonly Dictionary<string,Button> nav=new();
    GameAccount? account;
    Instance? selected;
    SkinView? skin;
    string page="Play";
    int pageGeneration;
    bool busy,restoring=true;
    static readonly string[] pages={"Play","Instances","Content","Servers","Media","Performance","News","Settings"};
    static readonly string[] icons={"M7,4 L21,12 7,20 Z","M2,8 L12,3 22,8 12,13 Z M2,12 L12,17 22,12 M2,16 L12,21 22,16","M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z","M3,4 H21 V10 H3 Z M3,14 H21 V20 H3 Z M6,7 H9 M6,17 H9","M3,4 H21 V20 H3 Z M3,17 L9,10 14,15 17,12 21,17","M12,2 L22,8 V17 L12,22 2,17 V8 Z M7,12 L11,16 17,8","M4,3 H20 V21 H4 Z M8,7 H16 M8,11 H16 M8,15 H14","M3,6 H21 M3,12 H21 M3,18 H21 M8,3 V9 M16,9 V15 M10,15 V21"};
    public MainWindow(){
        StartupDiagnostics.Mark("Loading WPF XAML");
        InitializeComponent();
        StartupDiagnostics.Mark("Reading launcher settings");
        settings=Store.Load();accounts=new();selected=settings.Instances.FirstOrDefault(i=>i.Id==settings.SelectedInstance)??settings.Instances.FirstOrDefault();ApplyAccent();
        StartupDiagnostics.Mark("Loading window icon");
        try{var resource=Application.GetResourceStream(new Uri("Assets/vexo.ico",UriKind.Relative));if(resource!=null){using var stream=resource.Stream;Icon=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);}}catch(Exception ex){StartupDiagnostics.Failure("Optional window icon",ex);}
        StartupDiagnostics.Mark("Building navigation and branding");
        SmallLogo.Content=Logo();RailLogo.Content=Logo();SplashLogo.Content=Logo();
        for(int i=0;i<pages.Length;i++){
            string name=pages[i];
            var stack=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var glyph=new System.Windows.Shapes.Path{Data=Geometry.Parse(icons[i]),Stroke=Brush("#C5CCD8"),StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stretch=Stretch.Uniform,Width=22,Height=22,HorizontalAlignment=HorizontalAlignment.Center};
            var caption=Text(name,11,margin:new Thickness(0,5,0,0));caption.TextAlignment=TextAlignment.Center;
            stack.Children.Add(glyph);stack.Children.Add(caption);
            var button=new Button{Content=stack,Margin=new Thickness(0,2,0,2),ToolTip=name};
            button.SetResourceReference(StyleProperty,"NavButton");button.Click+=(_,__)=>ShowPage(name);
            Navigation.Children.Add(button);nav[name]=button;
        }
        Loaded+=OnWindowLoaded;
        Closing+=(_,e)=>{if(busy){e.Cancel=true;SetStatus("Finish the current operation before closing Vexo.");}else lifetime.Cancel();};
    }
    async void OnWindowLoaded(object sender,RoutedEventArgs e){
        Loaded-=OnWindowLoaded;
        try{
            StartupDiagnostics.Mark("Building initial Play screen");
            ShowPage("Play");
            StartupDiagnostics.Mark("Displaying startup transition");
            if(settings.ReduceMotion){Splash.Visibility=Visibility.Collapsed;}else{await Task.Delay(350);
            var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(280));
            fade.Completed+=(_,__)=>Splash.Visibility=Visibility.Collapsed;
            Splash.BeginAnimation(OpacityProperty,fade);}
        }catch(Exception ex){
            StartupDiagnostics.Failure("Initial page or transition",ex);
            Splash.Visibility=Visibility.Collapsed;
            PageHost.Content=Card(Stack(Text("Welcome to Vexo",24,true),Text("The Play screen could not initialize. Other pages remain accessible.",13,muted:true),Button("Open instances",()=>ShowPage("Instances"),true)));
        }
        StartupDiagnostics.Mark("Restoring account");
        AccountButton.IsEnabled=false;SetStatus("Restoring account…");
        try{account=await accounts.Restore(lifetime.Token);UpdateAccount();if(account!=null&&page=="Play")ShowPage("Play");SetStatus("Ready");}
        catch(Exception ex){StartupDiagnostics.Failure("Account restoration",ex);SetStatus("Ready — sign in to play");}
        finally{restoring=false;AccountButton.IsEnabled=true;StartupDiagnostics.Complete();}
        if(!lifetime.IsCancellationRequested)_=CheckUpdates(false);
    }
    FrameworkElement SkinPreview(bool home=false){
        try{
            var view=new SkinView{AutoRotate=settings.AutoRotate&&!settings.ReduceMotion};
            if(home)skin=view;
            _=view.LoadSkin(account);
            return view;
        }catch(Exception ex){
            StartupDiagnostics.Failure("Optional 3D preview",ex);
            var panel=Stack(Logo(),Text("Skin preview unavailable",13,muted:true));
            panel.Width=170;panel.VerticalAlignment=VerticalAlignment.Center;panel.HorizontalAlignment=HorizontalAlignment.Center;
            return panel;
        }
    }
    static Brush Brush(string s)=>(Brush)new BrushConverter().ConvertFromString(s)!;
    static TextBlock Text(string text,double size=13,bool bold=false,Thickness? margin=null,bool muted=false)=>new(){Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=margin??new Thickness(0),Foreground=Brush(muted?"#A1AAB9":"#EDF0F5")};
    static Button Button(object label,Action action,bool primary=false){var b=new Button{Content=label,HorizontalAlignment=HorizontalAlignment.Left,MinHeight=34};if(primary)b.SetResourceReference(StyleProperty,"Primary");b.Click+=(_,__)=>action();return b;}
    static StackPanel Stack(params UIElement[] elements){var s=new StackPanel();foreach(var e in elements)s.Children.Add(e);return s;}
    static WrapPanel Row(params UIElement[] elements){var s=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};foreach(var e in elements){if(e is FrameworkElement f)f.Margin=new Thickness(0,0,7,7);s.Children.Add(e);}return s;}
    static Border Card(UIElement content,Thickness? padding=null)=>new(){Background=Brush("#20242D"),BorderBrush=Brush("#353A46"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=padding??new Thickness(16),Margin=new Thickness(0,0,0,10),Child=content};
    static ScrollViewer Scroll(UIElement content)=>new(){Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    static TextBox Input(string value="",double width=220)=>new(){Text=value,Width=width,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,8)};
    static FrameworkElement Logo(){var grid=new Grid();var view=new Viewbox{Stretch=Stretch.Uniform,Child=grid};var canvas=new Canvas{Width=1204,Height=840};grid.Children.Add(canvas);void Add(string path,string color){canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Fill=Brush(color),RenderTransform=new TranslateTransform(-25,-255)});}Add("M559 259 425 387 431 407 430 427 406 441 378 450 271 457 198 470 113 533 25 618 71 608 132 606 186 613 231 627 323 676 486 792 561 861 590 900 624 1092 661 894 699 848 763 793 943 666 1024 625 1068 612 1115 606 1174 607 1228 618 1140 533 1055 470 993 458 874 450 822 426 827 387 695 260 727 367 727 379 689 412 563 411 524 375Z","#3A0313");Add("M74 596 166 571 224 563 278 564 342 575 440 673 575 830 612 884 625 924 631 900 646 870 695 805 815 670 911 575 964 565 1043 564 1105 575 1179 596 1111 544 1040 504 964 506 851 532 820 545 740 681 627 753 510 678 433 545 409 534 295 507 251 502 213 504 156 535Z M428 394 431 426 380 464 423 472 469 491 506 519 542 557 501 485Z M825 394 750 488 711 557 749 517 784 491 833 471 872 463 822 426Z","#FF7C1D");Add("M283 611 387 637 454 748 387 688Z M969 611 865 637 798 748 865 688Z","#FF4925");return view;}
    void SetStatus(string s)=>StatusText.Text=s;
    void UpdateAccount(){AccountButton.Content=account?.Name??(accounts.IsConfigured?"Microsoft sign in":"Minecraft account");AccountButton.ToolTip=accounts.IsConfigured?"Microsoft / Xbox account":"Developer authentication configuration is missing";}
    async void Run(Func<Task> action){if(busy)return;busy=true;try{SetStatus("Working…");await action();if(StatusText.Text=="Working…")SetStatus("Ready");}catch(OperationCanceledException){SetStatus("Cancelled");}catch(Exception e){SetStatus("Operation failed");MessageBox.Show(e is InvalidOperationException||e is IOException?e.Message:"The operation failed ("+e.GetType().Name+"). Check your connection or configuration.","Vexo Client",MessageBoxButton.OK,MessageBoxImage.Warning);}finally{busy=false;}}
    void ShowPage(string name){pageGeneration++;page=name;PageTitle.Text=name;foreach(var n in nav){bool active=n.Key==name;n.Value.Tag=active?"Selected":"Normal";if(n.Value.Content is StackPanel p&&p.Children[0] is System.Windows.Shapes.Path glyph){if(active)glyph.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"Accent");else glyph.Stroke=Brush("#C5CCD8");}}skin=null;PageHost.Content=name switch{"Play"=>Home(),"Instances"=>Instances(),"Content"=>ContentPage(),"Servers"=>Servers(),"Media"=>Media(),"Wardrobe"=>Wardrobe(),"Performance"=>Studio(),"News"=>News(),"Settings"=>SettingsPage(),_=>Text("Not available")};if(PageHost.Content is FrameworkElement element&&!settings.ReduceMotion){var shift=new TranslateTransform(0,7);element.RenderTransform=shift;shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(7,0,TimeSpan.FromMilliseconds(180)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});element.BeginAnimation(OpacityProperty,new DoubleAnimation(.35,1,TimeSpan.FromMilliseconds(160)));}}
    ComboBox Picker(Action? changed=null){var c=new ComboBox{ItemsSource=settings.Instances,SelectedItem=selected,MinWidth=190,MaxWidth=390,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,10)};c.SelectionChanged+=(_,__)=>{if(c.SelectedItem is not Instance next||next==selected)return;selected=next;settings.SelectedInstance=next.Id;Store.Save(settings);changed?.Invoke();};return c;}
    FrameworkElement Home(){
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(300)});
        var stage=new Grid{ClipToBounds=true,Background=StageBrush()};stage.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});stage.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});stage.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});stage.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});stage.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var top=new DockPanel{Margin=new Thickness(18,14,18,0)};var rotate=new CheckBox{Content="Auto-rotate",IsChecked=settings.AutoRotate,VerticalAlignment=VerticalAlignment.Center};rotate.Checked+=(_,__)=>{settings.AutoRotate=true;if(skin!=null)skin.AutoRotate=!settings.ReduceMotion;Store.Save(settings);};rotate.Unchecked+=(_,__)=>{settings.AutoRotate=false;if(skin!=null)skin.AutoRotate=false;Store.Save(settings);};DockPanel.SetDock(rotate,Dock.Right);top.Children.Add(rotate);top.Children.Add(Text("Drag to rotate",12,muted:true));stage.Children.Add(top);
        var name=Text(account?.Name??"Welcome to Vexo",26,true,new Thickness(0,16,0,0));name.HorizontalAlignment=HorizontalAlignment.Center;Grid.SetRow(name,1);stage.Children.Add(name);
        var preview=SkinPreview(true);preview.Margin=new Thickness(35,12,35,12);preview.MinHeight=140;Grid.SetRow(preview,2);stage.Children.Add(preview);
        var launch=Button(!accounts.IsConfigured?"Prepare for Minecraft Launcher":account==null?"Sign in with Microsoft":selected==null?"Create instance":"▶   PLAY  "+selected.Version,Play,true);launch.MinWidth=260;launch.MinHeight=56;launch.FontSize=20;
        var controls=Row(launch,settings.Instances.Count>0?Picker(()=>ShowPage("Play")):Button("Choose instance",CreateInstance),Button("+",CreateInstance));controls.HorizontalAlignment=HorizontalAlignment.Center;Grid.SetRow(controls,3);stage.Children.Add(controls);
        var quick=Row(Text("QUICK ACCESS",11,true,muted:true));foreach(var s in settings.Servers.Take(3))quick.Children.Add(Button(s,()=>Clipboard.SetText(s)));quick.Children.Add(Button("Servers",()=>ShowPage("Servers")));quick.HorizontalAlignment=HorizontalAlignment.Center;quick.Margin=new Thickness(12);Grid.SetRow(quick,4);stage.Children.Add(quick);
        var wrapper=Card(stage,new Thickness(0));wrapper.Margin=new Thickness(0,0,10,0);g.Children.Add(wrapper);
        var feed=Stack(Text("NEWS",16,true,new Thickness(0,0,0,13)),Card(Stack(Text("VEXO CLIENT",12,true),Text("Your Game. Evolved.",23,true,new Thickness(0,8,0,8)),Text("Native Windows launcher • 0.7.0",12,muted:true),Button("Release notes",()=>Open("https://github.com/MrIs0lat3d/Vexo-Client/releases")))),Card(Stack(Text("Vexo Studio",18,true),Text("HUD modules, capes, crowns and emotes",13,margin:new Thickness(0,8,0,8)),Button("In-game features",()=>ShowPage("Wardrobe")))));
        var feedScroll=Scroll(feed);Grid.SetColumn(feedScroll,1);g.Children.Add(feedScroll);_=FillNews(feed);return g;
    }
    async Task FillNews(Panel feed,int count=3){try{
        var data=await Game.Json("https://launchercontent.mojang.com/v2/javaPatchNotes.json",lifetime.Token);
        foreach(var e in data["entries"]!.AsArray().Take(count)){
            string title=e?["title"]?.ToString()??"Minecraft update";
            var p=Stack(Text(title,15,true,new Thickness(0,8,0,4)));
            string? date=e?["date"]?.ToString();if(!string.IsNullOrWhiteSpace(date))p.Children.Add(Text(date,11,muted:true));
            string? image=e?["image"]?["url"]?.ToString();
            if(image!=null&&Uri.TryCreate(new Uri("https://launchercontent.mojang.com/"),image,out var u)&&u.Scheme=="https"&&u.Host=="launchercontent.mojang.com"){
                var im=new Image{Height=count>3?160:120,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,5)};
                try{im.Source=new BitmapImage(u);p.Children.Insert(0,im);}catch{}
            }
            p.Children.Add(Button("Read news",()=>Open("https://www.minecraft.net/en-us/articles")));
            var card=Card(p,new Thickness(10));card.Margin=new Thickness(4);feed.Children.Add(card);
        }
    }catch{feed.Children.Add(Card(Text("Minecraft news is currently unavailable.",12,muted:true)));}}
    void Play(){if(restoring){SetStatus("Restoring account…");return;}if(!accounts.IsConfigured){PrepareOfficial();return;}if(account==null){Account_Click(this,new RoutedEventArgs());return;}if(selected==null){CreateInstance();return;}var i=selected;Run(async()=>{if(account.Expires<DateTimeOffset.UtcNow.AddMinutes(2))account=await accounts.Restore(lifetime.Token);if(account==null){UpdateAccount();throw new InvalidOperationException("Sign in again.");}await Game.Play(i,settings,account,accounts.ClientId,SetStatus,lifetime.Token);Store.Save(settings);});}
    void CreateInstance(){Run(async()=>{
        SetStatus("Loading Minecraft versions…");var versions=await Game.Versions();if(versions.Length==0)throw new IOException("No Minecraft versions available.");
        var name=Input("My Vexo instance",310);var version=new ComboBox{ItemsSource=versions,SelectedItem=versions[0],Margin=new Thickness(0,4,0,10)};var loader=new ComboBox{ItemsSource=new[]{"fabric","forge","vanilla","neoforge","quilt"},SelectedIndex=0,Margin=new Thickness(0,4,0,10)};var build=Input("",310);
        var dialog=new Window{Owner=this,Title="Create instance",Width=390,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brush("#20242D"),ResizeMode=ResizeMode.NoResize};
        var panel=Stack(Text("Instance name"),name,Text("Minecraft version"),version,Text("Mod loader"),loader,Text("Loader version (optional)"),build,Button("Create",()=>{if(string.IsNullOrWhiteSpace(name.Text)||name.Text.Length>60)return;var i=new Instance{Name=name.Text.Trim(),Version=(string)version.SelectedItem,Loader=(string)loader.SelectedItem,LoaderVersion=build.Text.Trim()};if(i.Loader=="fabric"&&Version.Parse(i.Version)<new Version(1,14)){MessageBox.Show(dialog,"Choose a supported Fabric version.");return;}settings.Instances.Add(i);selected=i;settings.SelectedInstance=i.Id;Store.Save(settings);dialog.DialogResult=true;},true));panel.Margin=new Thickness(23);dialog.Content=panel;if(dialog.ShowDialog()==true)ShowPage("Instances");SetStatus("Ready");});}
    FrameworkElement Instances(){
        var list=new StackPanel();var search=Input("",260);var p=Stack(Row(Text("Your instances",24,true),search,Button("+ Create instance",CreateInstance,true)),list);
        void Refresh(){list.Children.Clear();foreach(var i in settings.Instances.Where(i=>i.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase)||i.Version.Contains(search.Text,StringComparison.OrdinalIgnoreCase))){
            string? module=Store.Module(i);
            var info=Stack(Text(i.Name,17,true),Text(i.Version+"  •  "+i.Loader+"  •  "+i.Seconds/60+" min played",12,muted:true),Text(module!=null?"Vexo adapter available":"Base game / loader only",11,muted:true));
            var actions=Row(Button("Play",()=>{selected=i;settings.SelectedInstance=i.Id;Store.Save(settings);Play();},true),Button("Manage",()=>{selected=i;ShowPage("Content");}),Button("Edit",()=>EditInstance(i)),Button("Folder",()=>Folder(Store.InstanceDir(i))),Button("Remove",()=>RemoveInstance(i)));
            list.Children.Add(CompactCard(InstanceImage(i),info,actions));
        }if(list.Children.Count==0)list.Children.Add(Card(Text("No matching instances.")));}
        search.TextChanged+=(_,__)=>Refresh();Refresh();return Scroll(p);
    }
    FrameworkElement ContentPage(){
        var p=Stack(Row(Text("Modrinth",24,true),Picker(()=>ShowPage("Content"))));if(selected==null){p.Children.Add(Card(Stack(Text("Create an instance to browse content."),Button("Create instance",CreateInstance,true))));return p;}
        var i=selected;var kind=new ComboBox{ItemsSource=new[]{"mod","resourcepack","shader"},SelectedIndex=0,Width=150};var q=Input("",280);var results=new UniformGrid{Columns=2};var generation=pageGeneration;bool installedMode=false;string Kind()=>kind.SelectedItem?.ToString()??"mod";
        void Installed(){installedMode=true;results.Children.Clear();var k=Kind();foreach(var file in Directory.GetFiles(Catalog.Folder(i,k)).Where(f=>f.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".jar.disabled",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))){var n=System.IO.Path.GetFileName(file);var actions=Row();if(k=="mod")actions.Children.Add(Button(n.EndsWith(".disabled")?"Enable":"Disable",()=>Run(()=>{if(n.EndsWith(".disabled"))File.Move(file,file[..^9]);else File.Move(file,file+".disabled");Installed();return Task.CompletedTask;})));actions.Children.Add(Button("Remove",()=>Run(()=>{if(MessageBox.Show(this,"Remove "+n+" from this instance?","Remove content",MessageBoxButton.YesNo)==MessageBoxResult.Yes){var backup=System.IO.Path.Combine(Store.Root,"removed-content");Directory.CreateDirectory(backup);File.Move(file,System.IO.Path.Combine(backup,Guid.NewGuid()+"-"+n));Installed();}return Task.CompletedTask;})));results.Children.Add(CompactCard(TileIcon("M3,3 H21 V21 H3 Z M7,7 H17 M7,12 H17 M7,17 H14"),Stack(Text(n,13,true),Text(n.EndsWith(".disabled")?"Disabled":"Installed",11,muted:true)),actions));}if(results.Children.Count==0)results.Children.Add(Card(Text("No installed content.")));}
        void Search(){installedMode=false;string k=Kind();string query=q.Text;Run(async()=>{var found=await Catalog.Search(i,k,query,lifetime.Token);if(generation!=pageGeneration)return;results.Children.Clear();foreach(var item in found){var info=Stack(Text(item.Title,15,true),Text(item.Description,12,muted:true),Text(item.Downloads.ToString("N0")+" downloads",11,muted:true));var install=Button("↓ Install",()=>Run(async()=>{await Catalog.Install(i,k,item.Id,lifetime.Token);SetStatus("Installed "+item.Title);}),true);results.Children.Add(CompactCard(RemoteIcon(item.Icon,"cdn.modrinth.com"),info,install));}if(found.Count==0)results.Children.Add(Card(Text("No compatible projects.")));});}
        p.Children.Add(Row(kind,q,Button("Search",Search,true),Button("Installed",Installed),Button("Import",()=>Run(()=>{var k=Kind();var d=new OpenFileDialog{Multiselect=true,Filter=k=="mod"?"Mod (*.jar)|*.jar":"Pack (*.zip)|*.zip"};if(d.ShowDialog()==true)foreach(var file in d.FileNames)File.Copy(file,System.IO.Path.Combine(Catalog.Folder(i,k),Catalog.SafeName(System.IO.Path.GetFileName(file))),false);Installed();return Task.CompletedTask;})),Button("Folder",()=>Folder(Catalog.Folder(i,Kind())))));
        kind.SelectionChanged+=(_,__)=>{results.Children.Clear();if(installedMode)Installed();};q.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Search();};p.Children.Add(results);return Scroll(p);
    }
    FrameworkElement Servers(){
        var p=Stack(Text("Minecraft servers",24,true,new Thickness(0,0,0,8)),Text("Discover featured servers or add your own bookmarks.",13,muted:true));
        var featured=new UniformGrid{Columns=3};var bookmarks=new StackPanel();var host=Input("",280);var status=Text("Loading player counts…",12,muted:true);
        bool loading=false;
        p.Children.Add(Row(Text("Featured servers",18,true),Button("Refresh",()=>_ = LoadFeatured())));p.Children.Add(status);p.Children.Add(featured);
        p.Children.Add(Row(Text("Your bookmarks",18,true),host,Button("Add server",()=>{string address=host.Text.Trim().ToLowerInvariant();if(!System.Text.RegularExpressions.Regex.IsMatch(address,@"^[a-zA-Z0-9.-]+(:[0-9]{1,5})?$")){SetStatus("Enter a valid server address.");return;}if(!settings.Servers.Contains(address))settings.Servers.Add(address);Store.Save(settings);host.Clear();RefreshBookmarks();},true)));p.Children.Add(bookmarks);
        void RefreshBookmarks(){bookmarks.Children.Clear();foreach(var s in settings.Servers)bookmarks.Children.Add(CompactCard(TileIcon("M3 4 H21 V10 H3 Z M3 14 H21 V20 H3 Z"),Stack(Text(s,15,true),Text("Saved server",12,muted:true)),Row(Button("Copy IP",()=>Clipboard.SetText(s)),Button("Remove",()=>{settings.Servers.Remove(s);Store.Save(settings);RefreshBookmarks();}))));if(bookmarks.Children.Count==0)bookmarks.Children.Add(Text("No bookmarked servers yet.",12,muted:true));}
        async Task LoadFeatured(){if(loading)return;loading=true;try{
            status.Text="Loading live status…";
            var servers=await ServerDirectory.Load(lifetime.Token);
            featured.Children.Clear();
            foreach(var s in servers){var info=Stack(Text(s.Name,16,true),Text(s.Address,12,muted:true),Text(s.Online==null?"Status unavailable":s.Online==true?s.Players.ToString("N0")+" online":"Offline",12,true));var buttons=Row(Button("Copy IP",()=>{Clipboard.SetText(s.Address);SetStatus("Server address copied.");}),Button("+ Save",()=>{if(!settings.Servers.Contains(s.Address)){settings.Servers.Add(s.Address);Store.Save(settings);RefreshBookmarks();}}));featured.Children.Add(CompactCard(RemoteIcon("https://api.mcsrvstat.us/icon/"+s.Address,"api.mcsrvstat.us"),info,buttons));}
            status.Text="Featured selection • sorted by available player counts. Not a global ranking.";
        }catch{status.Text="Server status unavailable. Try again later.";}finally{loading=false;}}
        RefreshBookmarks();_=LoadFeatured();return Scroll(p);
    }
    FrameworkElement Media(){var p=Stack(Text("Media library",24,true),Picker(()=>ShowPage("Media")));if(selected!=null){string folder=System.IO.Path.Combine(Store.InstanceDir(selected),"screenshots");Directory.CreateDirectory(folder);p.Children.Add(Button("Open screenshots folder",()=>Folder(folder)));foreach(var file in Directory.GetFiles(folder,"*.png").Take(80)){var im=new Image{Height=130,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left};try{var b=new BitmapImage();b.BeginInit();b.UriSource=new Uri(file);b.DecodePixelWidth=400;b.CacheOption=BitmapCacheOption.OnLoad;b.EndInit();im.Source=b;p.Children.Add(Card(Row(im,Text(System.IO.Path.GetFileName(file)))));}catch{}}}p.Children.Add(Text("Native clip recording and trimming have not been ported yet.",12,muted:true));return Scroll(p);}
    FrameworkElement Wardrobe(){
        return Scroll(Stack(Text("Appearance in Minecraft",24,true),Card(Stack(Text("Cosmetics are managed in-game",18,true),Text("Open Vexo Studio from the Minecraft pause menu to equip accessories, make custom capes and play emotes. This launcher does not edit your in-game wardrobe.",13,muted:true),Row(Button("Go to Play",()=>ShowPage("Play"),true))))));
    }
    FrameworkElement Studio(){var p=Stack(Text("Performance & add-ons",24,true),Picker(()=>ShowPage("Studio")));p.Children.Add(Card(Stack(Text("In-game customization",18,true),Text("HUD layout, capes, accessories and emotes are edited inside Minecraft. The following presets only install external compatible mods.",13,muted:true))));if(selected!=null){var i=selected;foreach(var preset in new[]{("Balanced performance",new[]{"sodium","lithium","ferrite-core","entityculling"}),("Vulkan alternative",new[]{"vulkanmod"}),("Minimap",new[]{"xaeros-minimap"}),("HUD add-ons",new[]{"betterf3","appleskin"})}){p.Children.Add(Card(Stack(Text(preset.Item1,16,true),Text("Installs compatible Modrinth releases when available. Review server rules and renderer conflicts.",12,muted:true),Button("Install preset",()=>Run(async()=>{var mods=Directory.GetFiles(Catalog.Folder(i,"mod")).Select(System.IO.Path.GetFileName).ToArray();if(preset.Item1.StartsWith("Vulkan")&&mods.Any(n=>n!=null&&System.Text.RegularExpressions.Regex.IsMatch(n,@"^(sodium|iris|optifine|embeddium).*\.jar$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))||preset.Item1.StartsWith("Balanced")&&mods.Any(n=>n!=null&&n.StartsWith("vulkanmod",StringComparison.OrdinalIgnoreCase)&&n.EndsWith(".jar")))throw new InvalidOperationException("Use a separate instance for incompatible renderers.");var skipped=new List<string>();foreach(var id in preset.Item2){try{await Catalog.Install(i,"mod",id,lifetime.Token);}catch(IOException){skipped.Add(id);}}SetStatus(skipped.Count==0?"Preset installed":"Not installed: "+string.Join(", ",skipped));})))));}}return Scroll(p);}
    FrameworkElement News(){var p=Stack(Row(Text("Minecraft & Vexo news",24,true),Button("Minecraft news",()=>Open("https://www.minecraft.net/en-us/articles")),Button("Vexo releases",()=>Open("https://github.com/MrIs0lat3d/Vexo-Client/releases"))));var items=new UniformGrid{Columns=3};p.Children.Add(items);_=FillNews(items,12);return Scroll(p);}
    FrameworkElement SettingsPage(){
        var p=Stack(Text("Launcher settings",24,true,new Thickness(0,0,0,12)));
        var java=Input(settings.Java,350);var ram=Input(settings.Ram.ToString(),100);var render=Input(settings.Render.ToString(),100);var sim=Input(settings.Simulation.ToString(),100);
        var motion=new CheckBox{Content="Reduce motion",IsChecked=settings.ReduceMotion};var rotation=new CheckBox{Content="Rotate player preview automatically",IsChecked=settings.AutoRotate};
        var theme=new ComboBox{ItemsSource=new[]{"Ember","Midnight","Forest","Graphite"},SelectedItem=settings.StageTheme,Width=180};
        var accent=Input(settings.Accent,120);
        var swatches=Row(accent);foreach(var color in new[]{"#FF7C1D","#5B9BFF","#A191FF","#55DAB1","#F56383"}){var button=Button(" ",()=>accent.Text=color);button.Background=Brush(color);button.Width=34;swatches.Children.Add(button);}
        p.Children.Add(Card(Stack(Text("Appearance",17,true),SettingRow("Accent color","Change launcher action colors.",swatches),SettingRow("Play background","Choose the player stage theme.",theme),SettingRow("Animation","Control launcher motion.",Stack(motion,rotation)))));
        p.Children.Add(Card(Stack(Text("Game configuration",17,true),SettingRow("Java runtime","Auto selects the runtime where supported.",java),SettingRow("Memory (MB)","Maximum Java heap allocation.",ram),SettingRow("Render distance","Chunks visible around the player.",render),SettingRow("Simulation distance","Chunks actively simulated.",sim))));
        p.Children.Add(Card(SettingRow("Storage","Instance files and launcher settings",Button("Open data folder",()=>Folder(Store.Root)))));
        p.Children.Add(Button("Save settings",()=>{if(!int.TryParse(ram.Text,out var r)||!int.TryParse(render.Text,out var d)||!int.TryParse(sim.Text,out var s)||!System.Text.RegularExpressions.Regex.IsMatch(accent.Text,@"^#[0-9A-Fa-f]{6}$")){SetStatus("Enter valid numbers and a hex accent color.");return;}long total=GC.GetGCMemoryInfo().TotalAvailableMemoryBytes/1048576;settings.Ram=Math.Clamp(r,1024,(int)Math.Max(1024,Math.Min(32768,total*3/4)));settings.Render=Math.Clamp(d,2,32);settings.Simulation=Math.Clamp(s,2,16);settings.Java=string.IsNullOrWhiteSpace(java.Text)?"auto":java.Text.Trim();settings.Accent=accent.Text;settings.StageTheme=theme.SelectedItem?.ToString()??"Ember";settings.ReduceMotion=motion.IsChecked==true;settings.AutoRotate=rotation.IsChecked==true;Store.Save(settings);ApplyAccent();ShowPage("Settings");SetStatus("Settings saved");},true));
        return Scroll(p);
    }
    static void Folder(string path){Directory.CreateDirectory(path);Open(path);}
    static void Open(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
    void Account_Click(object sender,RoutedEventArgs e){if(restoring)return;if(!accounts.IsConfigured){ShowOfficialAccount();return;}if(account!=null){if(busy)return;if(MessageBox.Show(this,"Sign out of "+account.Name+"?","Vexo Client",MessageBoxButton.YesNo)==MessageBoxResult.Yes){accounts.SignOut();account=null;UpdateAccount();ShowPage(page);}return;}Run(async()=>{SetStatus("Waiting for Microsoft sign-in…");account=await accounts.SignIn(lifetime.Token);UpdateAccount();ShowPage(page);SetStatus("Signed in");});}
    async Task CheckUpdates(bool interactive){try{var latest=await Updater.Check(lifetime.Token);if(latest==null){if(interactive)SetStatus("Vexo is up to date");return;}UpdateButton.Content="Update "+latest.Version; if(interactive&&MessageBox.Show(this,"Download and install Vexo "+latest.Version+"?","Vexo updates",MessageBoxButton.YesNo)==MessageBoxResult.Yes){await Updater.Install(latest,SetStatus,lifetime.Token);busy=false;Close();}}catch{if(interactive)SetStatus("Updates unavailable — publish a stable release first.");}}
    void Update_Click(object sender,RoutedEventArgs e)=>Run(()=>CheckUpdates(true));
    void Minimize_Click(object sender,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
    void Maximize_Click(object sender,RoutedEventArgs e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void Close_Click(object sender,RoutedEventArgs e)=>Close();
}
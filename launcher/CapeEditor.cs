using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace Vexo;
public sealed class CapeEditor:StackPanel
{
    readonly Instance instance;readonly JsonObject config;readonly WriteableBitmap bitmap=new(64,32,96,96,PixelFormats.Bgra32,null);readonly byte[] pixels=new byte[64*32*4];readonly Stack<byte[]> undo=new();
    readonly ComboBox cape,accessory,emote;readonly TextBox hex;readonly TextBlock status=new();readonly Image image;bool erase,dirty;Point? last;
    string FileName=>Path.Combine(Store.InstanceDir(instance),"config","vexo-capes","custom.png");
    public CapeEditor(Instance i,JsonObject c){instance=i;config=c;Margin=new Thickness(14,0,0,0);
        Children.Add(new TextBlock{Text="Cape Studio",FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)});
        cape=Select("Cape",new[]{"none","ember","midnight","solar","custom"},c["cape"]?.ToString());accessory=Select("Accessory",new[]{"none","ember-crown","midnight-crown","solar-crown"},c["accessory"]?.ToString());emote=Select("Emote",new[]{"wave","cheer","dance"},c["emote"]?.ToString());
        hex=new TextBox{Text="#FF7C1D",Width=100,Margin=new Thickness(0,0,8,0)};
        image=new Image{Source=bitmap,Stretch=Stretch.Uniform,Width=384,Height=192,HorizontalAlignment=HorizontalAlignment.Left,Cursor=Cursors.Cross};RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        var background=new Border{Child=image,Background=new SolidColorBrush(Color.FromRgb(52,56,66)),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,8)};
        Children.Add(background);
        image.MouseLeftButtonDown+=(_,e)=>{Snapshot();last=null;image.CaptureMouse();Paint(e.GetPosition(image));};image.MouseMove+=(_,e)=>{if(image.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)Paint(e.GetPosition(image));};image.MouseLeftButtonUp+=(_,__)=>{last=null;image.ReleaseMouseCapture();};
        var tools=new WrapPanel();tools.Children.Add(hex);Add(tools,"Pencil",()=>erase=false);Add(tools,"Erase",()=>erase=true);Add(tools,"Undo",()=>{if(undo.Count>0){undo.Pop().CopyTo(pixels,0);Changed();}});Add(tools,"Fill",()=>{Snapshot();var color=SelectedColor();for(int y=0;y<32;y++)for(int x=0;x<64;x++)Pixel(x,y,color);Changed();});Add(tools,"Clear",()=>{Snapshot();Array.Clear(pixels);Changed();});Add(tools,"Import PNG",Import);Children.Add(tools);
        var save=new Button{Content="Save and equip",Margin=new Thickness(0,12,0,5)};save.SetResourceReference(StyleProperty,"Primary");save.Click+=(_,__)=>Save();Children.Add(save);Children.Add(status);
        if(File.Exists(FileName))try{Read(FileName);}catch{status.Text="Stored cape could not be read.";}else{for(int y=0;y<17;y++)for(int x=0;x<22;x++)Pixel(x,y,Color.FromRgb(65,10,32));}
        Refresh();dirty=false;
    }
    ComboBox Select(string title,string[] values,string? value){Children.Add(new TextBlock{Text=title,Margin=new Thickness(0,4,0,3)});var c=new ComboBox{ItemsSource=values,SelectedItem=values.Contains(value)?value:values[0],Margin=new Thickness(0,0,0,5)};Children.Add(c);return c;}
    void Add(Panel p,string label,Action action){var b=new Button{Content=label,Margin=new Thickness(0,0,5,5)};b.Click+=(_,__)=>{try{action();}catch(Exception e){status.Text=e.Message;}};p.Children.Add(b);}
    void Snapshot(){if(undo.Count>=25)undo.Clear();undo.Push((byte[])pixels.Clone());}
    Color SelectedColor(){try{return (Color)ColorConverter.ConvertFromString(hex.Text);}catch{throw new InvalidOperationException("Enter a valid hex color, e.g. #FF7C1D.");}}
    void Pixel(int x,int y,Color c){if(x<0||x>=64||y<0||y>=32)return;int n=(y*64+x)*4;pixels[n]=c.B;pixels[n+1]=c.G;pixels[n+2]=c.R;pixels[n+3]=c.A;}
    void Paint(Point p){int x=(int)(p.X*64/image.ActualWidth),y=(int)(p.Y*32/image.ActualHeight);if(x<0||x>=64||y<0||y>=32){last=null;return;}Color c;try{c=erase?Colors.Transparent:SelectedColor();}catch(Exception e){status.Text=e.Message;return;}var a=last??new Point(x,y);int n=Math.Max(1,Math.Max(Math.Abs(x-(int)a.X),Math.Abs(y-(int)a.Y)));for(int j=0;j<=n;j++)Pixel((int)Math.Round(a.X+(x-a.X)*j/n),(int)Math.Round(a.Y+(y-a.Y)*j/n),c);last=new Point(x,y);Changed();}
    void Refresh()=>bitmap.WritePixels(new Int32Rect(0,0,64,32),pixels,64*4,0);
    void Changed(){dirty=true;cape.SelectedItem="custom";Refresh();}
    void Read(string file){if(new FileInfo(file).Length>2_000_000)throw new IOException("PNG is too large.");using var stream=File.OpenRead(file);var d=new PngBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);var b=d.Frames[0];if(b.PixelWidth!=64||b.PixelHeight!=32)throw new IOException("Use a 64 × 32 PNG.");var converted=new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);converted.CopyPixels(pixels,64*4,0);}
    void Import(){var d=new OpenFileDialog{Filter="PNG image (*.png)|*.png"};if(d.ShowDialog()!=true)return;Snapshot();Read(d.FileName);Changed();}
    void Save(){try{string choice=(string)cape.SelectedItem;if(choice=="custom"&&(dirty||!File.Exists(FileName))){Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);string tmp=FileName+".tmp";var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(tmp))e.Save(stream);File.Move(tmp,FileName,true);}config["cape"]=choice;config["accessory"]=(string)accessory.SelectedItem;config["emote"]=(string)emote.SelectedItem;Store.SaveConfig(instance,config);dirty=false;status.Text="Saved. Apply on next Minecraft launch.";}catch{status.Text="Could not save cape or cosmetics.";}}
}
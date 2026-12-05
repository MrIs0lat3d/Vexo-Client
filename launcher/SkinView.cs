using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
namespace Vexo;
public sealed class SkinView:Viewport3D
{
    readonly AxisAngleRotation3D yaw=new(new Vector3D(0,1,0),-25);
    readonly Model3DGroup model=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    Point? drag;
    public bool AutoRotate=true;
    public SkinView(){
        ClipToBounds=true;Camera=new PerspectiveCamera(new Point3D(0,2.1,57),new Vector3D(0,-2.1,-57),new Vector3D(0,1,0),40);
        var scene=new Model3DGroup();scene.Children.Add(new AmbientLight(Color.FromRgb(155,155,155)));scene.Children.Add(new DirectionalLight(Colors.White,new Vector3D(-1,-1,-2)));
        scene.Children.Add(model);model.Transform=new RotateTransform3D(yaw);
        Children.Add(new ModelVisual3D{Content=scene});
        MouseLeftButtonDown+=(_,e)=>{drag=e.GetPosition(this);CaptureMouse();};MouseMove+=(_,e)=>{if(drag is Point p){var q=e.GetPosition(this);yaw.Angle+=(q.X-p.X)*.6;drag=q;}};MouseLeftButtonUp+=(_,__)=>{drag=null;ReleaseMouseCapture();};LostMouseCapture+=(_,__)=>drag=null;
        timer.Tick+=(_,__)=>{if(AutoRotate&&drag==null)yaw.Angle=(yaw.Angle+.55)%360;};
        Loaded+=(_,__)=>timer.Start();Unloaded+=(_,__)=>timer.Stop();DefaultModel();
    }
    public async Task LoadSkin(GameAccount? account){
        if(account?.Skin==null)return;
        try{
            var u=new Uri(account.Skin.Replace("http://","https://"));if(u.Host!="textures.minecraft.net"||u.Scheme!="https")return;
            var bytes=await Game.Http.GetByteArrayAsync(u);if(bytes.Length>1_000_000)return;
            using var stream=new MemoryStream(bytes);var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=stream;bmp.EndInit();
            if(bmp.PixelWidth!=64||(bmp.PixelHeight!=64&&bmp.PixelHeight!=32))return;
            Build(bmp,account.Slim);
        }catch(Exception ex){StartupDiagnostics.Failure("Loading skin texture",ex);try{DefaultModel();}catch(Exception fallback){StartupDiagnostics.Failure("Fallback skin model",fallback);}}
    }
    void DefaultModel(){
        var pixels=new byte[64*64*4];for(int y=0;y<64;y++)for(int x=0;x<64;x++){int k=(y*64+x)*4;pixels[k]=44;pixels[k+1]=(byte)(105+(x+y)%3*8);pixels[k+2]=185;pixels[k+3]=255;}
        // Neutral preview until the authenticated skin is available.
        var bmp=BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,pixels,64*4);Build(bmp,false,false);
    }
    void Build(BitmapSource texture,bool slim,bool overlay=true){
        model.Children.Clear();int arm=slim?3:4;bool legacy=texture.PixelHeight==32;
        Cube(texture,-4,8,-4,8,8,8,0,0,false);
        Cube(texture,-4,-4,-2,8,12,4,16,16,false);
        Cube(texture,-4-arm,-4,-2,arm,12,4,40,16,false);
        Cube(texture,4,-4,-2,arm,12,4,legacy?40:32,legacy?16:48,false);
        Cube(texture,-4,-16,-2,4,12,4,0,16,false);Cube(texture,0,-16,-2,4,12,4,legacy?0:16,legacy?16:48,false);
        if(overlay){Cube(texture,-4,8,-4,8,8,8,32,0,true);if(!legacy){Cube(texture,-4,-4,-2,8,12,4,16,32,true);Cube(texture,-4-arm,-4,-2,arm,12,4,40,32,true);Cube(texture,4,-4,-2,arm,12,4,48,48,true);Cube(texture,-4,-16,-2,4,12,4,0,32,true);Cube(texture,0,-16,-2,4,12,4,0,48,true);}}
    }
    void Cube(BitmapSource tex,double x,double y,double z,int w,int h,int d,int u,int v,bool outer){
        double e=outer ? .23 : 0;double l=x-e,r=x+w+e,b=y-e,t=y+h+e,n=z-e,f=z+d+e;
        Point3D P(double a,double b,double c)=>new(a,b,c);
        Face(tex,u+d,v+d,w,h,P(l,t,f),P(r,t,f),P(r,b,f),P(l,b,f));
        Face(tex,u+d+w+d,v+d,w,h,P(r,t,n),P(l,t,n),P(l,b,n),P(r,b,n));
        Face(tex,u,v+d,d,h,P(l,t,n),P(l,t,f),P(l,b,f),P(l,b,n));
        Face(tex,u+d+w,v+d,d,h,P(r,t,f),P(r,t,n),P(r,b,n),P(r,b,f));
        Face(tex,u+d,v,w,d,P(l,t,n),P(r,t,n),P(r,t,f),P(l,t,f));
        Face(tex,u+d+w,v,w,d,P(l,b,f),P(r,b,f),P(r,b,n),P(l,b,n));
    }
    void Face(BitmapSource texture,int u,int v,int w,int h,params Point3D[] p){
        if(u+w>texture.PixelWidth||v+h>texture.PixelHeight)return;
        var crop=new CroppedBitmap(texture,new Int32Rect(u,v,w,h));
        // Upscale nearest-neighbour before WPF's 3D sampling.
        var scaled=new TransformedBitmap(crop,new ScaleTransform(8,8));var brush=new ImageBrush(scaled);RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.NearestNeighbor);
        var mesh=new MeshGeometry3D{Positions=new Point3DCollection(p),TextureCoordinates=new PointCollection{new(0,0),new(1,0),new(1,1),new(0,1)},TriangleIndices=new Int32Collection{0,2,1,0,3,2}};
        var material=new DiffuseMaterial(brush);model.Children.Add(new GeometryModel3D(mesh,material){BackMaterial=material});
    }
}
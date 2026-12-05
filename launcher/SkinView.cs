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
    readonly AxisAngleRotation3D yaw=new(new Vector3D(0,1,0),-18);
    readonly Model3DGroup model=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    Point? drag;
    public bool AutoRotate=true;
    public SkinView(){
        ClipToBounds=true;var camera=new OrthographicCamera(new Point3D(0,2,70),new Vector3D(0,-2,-70),new Vector3D(0,1,0),42);Camera=camera;
        SizeChanged+=(_,__)=>camera.Width=44*Math.Max(1,ActualWidth/Math.Max(1,ActualHeight));
        var scene=new Model3DGroup();scene.Children.Add(new AmbientLight(Color.FromRgb(185,185,185)));scene.Children.Add(new DirectionalLight(Color.FromRgb(100,100,100),new Vector3D(-1,-1,-2)));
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
        var pixels=new byte[64*64*4];
        void Paint(int x,int y,int w,int h,byte r,byte g,byte b){for(int iy=y;iy<y+h;iy++)for(int ix=x;ix<x+w;ix++){int n=(iy*64+ix)*4;pixels[n]=b;pixels[n+1]=g;pixels[n+2]=r;pixels[n+3]=255;}}
        // Original Vexo guest skin: dark hoodie, orange trim, distinct face and hair.
        Paint(0,0,32,16,197,150,115);
        Paint(8,0,16,8,50,33,30);
        foreach(int x in new[]{0,8,16,24})Paint(x,8,8,2,50,33,30);
        Paint(0,10,2,4,50,33,30);Paint(22,10,2,4,50,33,30);Paint(24,10,8,6,50,33,30);
        Paint(8,10,1,2,65,41,33);Paint(15,10,1,2,65,41,33);
        Paint(9,11,2,1,242,242,237);Paint(13,11,2,1,242,242,237);
        Paint(10,11,1,1,88,66,42);Paint(13,11,1,1,88,66,42);
        Paint(11,13,2,1,168,104,75);Paint(10,14,4,1,137,78,61);
        Paint(16,16,24,16,42,45,57);Paint(20,20,8,1,237,119,38);Paint(23,21,2,4,237,119,38);Paint(20,28,8,1,62,68,84);
        Paint(40,16,16,16,42,45,57);Paint(32,48,16,16,42,45,57);
        Paint(40,26,16,2,237,119,38);Paint(32,58,16,2,237,119,38);
        Paint(40,28,16,4,197,150,115);Paint(32,60,16,4,197,150,115);
        Paint(0,16,16,16,51,58,76);Paint(16,48,16,16,51,58,76);
        Paint(0,28,16,4,30,32,40);Paint(16,60,16,4,30,32,40);
        Paint(0,29,16,1,237,119,38);Paint(16,61,16,1,237,119,38);
        var bmp=BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,pixels,64*4);Build(bmp,false,false);
    }
    void Build(BitmapSource texture,bool slim,bool overlay=true){
        model.Children.Clear();int arm=slim?3:4;bool legacy=texture.PixelHeight==32;
        Cube(texture,-4,8,-4,8,8,8,0,0,false);
        Cube(texture,-4,-4,-2,8,12,4,16,16,false);
        Cube(texture,-4-arm-.12,-4,-2,arm,12,4,40,16,false);
        Cube(texture,4.12,-4,-2,arm,12,4,legacy?40:32,legacy?16:48,false);
        Cube(texture,-4.06,-16,-2,4,12,4,0,16,false);Cube(texture,.06,-16,-2,4,12,4,legacy?0:16,legacy?16:48,false);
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
        // Explicit nearest-neighbor enlargement; WPF's TransformedBitmap interpolation
        // does not preserve the original Minecraft pixel edges.
        var converted=new FormatConvertedBitmap(crop,PixelFormats.Bgra32,null,0);
        byte[] source=new byte[w*h*4];converted.CopyPixels(source,w*4,0);
        if(!Enumerable.Range(0,w*h).Any(i=>source[i*4+3]!=0))return;
        const int zoom=16;int sw=w*zoom,sh=h*zoom;byte[] pixels=new byte[sw*sh*4];
        for(int y=0;y<sh;y++)for(int x=0;x<sw;x++){int from=((y/zoom)*w+x/zoom)*4,to=(y*sw+x)*4;Buffer.BlockCopy(source,from,pixels,to,4);}
        var scaled=BitmapSource.Create(sw,sh,96,96,PixelFormats.Bgra32,null,pixels,sw*4);scaled.Freeze();
        var brush=new ImageBrush(scaled){Stretch=Stretch.Fill,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Center};RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.NearestNeighbor);
        var mesh=new MeshGeometry3D{Positions=new Point3DCollection(p),TextureCoordinates=new PointCollection{new(0,0),new(1,0),new(1,1),new(0,1)},TriangleIndices=new Int32Collection{0,2,1,0,3,2}};
        var material=new DiffuseMaterial(brush);model.Children.Add(new GeometryModel3D(mesh,material){BackMaterial=material});
    }
}
package dev.vexo;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.client.gui.widget.TextFieldWidget;
import net.minecraft.text.Text;
import java.awt.image.BufferedImage;
import java.nio.file.*;
import java.util.*;
import net.minecraft.util.Util;

public final class CapeBuilderScreen extends Screen {
    private final Screen parent;
    private BufferedImage image=new BufferedImage(64,32,BufferedImage.TYPE_INT_ARGB);
    private final Deque<int[]> undo=new ArrayDeque<>();
    private int color=0xFFFF7C1D,scale,gx,gy;
    private int previousX=-1,previousY=-1;
    private boolean fill=false;
    private String message="Draw or drop a 64 x 32 PNG here";
    private TextFieldWidget hex;
    public CapeBuilderScreen(Screen parent){
        super(Text.literal("Vexo Cape Studio"));this.parent=parent;
        try{image=CapeTextures.read(CapeTextures.DIR.resolve("custom.png"));}catch(Exception e){reset();}
    }
    private void reset(){for(int y=0;y<32;y++)for(int x=0;x<64;x++)image.setRGB(x,y,0);for(int y=0;y<17;y++)for(int x=0;x<22;x++)image.setRGB(x,y,0xFF410A20);}
    private void backup(){if(undo.size()>=24)undo.removeFirst();undo.addLast(image.getRGB(0,0,64,32,null,0,64));}
    private ButtonWidget button(String t,int x,int y,int w,Runnable r){return addDrawableChild(ButtonWidget.builder(Text.literal(t),b->r.run()).dimensions(x,y,w,20).build());}
    @Override protected void init(){
        scale=Math.max(1,Math.min(5,Math.min((width-20)/64,(height-112)/32)));
        gx=(width-64*scale)/2;gy=28;
        int y=gy+32*scale+7;
        int bw=Math.min(62,(width-12)/5);int x=(width-bw*5)/2;
        button("Undo",x,y,bw,()->{if(!undo.isEmpty())image.setRGB(0,0,64,32,undo.removeLast(),0,64);});
        button("Clear",x+bw,y,bw,()->{backup();reset();});
        button("Fill",x+bw*2,y,bw,()->{fill=!fill;message=fill?"Fill tool active":"Pencil tool active";});
        button("Save",x+bw*3,y,bw,()->{try{CapeTextures.save(image);message="Saved and equipped!";}catch(Exception e){message="Could not save cape";}});
        button("Back",x+bw*4,y,bw,this::close);
        hex=new TextFieldWidget(textRenderer,x,y+24,Math.min(85,bw*2-4),20,Text.literal("Hex color"));hex.setMaxLength(7);hex.setText("#FF7C1D");addDrawableChild(hex);
        button("Color",x+bw*2,y+24,bw,()->{try{String t=hex.getText().replace("#","");if(t.length()!=6)throw new IllegalArgumentException();color=0xff000000|Integer.parseInt(t,16);message="Color selected";}catch(Exception e){message="Enter a 6-digit hex color";}});
        button("Folder",x+bw*3,y+24,bw*2,()->{try{Files.createDirectories(CapeTextures.DIR);Util.getOperatingSystem().open(CapeTextures.DIR);}catch(Exception e){message="Could not open folder";}});
    }
    @Override public void renderBackground(DrawContext c,int mx,int my,float delta){}
    @Override public void render(DrawContext c,int mx,int my,float delta){
        c.fill(0,0,width,height,0xFF151218);
        c.drawCenteredTextWithShadow(textRenderer,"VEXO / CAPE STUDIO",width/2,8,0xFFFF7C1D);
        for(int y=0;y<32;y++)for(int x=0;x<64;x++){int a=gx+x*scale,b=gy+y*scale,p=image.getRGB(x,y);c.fill(a,b,a+scale,b+scale,((x+y)%2==0?0xFF423941:0xFF302A32));if((p>>>24)!=0)c.fill(a,b,a+scale,b+scale,p);}
        // Standard cape UV: rear and front 10 x 16 panels, plus narrow edges.
        for(int x:new int[]{0,1,11,12,22})c.fill(gx+x*scale,gy,gx+x*scale+1,gy+17*scale,0x70FFFFFF);
        c.fill(gx,gy+scale,gx+22*scale,gy+scale+1,0x70FFFFFF);
        c.fill(gx,gy+17*scale,gx+22*scale,gy+17*scale+1,0x70FFFFFF);
        super.render(c,mx,my,delta);
        int sy=gy+32*scale+51;
        c.fill(8,sy,19,sy+10,color);
        c.drawTextWithShadow(textRenderer,message,24,sy,0xFFE7DDE6);
        if(sy+15<height)c.drawTextWithShadow(textRenderer,"Left: paint | Right: erase | Drop PNG to import",8,sy+13,0xFFB8ABB8);
    }
    private boolean inside(double x,double y){return x>=gx&&y>=gy&&x<gx+64*scale&&y<gy+32*scale;}
    private void flood(int x,int y,int replacement){int old=image.getRGB(x,y);if(old==replacement)return;ArrayDeque<Integer> q=new ArrayDeque<>();q.add(y*64+x);image.setRGB(x,y,replacement);while(!q.isEmpty()){int i=q.removeFirst(),px=i%64,py=i/64;for(int[] d:new int[][]{{1,0},{-1,0},{0,1},{0,-1}}){int nx=px+d[0],ny=py+d[1];if(nx>=0&&nx<64&&ny>=0&&ny<32&&image.getRGB(nx,ny)==old){image.setRGB(nx,ny,replacement);q.add(ny*64+nx);}}}}
    private void paint(double x,double y,int b){int nx=(int)((x-gx)/scale),ny=(int)((y-gy)/scale),p=b==1?0:color;if(fill){flood(nx,ny,p);return;}int sx=previousX<0?nx:previousX,sy=previousY<0?ny:previousY,n=Math.max(Math.abs(nx-sx),Math.abs(ny-sy));for(int i=0;i<=n;i++){double t=n==0?0:(double)i/n;image.setRGB((int)Math.round(sx+(nx-sx)*t),(int)Math.round(sy+(ny-sy)*t),p);}previousX=nx;previousY=ny;}
    @Override public boolean mouseClicked(double x,double y,int b){if(super.mouseClicked(x,y,b))return true;if(inside(x,y)&&(b==0||b==1)){backup();previousX=previousY=-1;paint(x,y,b);return true;}return false;}
    @Override public boolean mouseDragged(double x,double y,int b,double dx,double dy){if(inside(x,y)&&(b==0||b==1)){if(!fill)paint(x,y,b);return true;}previousX=previousY=-1;return super.mouseDragged(x,y,b,dx,dy);}
    @Override public boolean mouseReleased(double x,double y,int b){previousX=previousY=-1;return super.mouseReleased(x,y,b);}
    @Override public void filesDragged(List<Path> files){if(files.size()!=1){message="Drop one PNG at a time";return;}try{BufferedImage imported=CapeTextures.read(files.get(0));backup();image=imported;message="Imported. Save to equip.";}catch(Exception e){message="Invalid cape: use a 64 x 32 PNG";}}
    @Override public void close(){if(client!=null)client.setScreen(parent);}
    @Override public boolean shouldPause(){return false;}
}
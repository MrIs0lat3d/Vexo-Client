package dev.vexo;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;

public final class VexoScreen extends Screen {
    private final Screen parent;
    private String dragging=null;
    private int offsetX,offsetY;
    private boolean layout=false;
    public VexoScreen(Screen parent){super(Text.literal("Vexo Studio"));this.parent=parent;}
    private ButtonWidget button(String t,int x,int y,int w,Runnable r){return addDrawableChild(ButtonWidget.builder(Text.literal(t),b->r.run()).dimensions(x,y,w,20).build());}
    @Override protected void init(){
        int cx=width/2-110;
        if(layout){button("Done editing",width-110,5,104,()->{layout=false;clearAndInit();});return;}
        for(int i=0;i<VexoConfig.IDS.length;i++){
            String id=VexoConfig.IDS[i];
            button(id+": "+(VexoClient.config.widgets.get(id).enabled?"ON":"OFF"),cx+(i%2)*112,64+(i/2)*24,108,()->{var w=VexoClient.config.widgets.get(id);w.enabled=!w.enabled;clearAndInit();});
        }
        button("Edit HUD layout",cx,140,220,()->{layout=true;clearAndInit();});
        button("Cape: "+VexoClient.config.cape,cx,164,108,()->{String[] a={"none","ember","midnight","solar","custom"};int n=java.util.Arrays.asList(a).indexOf(VexoClient.config.cape);VexoClient.config.cape=a[(n+1)%a.length];clearAndInit();});
        button("Accent color",cx+112,164,108,()->{int[] a={0xFFFF7C1D,0xFFFF4960,0xFFA191FF,0xFF55DAB1};int n=0;while(n<a.length&&a[n]!=VexoClient.config.accent)n++;VexoClient.config.accent=a[(n+1)%a.length];});
        button("Compact: "+(VexoClient.config.compact?"ON":"OFF"),cx,188,108,()->{VexoClient.config.compact=!VexoClient.config.compact;clearAndInit();});
        button("Reset HUD",cx+112,188,108,()->{for(int i=0;i<VexoConfig.IDS.length;i++)VexoClient.config.widgets.put(VexoConfig.IDS[i],new VexoConfig.Widget(8,8+24*i));clearAndInit();});
        button("Cape builder / Import",cx,212,220,()->{VexoClient.config.save();client.setScreen(new CapeBuilderScreen(this));});
        button("Save & close",cx,236,220,this::close);
    }
    @Override public void renderBackground(DrawContext ctx,int mx,int my,float delta){}
    @Override public void render(DrawContext ctx,int mx,int my,float delta){
        if(layout){ctx.fill(0,0,width,height,0xB0100C14);VexoClient.drawHud(ctx,true);ctx.drawCenteredTextWithShadow(textRenderer,"Drag widgets to reposition",width/2,10,0xFFFFFFFF);}
        else{ctx.fill(0,0,width,height,0xC0110C14);int cx=width/2;ctx.fill(cx-124,20,cx+124,263,0xFA221820);ctx.fill(cx-124,20,cx+124,22,VexoClient.config.accent);ctx.drawCenteredTextWithShadow(textRenderer,"V E X O   S T U D I O",cx,31,VexoClient.config.accent);ctx.drawCenteredTextWithShadow(textRenderer,"Your Game. Evolved.",cx,46,0xFFE7DDE6);}
        super.render(ctx,mx,my,delta);
    }
    @Override public boolean mouseClicked(double x,double y,int button){
        if(super.mouseClicked(x,y,button))return true;
        if(layout&&button==0){for(String id:VexoConfig.IDS){var w=VexoClient.config.widgets.get(id);int px=VexoClient.clamp(w.x,width-VexoClient.width(id,true)),py=VexoClient.clamp(w.y,height-VexoClient.height());if(w.enabled&&x>=px&&x<px+VexoClient.width(id,true)&&y>=py&&y<py+VexoClient.height()){dragging=id;offsetX=(int)x-px;offsetY=(int)y-py;return true;}}}
        return false;
    }
    @Override public boolean mouseDragged(double x,double y,int b,double dx,double dy){
        if(layout&&dragging!=null&&b==0){var w=VexoClient.config.widgets.get(dragging);w.x=VexoClient.clamp((int)x-offsetX,width-VexoClient.width(dragging,true));w.y=VexoClient.clamp((int)y-offsetY,height-VexoClient.height());return true;}return super.mouseDragged(x,y,b,dx,dy);
    }
    @Override public boolean mouseReleased(double x,double y,int b){dragging=null;return super.mouseReleased(x,y,b);}
    @Override public void close(){VexoClient.config.save();if(client!=null)client.setScreen(parent);}
    @Override public boolean shouldPause(){return false;}
}
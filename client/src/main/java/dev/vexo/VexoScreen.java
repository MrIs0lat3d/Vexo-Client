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
    private boolean cosmetics=false;
    public VexoScreen(Screen parent){super(Text.literal("Vexo Studio"));this.parent=parent;}
    private ButtonWidget button(String t,int x,int y,int w,Runnable r){return addDrawableChild(new VexoButton(x,y,w,20,Text.literal(t),b->r.run()));}
    @Override protected void init(){
        int cx=width/2-110;
        if(cosmetics&&!layout){
            button("Modules",cx,55,108,()->{cosmetics=false;clearAndInit();});
            button("Cosmetics",cx+112,55,108,()->{});
            button("Cape: "+VexoClient.config.cape,cx,94,220,()->{String[] a={"none","ember","midnight","solar","custom"};int n=java.util.Arrays.asList(a).indexOf(VexoClient.config.cape);VexoClient.config.cape=a[(n+1)%a.length];clearAndInit();});
            button("Cape builder / Import",cx,120,220,()->{VexoClient.config.save();client.setScreen(new CapeBuilderScreen(this));});
            button("Crown: "+VexoClient.config.accessory.replace("-crown",""),cx,146,220,()->{String[] a={"none","ember-crown","midnight-crown","solar-crown"};int n=java.util.Arrays.asList(a).indexOf(VexoClient.config.accessory);VexoClient.config.accessory=a[(n+1)%a.length];clearAndInit();});
            button("Emote: "+VexoClient.config.emote,cx,171,108,()->{String[] a={"wave","cheer","dance"};int n=java.util.Arrays.asList(a).indexOf(VexoClient.config.emote);VexoClient.config.emote=a[(n+1)%a.length];clearAndInit();});
            button("Play emote",cx+112,171,108,()->{if(client.player!=null){VexoClient.config.save();client.setScreen(null);Emotes.play(VexoClient.config.emote);}});
            button("Save & close",cx,198,220,this::close);return;
        }
        if(layout){button("Done editing",width-110,5,104,()->{layout=false;clearAndInit();});return;}
        button("Modules",cx,55,108,()->{});
        button("Cosmetics",cx+112,55,108,()->{cosmetics=true;clearAndInit();});
        for(int i=0;i<VexoConfig.IDS.length;i++){
            String id=VexoConfig.IDS[i];
            button(id+": "+(VexoClient.config.widgets.get(id).enabled?"ON":"OFF"),cx+(i%2)*112,82+(i/2)*21,108,()->{var w=VexoClient.config.widgets.get(id);w.enabled=!w.enabled;clearAndInit();});
        }
        button("Edit HUD layout",cx,189,220,()->{layout=true;clearAndInit();});
        button("Accent color",cx,211,108,()->{int[] a={0xFFFF7C1D,0xFFFF4960,0xFFA191FF,0xFF55DAB1};int n=0;while(n<a.length&&a[n]!=VexoClient.config.accent)n++;VexoClient.config.accent=a[(n+1)%a.length];});
        button("Compact: "+(VexoClient.config.compact?"ON":"OFF"),cx+112,211,108,()->{VexoClient.config.compact=!VexoClient.config.compact;clearAndInit();});
        button("Reset HUD",cx,233,108,()->{for(int i=0;i<VexoConfig.IDS.length;i++){var w=new VexoConfig.Widget(8,8+24*i);if(i>=6)w.enabled=false;VexoClient.config.widgets.put(VexoConfig.IDS[i],w);}clearAndInit();});
        button("Save & close",cx+112,233,108,this::close);
    }
    @Override public void renderBackground(DrawContext ctx,int mx,int my,float delta){}
    @Override public void render(DrawContext ctx,int mx,int my,float delta){
        if(layout){ctx.fill(0,0,width,height,0xB0100C14);VexoClient.drawHud(ctx,true);ctx.drawCenteredTextWithShadow(textRenderer,"Drag widgets to reposition",width/2,10,0xFFFFFFFF);}
        else{ctx.fill(0,0,width,height,0xC0110C14);int cx=width/2;ctx.fill(cx-124,20,cx+124,260,0xFA221820);ctx.fill(cx-124,20,cx+124,22,VexoClient.config.accent);ctx.drawCenteredTextWithShadow(textRenderer,"V E X O   S T U D I O",cx,31,VexoClient.config.accent);ctx.drawCenteredTextWithShadow(textRenderer,"Your Game. Evolved.",cx,43,0xFFE7DDE6);}
        super.render(ctx,mx,my,delta);
    }
    @Override public boolean mouseClicked(double x,double y,int button){
        if(super.mouseClicked(x,y,button))return true;
        if(layout&&button==0){for(String id:VexoConfig.IDS){var w=VexoClient.config.widgets.get(id);int px=VexoClient.clamp(w.x,width-VexoClient.width(id,true)),py=VexoClient.clamp(w.y,height-VexoClient.height(id));if(w.enabled&&x>=px&&x<px+VexoClient.width(id,true)&&y>=py&&y<py+VexoClient.height(id)){dragging=id;offsetX=(int)x-px;offsetY=(int)y-py;return true;}}}
        return false;
    }
    @Override public boolean mouseDragged(double x,double y,int b,double dx,double dy){
        if(layout&&dragging!=null&&b==0){var w=VexoClient.config.widgets.get(dragging);w.x=VexoClient.clamp((int)x-offsetX,width-VexoClient.width(dragging,true));w.y=VexoClient.clamp((int)y-offsetY,height-VexoClient.height(dragging));return true;}return super.mouseDragged(x,y,b,dx,dy);
    }
    @Override public boolean mouseReleased(double x,double y,int b){dragging=null;return super.mouseReleased(x,y,b);}
    @Override public void close(){VexoClient.config.save();if(client!=null)client.setScreen(parent);}
    @Override public boolean shouldPause(){return false;}
}
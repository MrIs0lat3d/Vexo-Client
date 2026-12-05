package dev.vexo.legacy;

import com.google.gson.*;
import net.fabricmc.api.ClientModInitializer;
import net.fabricmc.fabric.api.client.event.lifecycle.v1.ClientTickEvents;
import net.fabricmc.fabric.api.client.rendering.v1.HudRenderCallback;
import net.fabricmc.fabric.api.client.screen.v1.ScreenEvents;
import net.fabricmc.fabric.api.client.screen.v1.Screens;
import net.fabricmc.loader.api.FabricLoader;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.*;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;
import java.nio.file.*;
import java.util.*;

public final class LegacyHud implements ClientModInitializer {
    static final String[] IDS={"FPS","Coordinates","Ping","Session","Brand","Armor","Held item","Cooldown"};
    static final Path FILE=FabricLoader.getInstance().getConfigDir().resolve("vexo.json");
    static final Gson GSON=new GsonBuilder().setPrettyPrinting().create();
    static JsonObject root=new JsonObject(),widgets=new JsonObject();
    static long joined;
    static Object world;
    static final int ACCENT=0xFFFF7C1D;
    static int intValue(JsonObject obj,String key,int fallback){try{return obj.get(key).getAsInt();}catch(Exception e){return fallback;}}
    static boolean enabled(String id){try{return widget(id).get("enabled").getAsBoolean();}catch(Exception e){return false;}}
    static JsonObject widget(String id){
        if(!widgets.has(id)||!widgets.get(id).isJsonObject()){
            int i=Arrays.asList(IDS).indexOf(id);JsonObject w=new JsonObject();w.addProperty("enabled",i<5);w.addProperty("x",8);w.addProperty("y",8+i*22);widgets.add(id,w);
        }
        return widgets.getAsJsonObject(id);
    }
    static void load(){try{if(Files.exists(FILE))root=JsonParser.parseString(Files.readString(FILE)).getAsJsonObject();}catch(Exception ignored){root=new JsonObject();}
        if(root.has("widgets")&&root.get("widgets").isJsonObject())widgets=root.getAsJsonObject("widgets");else root.add("widgets",widgets);for(String id:IDS)widget(id);}
    static void save(){try{Files.createDirectories(FILE.getParent());Path tmp=FILE.resolveSibling("vexo-legacy.tmp");Files.writeString(tmp,GSON.toJson(root));Files.move(tmp,FILE,StandardCopyOption.REPLACE_EXISTING);}catch(Exception e){System.err.println("[Vexo] Could not save HUD configuration");}}
    public void onInitializeClient(){
        load();
        ClientTickEvents.END_CLIENT_TICK.register(c->{if(world!=c.world){world=c.world;joined=System.currentTimeMillis();}});
        HudRenderCallback.EVENT.register((ctx,tick)->{var c=MinecraftClient.getInstance();if(c.player!=null&&!c.options.hudHidden&&!(c.currentScreen instanceof Studio))draw(ctx);});
        ScreenEvents.AFTER_INIT.register((c,screen,w,h)->{if(screen instanceof TitleScreen||screen instanceof GameMenuScreen)Screens.getButtons(screen).add(ButtonWidget.builder(Text.literal("Vexo Studio"),b->c.setScreen(new Studio(screen))).dimensions(8,8,105,20).build());});
    }
    static String value(String id){
        var c=MinecraftClient.getInstance();var p=c.player;
        if(p==null)return switch(id){case "FPS"->"FPS 144";case "Coordinates"->"XYZ 120 / 64 / -80";case "Ping"->"Ping 25 ms";case "Session"->"Session 00:00";case "Brand"->"VEXO CLIENT";default->id+" 100%";};
        return switch(id){
            case "FPS"->"FPS "+c.getCurrentFps();
            case "Coordinates"->"XYZ "+p.getBlockX()+" / "+p.getBlockY()+" / "+p.getBlockZ();
            case "Ping"->{var n=c.getNetworkHandler();var e=n==null?null:n.getPlayerListEntry(p.getUuid());yield "Ping "+(e==null?"--":e.getLatency()+" ms");}
            case "Session"->{long s=Math.max(0,(System.currentTimeMillis()-joined)/1000);yield String.format(Locale.ROOT,"Session %02d:%02d",s/60,s%60);}
            case "Armor"->{int max=0,left=0;for(var item:p.getArmorItems())if(!item.isEmpty()&&item.getMaxDamage()>0){max+=item.getMaxDamage();left+=Math.max(0,item.getMaxDamage()-item.getDamage());}yield "Armor "+(max==0?"--":Math.round(left*100f/max)+"%");}
            case "Held item"->{var item=p.getMainHandStack();yield "Held item "+(item.isEmpty()||item.getMaxDamage()==0?"--":Math.round(Math.max(0,item.getMaxDamage()-item.getDamage())*100f/item.getMaxDamage())+"%");}
            case "Cooldown"->"Cooldown "+Math.round(p.getAttackCooldownProgress(0)*100)+"%";
            default->"VEXO CLIENT";
        };
    }
    static int clamp(int n,int max){return Math.max(0,Math.min(n,Math.max(0,max)));}
    static int width(String id){return Math.max(70,MinecraftClient.getInstance().textRenderer.getWidth(value(id))+16);}
    static int x(String id,int w){return clamp(intValue(widget(id),"x",8),w-width(id));}
    static int y(String id,int h){return clamp(intValue(widget(id),"y",8),h-20);}
    static void draw(DrawContext g){var c=MinecraftClient.getInstance();for(String id:IDS){if(!enabled(id))continue;int x=x(id,g.getScaledWindowWidth()),y=y(id,g.getScaledWindowHeight());g.fill(x,y,x+width(id),y+20,0xCC18141B);g.fill(x,y,x+2,y+20,ACCENT);g.drawTextWithShadow(c.textRenderer,value(id),x+8,y+6,0xFFF4EFF3);}}
    static final class Studio extends Screen{
        private final Screen parent;private boolean layout;private String dragging;private int dx,dy;
        Studio(Screen parent){super(Text.literal("Vexo Studio"));this.parent=parent;}
        void button(String text,int x,int y,int w,Runnable action){addDrawableChild(ButtonWidget.builder(Text.literal(text),b->action.run()).dimensions(x,y,w,20).build());}
        @Override protected void init(){
            if(layout){button("Done editing",width-110,5,104,()->{layout=false;clearAndInit();});return;}
            int x=width/2-110;for(int i=0;i<IDS.length;i++){String id=IDS[i];button(id+": "+(enabled(id)?"ON":"OFF"),x+(i%2)*112,55+(i/2)*22,108,()->{widget(id).addProperty("enabled",!enabled(id));clearAndInit();});}
            button("Edit HUD layout",x,145,220,()->{layout=true;clearAndInit();});button("Save & close",x,170,220,this::close);
        }
        @Override public void render(DrawContext g,int mx,int my,float delta){g.fill(0,0,width,height,0xC0110C14);if(layout)draw(g);else{g.fill(width/2-124,12,width/2+124,198,0xFA221820);g.drawCenteredTextWithShadow(textRenderer,"VEXO STUDIO | 1.20.1",width/2,24,ACCENT);}super.render(g,mx,my,delta);}
        @Override public boolean mouseClicked(double mx,double my,int b){if(super.mouseClicked(mx,my,b))return true;if(layout&&b==0)for(String id:IDS){int x=x(id,width),y=y(id,height);if(enabled(id)&&mx>=x&&mx<x+width(id)&&my>=y&&my<y+20){dragging=id;dx=(int)mx-x;dy=(int)my-y;return true;}}return false;}
        @Override public boolean mouseDragged(double mx,double my,int b,double a,double c){if(layout&&dragging!=null&&b==0){widget(dragging).addProperty("x",clamp((int)mx-dx,width-width(dragging)));widget(dragging).addProperty("y",clamp((int)my-dy,height-20));return true;}return super.mouseDragged(mx,my,b,a,c);}
        @Override public boolean mouseReleased(double x,double y,int b){dragging=null;return super.mouseReleased(x,y,b);}
        @Override public void close(){save();if(client!=null)client.setScreen(parent);}
        @Override public boolean shouldPause(){return false;}
    }
}
package dev.vexo.forge;
import com.google.gson.Gson;
import com.google.gson.GsonBuilder;
import com.google.gson.JsonObject;
import net.minecraft.client.Minecraft;
import net.minecraft.client.gui.GuiGraphics;
import net.minecraft.client.gui.components.Button;
import net.minecraft.client.gui.screens.PauseScreen;
import net.minecraft.client.gui.screens.TitleScreen;
import net.minecraft.client.gui.screens.Screen;
import net.minecraft.network.chat.Component;
import net.minecraftforge.api.distmarker.Dist;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.fml.loading.FMLEnvironment;
import net.minecraftforge.client.event.RenderGuiEvent;
import net.minecraftforge.client.event.ScreenEvent;
import net.minecraftforge.common.MinecraftForge;
import java.nio.file.*;

@Mod("vexo")
public final class VexoForge {
    public VexoForge(){if(FMLEnvironment.dist==Dist.CLIENT)Client.install();}
    static final class Client {
        static final Gson GSON=new GsonBuilder().setPrettyPrinting().create();
        static JsonObject config=new JsonObject();
        static final String[] IDS={"FPS","Coordinates","Ping","Brand"};
        static Path file(){return Minecraft.getInstance().gameDirectory.toPath().resolve("config/vexo.json");}
        static void install(){
            try{if(Files.exists(file()))config=GSON.fromJson(Files.readString(file()),JsonObject.class);}catch(Exception ignored){}
            if(config==null)config=new JsonObject();
            MinecraftForge.EVENT_BUS.addListener(Client::screen);
            MinecraftForge.EVENT_BUS.addListener(Client::hud);
        }
        static JsonObject widget(String id){
            if(!config.has("widgets")||!config.get("widgets").isJsonObject())config.add("widgets",new JsonObject());
            JsonObject widgets=config.getAsJsonObject("widgets");
            if(!widgets.has(id)||!widgets.get(id).isJsonObject()){
                JsonObject v=new JsonObject();v.addProperty("enabled",true);v.addProperty("x",8);v.addProperty("y",8+24*java.util.Arrays.asList(IDS).indexOf(id));widgets.add(id,v);
            }
            return widgets.getAsJsonObject(id);
        }
        static boolean enabled(String id){try{return widget(id).get("enabled").getAsBoolean();}catch(Exception e){return true;}}
        static int value(JsonObject o,String key,int fallback){try{return o.get(key).getAsInt();}catch(Exception e){return fallback;}}
        static void save(){try{Files.createDirectories(file().getParent());Files.writeString(file(),GSON.toJson(config));}catch(Exception e){System.err.println("[Vexo] Could not save settings");}}
        static void screen(ScreenEvent.Init.Post e){
            if(e.getScreen() instanceof PauseScreen||e.getScreen() instanceof TitleScreen)
                e.addListener(Button.builder(Component.literal("Vexo Studio"),b->Minecraft.getInstance().setScreen(new Studio(e.getScreen()))).bounds(8,8,105,20).build());
        }
        static void hud(RenderGuiEvent.Post event){
            Minecraft c=Minecraft.getInstance();if(c.player==null||c.options.hideGui||c.screen!=null)return;
            GuiGraphics g=event.getGuiGraphics();
            for(String id:IDS){if(!enabled(id))continue;String text=switch(id){
                case "FPS"->"FPS  "+c.getFps();
                case "Coordinates"->"XYZ  "+c.player.getBlockX()+" / "+c.player.getBlockY()+" / "+c.player.getBlockZ();
                case "Ping"->{var p=c.getConnection()==null?null:c.getConnection().getPlayerInfo(c.player.getUUID());yield "Ping  "+(p==null?"--":p.getLatency()+" ms");}
                default->"VEXO CLIENT";
            };
            JsonObject o=widget(id);int w=c.font.width(text)+16,x=Math.max(0,Math.min(value(o,"x",8),g.guiWidth()-w)),y=Math.max(0,Math.min(value(o,"y",8),g.guiHeight()-20));
            int accent=value(config,"accent",0xffff7c1d)|0xff000000;
            g.fill(x,y,x+w,y+20,0xcc18141b);g.fill(x,y,x+2,y+20,accent);g.drawString(c.font,text,x+8,y+6,0xffeeeeee,true);}
        }
    }
    static final class Studio extends Screen {
        final Screen parent;
        Studio(Screen p){super(Component.literal("Vexo Studio"));parent=p;}
        @Override protected void init(){
            int x=width/2-100,y=Math.max(32,height/2-68);
            for(String id:Client.IDS){final String key=id;addRenderableWidget(Button.builder(Component.literal(id+": "+(Client.enabled(id)?"ON":"OFF")),b->{Client.widget(key).addProperty("enabled",!Client.enabled(key));b.setMessage(Component.literal(key+": "+(Client.enabled(key)?"ON":"OFF")));}).bounds(x,y,200,20).build());y+=23;}
            addRenderableWidget(Button.builder(Component.literal("Save & close"),b->onClose()).bounds(x,y+3,200,20).build());
        }
        @Override public void render(GuiGraphics g,int mx,int my,float delta){g.fill(0,0,width,height,0xe0121016);g.drawCenteredString(font,"VEXO STUDIO | FORGE",width/2,12,0xffff7c1d);super.render(g,mx,my,delta);}
        @Override public void onClose(){Client.save();if(minecraft!=null)minecraft.setScreen(parent);}
        @Override public boolean isPauseScreen(){return false;}
    }
}
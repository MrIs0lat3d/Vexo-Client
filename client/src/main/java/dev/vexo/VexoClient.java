package dev.vexo;

import net.fabricmc.api.ClientModInitializer;
import net.fabricmc.fabric.api.client.event.lifecycle.v1.ClientTickEvents;
import net.fabricmc.fabric.api.client.rendering.v1.HudRenderCallback;
import net.fabricmc.fabric.api.client.screen.v1.ScreenEvents;
import net.fabricmc.fabric.api.client.screen.v1.Screens;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.TitleScreen;
import net.minecraft.client.gui.screen.GameMenuScreen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.client.option.KeyBinding;
import net.minecraft.text.Text;
import java.util.Locale;

public final class VexoClient implements ClientModInitializer {
    public static VexoConfig config;
    private static long joined=0;
    @Override public void onInitializeClient(){
        config=VexoConfig.load();
        VexoNetwork.init();
        net.fabricmc.fabric.api.client.rendering.v1.LivingEntityFeatureRendererRegistrationCallback.EVENT.register((type,renderer,helper,context)->{
            if(renderer instanceof net.minecraft.client.render.entity.PlayerEntityRenderer player)helper.register(new CrownFeature(player));
        });
        ClientTickEvents.END_CLIENT_TICK.register(c->{
            Emotes.tick();VexoNetwork.tick();
            if(c.world==null)joined=0;else if(joined==0)joined=System.currentTimeMillis();
        });
        HudRenderCallback.EVENT.register((ctx,tick)->{
            MinecraftClient c=MinecraftClient.getInstance();
            if(c.player!=null&&!c.options.hudHidden&&!(c.currentScreen instanceof VexoScreen)&&!(c.currentScreen instanceof CapeBuilderScreen))drawHud(ctx,false);
        });
        ScreenEvents.AFTER_INIT.register((c,screen,w,h)->{
            if(screen instanceof TitleScreen || screen instanceof GameMenuScreen)Screens.getButtons(screen).add(new VexoButton(8,8,105,20,Text.literal("Vexo Studio"),b->c.setScreen(new VexoScreen(screen))));
        });
    }
    static String value(String id,boolean preview){
        MinecraftClient c=MinecraftClient.getInstance();
        if(c.player==null)return switch(id){case "FPS"->"FPS 144";case "Coordinates"->"XYZ  120 / 64 / -80";case "Keystrokes"->"W A S D";case "Ping"->"Ping  25 ms";case "Session"->"Session  00:00";default->"VEXO CLIENT";};
        return switch(id){
            case "FPS"->"FPS  "+c.getCurrentFps();
            case "Coordinates"->String.format(Locale.ROOT,"XYZ  %d / %d / %d",c.player.getBlockX(),c.player.getBlockY(),c.player.getBlockZ());
            case "Keystrokes"->"W A S D";
            case "Ping"->{var n=c.getNetworkHandler();var p=n==null?null:n.getPlayerListEntry(c.player.getUuid());yield "Ping  "+(p==null?"--":p.getLatency()+" ms");}
            case "Session"->{long s=joined==0?0:(System.currentTimeMillis()-joined)/1000;yield String.format(Locale.ROOT,"Session  %02d:%02d",s/60,s%60);}
            default->"VEXO CLIENT";
        };
    }
    static int width(String id,boolean preview){return Math.max(id.equals("Keystrokes")?76:70,MinecraftClient.getInstance().textRenderer.getWidth(value(id,preview))+16);}
    static int height(){return config.compact?16:21;}
    static int clamp(int x,int max){return Math.max(0,Math.min(x,Math.max(0,max)));}
    public static void drawHud(DrawContext ctx,boolean preview){
        var c=MinecraftClient.getInstance();
        for(String id:VexoConfig.IDS){var w=config.widgets.get(id);if(!w.enabled)continue;int ww=width(id,preview),hh=height(),x=clamp(w.x,ctx.getScaledWindowWidth()-ww),y=clamp(w.y,ctx.getScaledWindowHeight()-hh);
            ctx.fill(x,y,x+ww,y+hh,0xCC18141B);ctx.fill(x,y,x+2,y+hh,config.accent);
            if(id.equals("Keystrokes")&&c.player!=null){
                KeyBinding[] keys={c.options.forwardKey,c.options.leftKey,c.options.backKey,c.options.rightKey};String[] labels={"W","A","S","D"};
                for(int j=0;j<4;j++){int px=x+7+j*15;ctx.fill(px,y+3,px+13,y+hh-3,keys[j].isPressed()?config.accent:0xFF38303A);ctx.drawCenteredTextWithShadow(c.textRenderer,labels[j],px+6,y+(hh-8)/2,0xFFFFFFFF);}
            }else ctx.drawTextWithShadow(c.textRenderer,value(id,preview),x+8,y+(hh-8)/2,id.equals("Brand")?config.accent:0xFFF4EFF3);
        }
    }
}
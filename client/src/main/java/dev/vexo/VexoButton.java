package dev.vexo;

import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;

public final class VexoButton extends ButtonWidget {
    public VexoButton(int x,int y,int w,int h,Text message,PressAction action){
        super(x,y,w,h,message,action,DEFAULT_NARRATION_SUPPLIER);
    }
    @Override protected void renderWidget(DrawContext c,int mx,int my,float delta){
        int x=getX(),y=getY(),w=getWidth(),h=getHeight();
        boolean highlight=isHovered()||isFocused();
        int accent=VexoClient.config==null?0xFFFF7C1D:VexoClient.config.accent;
        c.fill(x,y,x+w,y+h,highlight?accent:0xFF41444E);
        c.fill(x+1,y+1,x+w-1,y+h-1,!active?0xFF202129:highlight?0xFF40302D:0xFF252832);
        if(highlight)c.fill(x+1,y+1,x+3,y+h-1,accent);
        var font=MinecraftClient.getInstance().textRenderer;
        c.drawCenteredTextWithShadow(font,getMessage(),x+w/2,y+(h-8)/2,active?0xFFF0EFF3:0xFF92929A);
    }
}
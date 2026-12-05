package dev.vexo.mixin;
import dev.vexo.Brand;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.screen.TitleScreen;
import net.minecraft.text.Text;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;
import net.fabricmc.fabric.api.client.screen.v1.Screens;

@Mixin(TitleScreen.class)
public abstract class TitleMixin extends Screen {
    protected TitleMixin(Text title){super(title);}
    @Inject(method="render",at=@At("HEAD"),cancellable=true)
    private void vexo$title(DrawContext c,int mx,int my,float delta,CallbackInfo ci){
        c.fillGradient(0,0,width,height,0xFF18141B,0xFF2C1A20);
        c.fill(0,height-24,width,height,0xFF121015);
        int logo=Math.min(128,Math.max(52,height/3)),lh=logo*7/10;
        int top=Math.max(2,height/4+48-lh-35);
        Brand.draw(c,(width-logo)/2,top,logo,lh);
        c.drawCenteredTextWithShadow(textRenderer,"V E X O   C L I E N T",width/2,top+lh+2,0xFFFF7C1D);
        if(top+lh+22<height/4+48)c.drawCenteredTextWithShadow(textRenderer,"Your Game. Evolved.",width/2,top+lh+13,0xFFDDD2D8);
        // Keep the original initialized buttons, callbacks, accessibility and multiplayer restrictions.
        for(var button:Screens.getButtons(this))button.render(c,mx,my,delta);
        c.drawTextWithShadow(textRenderer,"Vexo 0.6.0 | Minecraft 1.21.1",7,height-15,0xFFC4B5BF);
        ci.cancel();
    }
}
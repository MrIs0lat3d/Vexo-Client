package dev.vexo.mixin;
import dev.vexo.Brand;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.SplashOverlay;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.Shadow;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(SplashOverlay.class)
public abstract class SplashMixin {
    @Shadow private float progress;
    // Keep vanilla's reload lifecycle, completion callbacks and error handling intact.
    @Inject(method="render",at=@At("TAIL"))
    private void vexo$brand(DrawContext c,int mx,int my,float delta,CallbackInfo ci){
        int w=c.getScaledWindowWidth(),h=c.getScaledWindowHeight(),logo=Math.min(180,w/2),bar=Math.min(220,w-20);
        c.fill(0,0,w,h,0xFF141418);
        Brand.draw(c,(w-logo)/2,h/2-logo*7/10,logo,logo*7/10);
        int x=(w-bar)/2,y=h/2+26;
        c.fill(x,y,x+bar,y+4,0xFF393139);
        c.fill(x,y,x+(int)(bar*Math.max(0,Math.min(progress,1))),y+4,0xFFFF7C1D);
    }
}
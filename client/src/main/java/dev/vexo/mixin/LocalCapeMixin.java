package dev.vexo.mixin;
import dev.vexo.VexoClient;
import dev.vexo.CapeTextures;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.network.AbstractClientPlayerEntity;
import net.minecraft.client.util.SkinTextures;
import net.minecraft.util.Identifier;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfoReturnable;

@Mixin(AbstractClientPlayerEntity.class)
public abstract class LocalCapeMixin {
    @Inject(method="getSkinTextures",at=@At("RETURN"),cancellable=true)
    private void vexo$localCape(CallbackInfoReturnable<SkinTextures> cir){
        var c=MinecraftClient.getInstance();
        if(c.player==null||(Object)this!=c.player||VexoClient.config==null)return;
        Identifier texture=CapeTextures.selected();
        if(texture==null)return;
        SkinTextures old=cir.getReturnValue();
        cir.setReturnValue(new SkinTextures(old.texture(),old.textureUrl(),texture,texture,old.model(),old.secure()));
    }
}
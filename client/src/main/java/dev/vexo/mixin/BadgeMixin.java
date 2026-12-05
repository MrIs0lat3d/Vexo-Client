package dev.vexo.mixin;
import dev.vexo.VexoNetwork;
import net.minecraft.client.network.AbstractClientPlayerEntity;
import net.minecraft.client.render.entity.PlayerEntityRenderer;
import net.minecraft.text.Text;
import net.minecraft.util.Formatting;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.ModifyVariable;
@Mixin(PlayerEntityRenderer.class)
public abstract class BadgeMixin {
    // Change the existing vanilla label only; never force a hidden name tag to render.
    @ModifyVariable(method="renderLabelIfPresent(Lnet/minecraft/client/network/AbstractClientPlayerEntity;Lnet/minecraft/text/Text;Lnet/minecraft/client/util/math/MatrixStack;Lnet/minecraft/client/render/VertexConsumerProvider;IF)V",at=@At("HEAD"),argsOnly=true,ordinal=0,require=0)
    private Text vexo$badge(Text original,AbstractClientPlayerEntity player){
        if(player.isInvisible())return original;
        String badge=VexoNetwork.badge(player);if(badge.isEmpty())return original;
        return Text.literal("[V] ").formatted(Formatting.GOLD).append(original.copy());
    }
}
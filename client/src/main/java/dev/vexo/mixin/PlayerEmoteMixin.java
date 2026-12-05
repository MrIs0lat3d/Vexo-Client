package dev.vexo.mixin;
import dev.vexo.Emotes;
import dev.vexo.VexoNetwork;
import net.minecraft.client.network.AbstractClientPlayerEntity;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.render.entity.model.PlayerEntityModel;
import net.minecraft.entity.LivingEntity;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;
@Mixin(PlayerEntityModel.class)
public abstract class PlayerEmoteMixin {
    @Inject(method="setAngles(Lnet/minecraft/entity/LivingEntity;FFFFF)V",at=@At("TAIL"))
    private void vexo$emote(LivingEntity entity,float a,float b,float c,float d,float e,CallbackInfo ci){
        if(!(entity instanceof AbstractClientPlayerEntity player)||player.isInvisible())return;
        var p=entity==MinecraftClient.getInstance().player?Emotes.pose():VexoNetwork.pose(player);if(p==null)return;
        PlayerEntityModel<?> model=(PlayerEntityModel<?>)(Object)this;
        model.leftArm.pitch=p.leftPitch;model.leftArm.roll=p.leftRoll;
        model.rightArm.pitch=p.rightPitch;model.rightArm.roll=p.rightRoll;
        model.head.roll=p.headRoll;
        model.leftSleeve.copyTransform(model.leftArm);model.rightSleeve.copyTransform(model.rightArm);model.hat.copyTransform(model.head);
    }
}
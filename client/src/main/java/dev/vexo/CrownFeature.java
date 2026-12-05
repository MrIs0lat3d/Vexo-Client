package dev.vexo;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.model.*;
import net.minecraft.client.network.AbstractClientPlayerEntity;
import net.minecraft.client.render.*;
import net.minecraft.client.render.entity.feature.*;
import net.minecraft.client.render.entity.model.PlayerEntityModel;
import net.minecraft.client.util.math.MatrixStack;
import net.minecraft.util.Identifier;
/** A small local-only 3D crown, attached to the animated player head. */
public final class CrownFeature extends FeatureRenderer<AbstractClientPlayerEntity,PlayerEntityModel<AbstractClientPlayerEntity>> {
    private final ModelPart crown;
    private static final Identifier TEXTURE=Identifier.of("vexo","textures/accessories/crown.png");
    public CrownFeature(FeatureRendererContext<AbstractClientPlayerEntity,PlayerEntityModel<AbstractClientPlayerEntity>> context){
        super(context);
        ModelData data=new ModelData();
        data.getRoot().addChild("crown",ModelPartBuilder.create().uv(0,0)
            .cuboid(-4.6f,-9.6f,-4.6f,9.2f,1.3f,1f)
            .cuboid(-4.6f,-9.6f,3.6f,9.2f,1.3f,1f)
            .cuboid(-4.6f,-9.6f,-3.6f,1f,1.3f,7.2f)
            .cuboid(3.6f,-9.6f,-3.6f,1f,1.3f,7.2f)
            .cuboid(-3.9f,-12f,-4.6f,1.5f,2.4f,1f)
            .cuboid(-.8f,-12.7f,-4.6f,1.6f,3.1f,1f)
            .cuboid(2.4f,-12f,-4.6f,1.5f,2.4f,1f),ModelTransform.NONE);
        crown=TexturedModelData.of(data,64,32).createModel().getChild("crown");
    }
    @Override public void render(MatrixStack matrices,VertexConsumerProvider vertices,int light,AbstractClientPlayerEntity player,float a,float b,float tick,float age,float yaw,float pitch){
        if(VexoClient.config==null||player.isInvisible())return;
        int color=switch(player==MinecraftClient.getInstance().player?VexoClient.config.accessory:VexoNetwork.accessory(player)){case "ember-crown"->0xFFFF7C1D;case "midnight-crown"->0xFFA191FF;case "solar-crown"->0xFFFFD069;default->0;};
        if(color==0)return;
        matrices.push();
        getContextModel().head.rotate(matrices);
        crown.render(matrices,vertices.getBuffer(RenderLayer.getEntityCutoutNoCull(TEXTURE)),light,OverlayTexture.DEFAULT_UV,color);
        matrices.pop();
    }
}
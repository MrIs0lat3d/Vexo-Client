package dev.vexo;
import dev.vexo.common.EmotePose;
import net.minecraft.client.MinecraftClient;
public final class Emotes {
    private static String active;
    private static long started;
    public static void play(String name){var c=MinecraftClient.getInstance();if(c.player==null||!EmotePose.valid(name))return;active=name;started=System.nanoTime();VexoNetwork.emote(name);}
    public static void stop(){active=null;}
    public static void tick(){var c=MinecraftClient.getInstance();if(c.player==null||c.world==null||c.player.isUsingItem()||c.player.isSprinting()||c.player.handSwinging||c.player.getVelocity().horizontalLengthSquared()>.006)stop();}
    public static EmotePose pose(){if(active==null)return null;var p=EmotePose.sample(active,(System.nanoTime()-started)/1e9);if(p==null)stop();return p;}
}
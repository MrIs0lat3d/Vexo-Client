package dev.vexo;

import net.fabricmc.loader.api.FabricLoader;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.texture.NativeImage;
import net.minecraft.client.texture.NativeImageBackedTexture;
import net.minecraft.util.Identifier;
import javax.imageio.ImageIO;
import javax.imageio.ImageReader;
import java.awt.image.BufferedImage;
import java.nio.file.*;
import java.util.Set;

public final class CapeTextures {
    public static final Path DIR=FabricLoader.getInstance().getConfigDir().resolve("vexo-capes");
    private static final Identifier CUSTOM=Identifier.of("vexo","dynamic/custom_cape");
    private static boolean loaded=false;
    public static BufferedImage read(Path file) throws java.io.IOException {
        if(Files.size(file)>2_000_000)throw new java.io.IOException("PNG too large");
        try(var stream=ImageIO.createImageInputStream(file.toFile())){
            if(stream==null)throw new java.io.IOException("Unreadable image");
            var readers=ImageIO.getImageReaders(stream);
            if(!readers.hasNext())throw new java.io.IOException("Not a PNG");
            ImageReader r=readers.next();
            try{r.setInput(stream);if(!r.getFormatName().equalsIgnoreCase("png")||r.getWidth(0)!=64||r.getHeight(0)!=32)throw new java.io.IOException("Use a 64 x 32 PNG");
                return r.read(0);
            }finally{r.dispose();}
        }
    }
    public static void save(BufferedImage image) throws java.io.IOException {
        Files.createDirectories(DIR);
        Path tmp=Files.createTempFile(DIR,"cape-",".png");
        try{if(!ImageIO.write(image,"png",tmp.toFile()))throw new java.io.IOException("PNG writer unavailable");Files.move(tmp,DIR.resolve("custom.png"),StandardCopyOption.REPLACE_EXISTING);}finally{Files.deleteIfExists(tmp);}
        invalidate();
        VexoClient.config.cape="custom";VexoClient.config.save();
    }
    public static void invalidate(){
        if(loaded){MinecraftClient.getInstance().getTextureManager().destroyTexture(CUSTOM);loaded=false;}
    }
    public static Identifier selected(){
        String cape=VexoClient.config.cape;
        if(Set.of("ember","midnight","solar").contains(cape))return Identifier.of("vexo","textures/capes/"+cape+".png");
        if(!"custom".equals(cape))return null;
        if(!loaded){
            try{
                Path p=DIR.resolve("custom.png");read(p);
                try(var in=Files.newInputStream(p)){NativeImage image=NativeImage.read(in);MinecraftClient.getInstance().getTextureManager().registerTexture(CUSTOM,new NativeImageBackedTexture(image));}
                loaded=true;
            }catch(Exception e){return null;}
        }
        return CUSTOM;
    }
}
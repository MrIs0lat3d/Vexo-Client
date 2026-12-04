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
    private static boolean loaded=false,attempted=false;
    public static BufferedImage read(Path file) throws java.io.IOException {
        if(Files.size(file)>2_000_000)throw new java.io.IOException("PNG too large");
        try(var stream=ImageIO.createImageInputStream(file.toFile())){
            if(stream==null)throw new java.io.IOException("Unreadable image");
            var readers=ImageIO.getImageReaders(stream);
            if(!readers.hasNext())throw new java.io.IOException("Not a PNG");
            ImageReader r=readers.next();
            try{r.setInput(stream);if(!r.getFormatName().equalsIgnoreCase("png")||r.getWidth(0)!=64||r.getHeight(0)!=32)throw new java.io.IOException("Use a 64 x 32 PNG");
                BufferedImage raw=r.read(0),argb=new BufferedImage(64,32,BufferedImage.TYPE_INT_ARGB);argb.setRGB(0,0,64,32,raw.getRGB(0,0,64,32,null,0,64),0,64);return argb;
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
        attempted=false;
        if(loaded){MinecraftClient.getInstance().getTextureManager().destroyTexture(CUSTOM);loaded=false;}
    }
    public static Identifier selected(){
        String cape=VexoClient.config.cape;
        if(Set.of("ember","midnight","solar").contains(cape))return Identifier.of("vexo","textures/capes/"+cape+".png");
        if(!"custom".equals(cape))return null;
        if(!loaded&&!attempted){
            attempted=true;
            try{
                Path p=DIR.resolve("custom.png");read(p);
                try(var in=Files.newInputStream(p)){NativeImage image=NativeImage.read(in);MinecraftClient.getInstance().getTextureManager().registerTexture(CUSTOM,new NativeImageBackedTexture(image));}
                loaded=true;
            }catch(Exception e){return null;}
        }
        return loaded?CUSTOM:null;
    }
}
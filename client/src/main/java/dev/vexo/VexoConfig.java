package dev.vexo;
import com.google.gson.Gson;
import com.google.gson.GsonBuilder;
import net.fabricmc.loader.api.FabricLoader;
import java.nio.file.*;
import java.util.*;

public final class VexoConfig {
    private static final Gson GSON=new GsonBuilder().setPrettyPrinting().create();
    private static final Path FILE=FabricLoader.getInstance().getConfigDir().resolve("vexo.json");
    public static final String[] IDS={"FPS","Coordinates","Keystrokes","Ping","Session","Brand","Armor","Held item","Cooldown","Trail map"};
    public Map<String, Widget> widgets=new LinkedHashMap<>();
    public String cape="none";
    public String accessory="none";
    public String emote="wave";
    public int accent=0xFFFF7C1D;
    public boolean compact=false;
    public static class Widget {
        public boolean enabled=true;
        public int x=8,y=8;
        public Widget(){}
        public Widget(int x,int y){this.x=x;this.y=y;}
    }
    public static VexoConfig load(){
        VexoConfig c=null;
        try {if(Files.exists(FILE))c=GSON.fromJson(Files.readString(FILE),VexoConfig.class);} catch(Exception e){System.err.println("[Vexo] Configuration could not be read: "+e.getClass().getSimpleName());}
        if(c==null)c=new VexoConfig();
        if(c.widgets==null)c.widgets=new LinkedHashMap<>();
        for(int i=0;i<IDS.length;i++)if(c.widgets.get(IDS[i])==null){Widget w=new Widget(8,8+24*i);if(i>=6)w.enabled=false;if(IDS[i].equals("Trail map")){w.x=200;w.y=8;}c.widgets.put(IDS[i],w);}
        if(!Set.of("none","ember","midnight","solar","custom").contains(c.cape==null?"":c.cape))c.cape="none";
        if(!Set.of("none","ember-crown","midnight-crown","solar-crown").contains(c.accessory==null?"":c.accessory))c.accessory="none";
        if(!dev.vexo.common.EmotePose.valid(c.emote))c.emote="wave";
        c.accent|=0xff000000;
        return c;
    }
    public void save(){try{Files.createDirectories(FILE.getParent());Path t=FILE.resolveSibling("vexo.json.tmp");Files.writeString(t,GSON.toJson(this));Files.move(t,FILE,StandardCopyOption.REPLACE_EXISTING);}catch(Exception e){System.err.println("[Vexo] Could not save config: "+e.getClass().getSimpleName());}}
}
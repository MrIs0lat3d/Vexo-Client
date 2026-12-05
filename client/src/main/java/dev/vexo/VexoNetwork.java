package dev.vexo;
import com.google.gson.*;
import dev.vexo.common.EmotePose;
import net.fabricmc.loader.api.FabricLoader;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.network.AbstractClientPlayerEntity;
import net.minecraft.util.Identifier;
import java.net.URI;
import java.net.http.*;
import java.nio.file.*;
import java.time.Duration;
import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.AtomicBoolean;

/** Optional private service: all network operations are off the render thread. */
public final class VexoNetwork {
    private static final ExecutorService worker=Executors.newSingleThreadExecutor(r->{Thread t=new Thread(r,"Vexo cosmetic sync");t.setDaemon(true);return t;});
    private static final HttpClient http=HttpClient.newBuilder().connectTimeout(Duration.ofSeconds(4)).followRedirects(HttpClient.Redirect.NEVER).build();
    private static final AtomicBoolean busy=new AtomicBoolean();
    private static final Set<String> CAPES=Set.of("ember","midnight","solar"), ACCESS=Set.of("none","ember-crown","midnight-crown","solar-crown");
    private record Session(String base,String token,long expires){}
    private record Cosmetic(String cape,String accessory,String badge,String emote,long emoteStart){}
    private static volatile Session session;
    private static volatile Map<String,Cosmetic> players=Map.of();
    private static volatile String published="";
    private static volatile long updated=0;
    private static Object world;
    private static int ticks;
    public static void init(){
        try{
            Path file=FabricLoader.getInstance().getConfigDir().resolve("vexo-social-session.json");
            if(!Files.exists(file)||Files.size(file)>4096)return;
            JsonObject v=JsonParser.parseString(Files.readString(file)).getAsJsonObject();
            String base=v.get("base").getAsString(),token=v.get("token").getAsString();long expires=v.get("expires").getAsLong();
            URI uri=URI.create(base);
            boolean local="http".equals(uri.getScheme())&&Set.of("localhost","127.0.0.1").contains(uri.getHost());
            if(!local&&!"https".equals(uri.getScheme()))return;
            if(uri.getHost()==null||uri.getUserInfo()!=null||uri.getQuery()!=null||uri.getFragment()!=null||!uri.getPath().isEmpty()||!token.matches("[a-f0-9]{64}")||expires<=System.currentTimeMillis())return;
            session=new Session(base,token,expires);
        }catch(Exception ignored){}
    }
    private static String key(AbstractClientPlayerEntity p){return p.getUuid().toString().replace("-","");}
    private static JsonObject post(Session s,String path,JsonObject data)throws Exception{
        var request=HttpRequest.newBuilder(URI.create(s.base+path)).timeout(Duration.ofSeconds(6)).header("Content-Type","application/json").header("Authorization","Bearer "+s.token).POST(HttpRequest.BodyPublishers.ofString(data.toString())).build();
        var r=http.send(request,HttpResponse.BodyHandlers.ofInputStream());
        try(var in=r.body()){if(r.statusCode()!=200)throw new IllegalStateException("Cosmetic sync unavailable");byte[] b=in.readNBytes(65537);if(b.length>65536)throw new IllegalStateException("Response too large");return JsonParser.parseString(new String(b,java.nio.charset.StandardCharsets.UTF_8)).getAsJsonObject();}
    }
    public static void tick(){
        var c=MinecraftClient.getInstance();var s=session;
        if(world!=c.world){world=c.world;players=Map.of();updated=0;}
        if(s==null||s.expires<=System.currentTimeMillis()||c.world==null||c.player==null){players=Map.of();return;}
        if(++ticks%20!=0||!busy.compareAndSet(false,true))return;
        Object currentWorld=world;JsonArray ids=new JsonArray();ids.add(key(c.player));
        for(var p:c.world.getPlayers()){if(ids.size()>=48)break;if(p!=c.player)ids.add(key(p));}
        String cape=VexoClient.config.cape,access=VexoClient.config.accessory;
        worker.execute(()->{try{
            String signature=cape+":"+access;
            if(!signature.equals(published)){JsonObject v=new JsonObject();v.addProperty("cape",cape);v.addProperty("accessory",access);post(s,"/v1/publish",v);published=signature;}
            JsonObject lookup=new JsonObject();lookup.add("uuids",ids);JsonObject remote=post(s,"/v1/lookup",lookup).getAsJsonObject("players");
            Map<String,Cosmetic> next=new HashMap<>();
            for(var e:remote.entrySet()){if(!e.getKey().matches("[a-f0-9]{32}")||!e.getValue().isJsonObject())continue;var v=e.getValue().getAsJsonObject();String cp=str(v,"cape"),ac=str(v,"accessory"),badge=str(v,"badge"),emote=str(v,"emote");long age=v.has("emoteAge")?v.get("emoteAge").getAsLong():4000;next.put(e.getKey(),new Cosmetic(CAPES.contains(cp)?cp:"none",ACCESS.contains(ac)?ac:"none",badge.equals("Project Owner")?badge:"Vexo",EmotePose.valid(emote)&&age>=0&&age<4000?emote:"",System.currentTimeMillis()-Math.max(0,age)));}
            c.execute(()->{if(world==currentWorld){players=Map.copyOf(next);updated=System.currentTimeMillis();}});
        }catch(Exception ignored){}finally{busy.set(false);}});
    }
    private static String str(JsonObject v,String k){return v.has(k)&&v.get(k).isJsonPrimitive()?v.get(k).getAsString():"";}
    private static Cosmetic get(AbstractClientPlayerEntity p){return System.currentTimeMillis()-updated<10000?players.get(key(p)):null;}
    public static Identifier cape(AbstractClientPlayerEntity p){var v=get(p);return v!=null&&CAPES.contains(v.cape)?Identifier.of("vexo","textures/capes/"+v.cape+".png"):null;}
    public static String accessory(AbstractClientPlayerEntity p){var v=get(p);return v==null?"none":v.accessory;}
    public static String badge(AbstractClientPlayerEntity p){var v=get(p);return v==null?"":v.badge;}
    public static EmotePose pose(AbstractClientPlayerEntity p){var v=get(p);return v==null||v.emote.isEmpty()?null:EmotePose.sample(v.emote,(System.currentTimeMillis()-v.emoteStart)/1000d);}
    public static void emote(String name){var s=session;if(s==null||s.expires<=System.currentTimeMillis()||!EmotePose.valid(name)||!busy.compareAndSet(false,true))return;worker.execute(()->{try{JsonObject v=new JsonObject();v.addProperty("emote",name);post(s,"/v1/emote",v);}catch(Exception ignored){}finally{busy.set(false);}});}
}
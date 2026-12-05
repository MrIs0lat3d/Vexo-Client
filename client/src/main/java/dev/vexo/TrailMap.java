package dev.vexo;

import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import java.util.ArrayDeque;

/** Local, session-only travel trail: no terrain scan, radar, caves or other player locations. */
public final class TrailMap {
    private record Point(int x,int z){}
    private static final ArrayDeque<Point> trail=new ArrayDeque<>();
    private static Object world;
    private static int ticks;
    public static void tick(){
        var c=MinecraftClient.getInstance();
        if(world!=c.world){world=c.world;trail.clear();}
        if(c.player==null||c.world==null||++ticks%10!=0)return;
        var p=new Point(c.player.getBlockX(),c.player.getBlockZ());
        if(!p.equals(trail.peekLast())){trail.addLast(p);if(trail.size()>500)trail.removeFirst();}
    }
    public static void draw(DrawContext g,int x,int y,int size){
        var c=MinecraftClient.getInstance();int mid=size/2,cx=x+mid,cy=y+mid;
        g.fill(x,y,x+size,y+size,0xCC18141B);g.fill(x,y,x+size,y+1,0xFF41444E);
        for(int i=8;i<size;i+=16){g.fill(x+i,y+1,x+i+1,y+size,0xFF30343C);g.fill(x,y+i,x+size,y+i+1,0xFF30343C);}
        if(c.player!=null){int px=c.player.getBlockX(),pz=c.player.getBlockZ();for(var p:trail){int dx=(p.x-px)/2,dz=(p.z-pz)/2;if(Math.abs(dx)>=mid-4||Math.abs(dz)>=mid-4)continue;g.fill(cx+dx-1,cy+dz-1,cx+dx+2,cy+dz+2,0xFFBE803E);}}
        g.fill(cx-2,cy-2,cx+3,cy+3,0xFFFFB46A);g.drawCenteredTextWithShadow(c.textRenderer,"N",cx,y+3,0xFFE6E8EE);
        g.drawCenteredTextWithShadow(c.textRenderer,"Trail",cx,y+size-11,0xFFB7BAC5);
    }
}
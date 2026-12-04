package dev.vexo;
import net.minecraft.client.gui.DrawContext;
import java.awt.Color;
import java.awt.image.BufferedImage;
import java.util.ArrayList;
import java.util.List;

public final class Brand {
    private record Run(int x,int y,int end,int color){}
    private static final List<Run> RUNS=make();
    private static void poly(java.awt.Graphics2D g,int color,int... coords){int n=coords.length/2;int[] xs=new int[n],ys=new int[n];for(int i=0;i<n;i++){xs[i]=coords[i*2];ys[i]=coords[i*2+1];}g.setColor(new Color(color));g.fillPolygon(xs,ys,n);}
    private static List<Run> make(){
        BufferedImage im=new BufferedImage(120,84,BufferedImage.TYPE_INT_ARGB);var g=im.createGraphics();g.scale(.1,.1);g.translate(-25,-255);
        poly(g,0x3a0313,559,259,425,387,430,427,378,450,198,470,25,618,132,606,231,627,486,792,590,900,624,1092,661,894,763,793,1024,625,1115,606,1228,618,1055,470,874,450,822,426,827,387,695,260,727,379,689,412,563,411,524,375);
        poly(g,0xff7c1d,74,596,224,563,342,575,575,830,625,924,695,805,911,575,1043,564,1179,596,1040,504,851,532,740,681,627,753,510,678,433,545,251,502,213,504);
        poly(g,0xff7c1d,428,394,380,464,469,491,542,557);poly(g,0xff7c1d,825,394,711,557,784,491,872,463);
        poly(g,0xff4925,283,611,387,637,454,748);poly(g,0xff4925,969,611,865,637,798,748);
        g.dispose();List<Run> runs=new ArrayList<>();for(int y=0;y<84;y++){int x=0;while(x<120){int c=im.getRGB(x,y),start=x++;while(x<120&&im.getRGB(x,y)==c)x++;if(c!=0)runs.add(new Run(start,y,x,c));}}return runs;
    }
    public static void draw(DrawContext ctx,int x,int y,int w,int h){for(Run r:RUNS){int a=x+r.x*w/120,b=y+r.y*h/84,d=x+r.end*w/120,e=y+(r.y+1)*h/84;if(d>a&&e>b)ctx.fill(a,b,d,e,r.color);}}
}
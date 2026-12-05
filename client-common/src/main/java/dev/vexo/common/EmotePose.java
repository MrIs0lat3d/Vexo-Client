package dev.vexo.common;
/** Pure animation math: no loader, Minecraft classes, network, or game input. */
public final class EmotePose {
    public final float leftPitch,leftRoll,rightPitch,rightRoll,headRoll;
    public EmotePose(float lp,float lr,float rp,float rr,float hr){leftPitch=lp;leftRoll=lr;rightPitch=rp;rightRoll=rr;headRoll=hr;}
    public static boolean valid(String name){return "wave".equals(name)||"cheer".equals(name)||"dance".equals(name);}
    public static EmotePose sample(String name,double seconds){
        if(!valid(name)||seconds<0||seconds>=4)return null;
        float a=(float)Math.min(1,Math.min(seconds/.25,(4-seconds)/.35)),s=(float)Math.sin(seconds*8);
        if("wave".equals(name))return new EmotePose(0,0,-1.7f*a,(-.65f+.35f*s)*a,0);
        if("cheer".equals(name))return new EmotePose((-2.5f+.18f*s)*a,.2f*a,(-2.5f+.18f*s)*a,-.2f*a,0);
        return new EmotePose((-1.15f+.6f*s)*a,.45f*a,(-1.15f-.6f*s)*a,-.45f*a,.15f*s*a);
    }
}
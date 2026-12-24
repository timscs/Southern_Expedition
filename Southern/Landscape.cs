using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

public sealed class Landscape
{
    public const int Size=64, W=1024, H=768;
    public readonly int Seed;
    readonly FastNoiseLite climate,detail;
    readonly float phase;
    public Landscape(int seed)
    {
        Seed=seed;
        phase=seed%628*.01f;
        climate=new FastNoiseLite{Seed=seed,Frequency=.016f,FractalOctaves=3};
        detail=new FastNoiseLite{Seed=seed^6423,Frequency=.14f,FractalOctaves=3};
    }
    public static int FloorDiv(float a)=> (int)Floor(a/Size);
    public static Vector2I Cell(Vector2 p)=>new(FloorDiv(p.X),FloorDiv(p.Y));
    public static float Trail(float y){
        float t=Sign(y+4)*Max(0,Abs(y+4)-4);
        return -5+6*Sin(t*.093f)+1.7f*Sin(t*.21f);
    }
    public static float River(float x)=> -4+4*Sin((x+5)*.083f)+1.5f*Sin((x+5)*.21f)+13*Sin((x+5)*.011f);
    static float Repeat(float x,float span)=>x-span*Round(x/span);
    public static float Path(float x,float y)=>Abs(Repeat(x-Trail(y),116));
    public static bool Bridge(float x,float y){
        float bx=Round((x+5)/116)*116-5;
        return Abs(x-bx)<1.49f && Abs(Repeat(y-River(bx),142))<4.18f;
    }
    public float Shore(float x)=>74+15*(Sin(x*.034f+phase)-Sin(phase))+8*Sin(.107f*x)+20*Sin(.008f*x);
    // Signed distance in tiles. Negative values are below the waterline.
    public float Bank(float x,float y,out int type)
    {
        float coast=Min(Shore(x)-y,Min(49990-Abs(x),y+99910));
        float warp=Min(1,Abs(Repeat(x+5,116))*.04f)*Min(1,Abs(x)*.03f)*14*climate.GetNoise2D(x*.5f,y*.5f);
        float stream=Abs(Repeat(y-River(x)+warp,142))-1.8f-.48f*Sin(x*.26f+phase);
        float dx=Repeat(x-38,173),dy=Repeat(y+9,195);
        float lake=Sqrt(dx*dx*.72f+dy*dy)-11-6*climate.GetNoise2D(x*.6f,y*.6f)-2*Sin(.4f*x+phase)-2*Sin(.3f*y);
        float wild=(-climate.GetNoise2D(x+950,y)-.54f)*-26+Max(0,27-Sqrt(x*x+y*y));
        lake=Min(lake,wild);
        type=coast<Min(stream,lake)?2:lake<stream?1:0;
        return Min(coast,Min(stream,lake))+.75f*detail.GetNoise2D(x,y);
    }
    public bool Dry(Vector2 p)=>(Bridge(p.X,p.Y) && p.Y<Shore(p.X)-1)||Bank(p.X,p.Y,out _)>.12f;
    public record struct Prop(Vector2 P,string Id,float Scale,float Radius,bool Flip);
    public List<Prop> Populate(Vector2I cell)
    {
        var list=OriginalProps(cell);
        // Candidates are scattered randomly. Preserve the v2 prefix so existing
        // saves never gain new obstacles and chunk revisits remain deterministic.
        int keep=(int)Round(list.Count*.70f);
        list.RemoveRange(keep,list.Count-keep);
        return list;
    }
    internal List<Prop> OriginalProps(Vector2I cell)
    {
        var list=new List<Prop>();
        var rand=new Random(unchecked(Seed^(cell.X*73856093)^(cell.Y*19349663)));
        float R()=>rand.NextSingle();
        for(int i=0;i<590;i++){
            float x=cell.X*Size+R()*Size,y=cell.Y*Size+R()*Size;
            float b=Bank(x,y,out _);
            if(b<0 || (Abs(x+5)<2.35f && y>-10 && y<5) || x*x+(y-4)*(y-4)<6 || Bridge(x,y))continue;
            float forest=climate.GetNoise2D(x,y), r=R(),s=.68f+R()*.55f;
            string id;
            float radius=0;
            if(b<.65f)id="reed";
            else if(Path(x,y)<1.25f){if(r>.18f)continue;id="stone";}
            else if(r<.19f+forest*.45f && b>1.6f){
                id=R()<.42f+climate.GetNoise2D(x+217,y)?"pine":R()<.5f?"oak":"elm";
                radius=.48f;
            }
            else if(r<.32f && b>1){id=R()<.6f?"rock":"outcrop";radius=.85f;s*=.77f;}
            else if(r<.45f)id="stone";
            else if(r<.56f)id=R()<.48f?"berry":"shrub";
            else if(r<.66f)id=R()<.5f?"yellow":"red";
            else id="grass";
            if(radius>0){
                if(y>4 && y<11 && Abs(x)<1.7f)continue;
                bool near=false;
                foreach(var o in list)if(o.Radius>0 && o.P.DistanceSquaredTo(new(x,y))<5){near=true;break;}
                if(near)continue;
            }
            list.Add(new(new(x,y),id,s,radius*s,R()<.5f));
        }
        return list;
    }
    static float Sat(float f)=>Math.Clamp(f,0,1);
    static Vector3 Mix(Vector3 a,Vector3 b,float t)=>a+(b-a)*Sat(t);
    static float Hash(int x,int y){
        uint n=unchecked((uint)(x*374761393+y*668265263));
        n=unchecked((n^(n>>13))*1274126177u);
        return (n^(n>>16))*(1f/4294967296f)-.5f;
    }
    // Sample a continuous field with a shared rim, then shade at 16 by 12 texels per tile.
    public byte[] Bake(Vector2I c)
    {
        const int pitch=257;
        var field=new Vector4[pitch* pitch];
        for(int j=0;j<pitch;j++)for(int i=0;i<pitch;i++){
            float x=c.X*Size+i*.25f,y=c.Y*Size+j*.25f;
            float d=Bank(x,y,out int t);
            field[j*pitch+i]=new(d,climate.GetNoise2D(x,y),detail.GetNoise2D(x*2,y*2),t);
        }
        var pixels=new byte[W*H*3];
        int k=0;
        for(int j=0;j<H;j++){
            int gy=c.Y*H+j;
            float y=gy/12f,path=Trail(y);
            for(int i=0;i<W;i++){
                int gx=c.X*W+i;
                float x=gx/16f;
                int a=j/3*pitch+i/4;
                float u=i%4*.25f,v=j%3/3f;
                var f=field[a].Lerp(field[a+1],u).Lerp(field[a+pitch].Lerp(field[a+pitch+1],u),v);
                float n=Hash(gx,gy), grain=Hash(gx>>1,gy>>1),h=f.Z;
                float d=f.X+.08f*n+.11f*grain;
                Vector3 col;
                if(d<0){
                    float wave=Sin(gy*1.92f+gx*.09f+4*h+grain*.5f);
                    col=Mix(new(83,148,144),new(34,81,96),-d*.49f);
                    col=Mix(col,new(17,54,80),(-d-2)*.09f);
                    col+=Vector3.One*(n*8+wave*4+h*17+(wave>.91f&&grain>.17f?26:0));
                    if(d>-.13f)col+=Vector3.One*53;
                }else{
                    float soil=f.Y+h*.23f;
                    col=Mix(new(138,153,60),new(61,90,43),soil*1.6f+.44f);
                    col=Mix(col,new(123,96,57),(-soil-.21f)*3.5f);
                    float track=Abs(Repeat(x-path,116));
                    col=Mix(col,new(163,126,77),(1.34f-track+h*.5f+grain*.23f)*3);
                    if(f.W>1.6f)col=Mix(col,new(201,177,117),(2.4f-d+h)*.8f);
                    else if(d<.43f)col=new Vector3(86,62,44)+Vector3.One*(d*59+grain*22);
                    else if(d<.54f)col*=.69f;
                    col+=Vector3.One*(h*32+n*23+grain*14+Hash(gx,gy>>1)*12);
                }
                pixels[k++]=(byte)Math.Clamp(col.X,0,255);
                pixels[k++]=(byte)Math.Clamp(col.Y,0,255);
                pixels[k++]=(byte)Math.Clamp(col.Z,0,255);
            }
        }
        return pixels;
    }
}

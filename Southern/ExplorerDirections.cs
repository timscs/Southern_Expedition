using Godot;
using static System.MathF;

public partial class Expedition
{
    int vertical; // -1 faces away, +1 faces the camera. Zero uses the side profile.
    float holster;
    public bool Stowed {get;private set;}
    public void RestoreRifle(bool stowed){
        Stowed=stowed;
        holster=stowed?1:0;
    }

    static readonly Color CanvasBrown=new("815732"), HideBrown=new("50341f"),
        CanvasLight=new("b3824f"), Hair=new("382116"), Skin=new("d19969"),
        Metal=new("565e59"), Shirt=new("853731"), Brass=new("d6ad64");

    void Bar(Vector2 a,Vector2 b,float width,Color fill,float outline=1.5f){
        void Pass(float w,Color c){
            DrawLine(a,b,c,w,true);
            DrawCircle(a,w*.5f,c,true,-1,true);
            DrawCircle(b,w*.5f,c,true,-1,true);
        }
        if(outline>0)Pass(width+outline*2,Ink);
        Pass(width,fill);
    }
    void Patch(float x,float y,float w,float h,Color c){
        var rect=new Rect2(x,y,w,h);
        DrawRect(rect.Grow(1.25f),Ink);
        DrawRect(rect,c);
    }

    void ForwardLeg(int side,float y,float phase,float run,float tuck){
        float depth=Sin(phase)*vertical*run;
        float recovery=Max(0,Cos(phase))*run;
        float x=side*(9+2*effort);
        var hip=new Vector2(side*7,y);
        var ankle=new Vector2(x+side*(recovery*2+tuck*4),
            -9+depth*6-recovery*(12+effort*9)-tuck*(side<0?14:22));
        var knee=hip.Lerp(ankle,.51f)+new Vector2(side*(1+2*recovery),-4*recovery-5*tuck);
        var cloth=Trouser.Darkened(Max(0,-depth)*.3f);
        Bar(hip,knee,12,cloth);
        Bar(knee,ankle,10,cloth);
        DrawLine(hip+Vector2.Left*3,knee+Vector2.Left*3,cloth.Lightened(.23f),2,true);
        DrawLine(knee+new Vector2(-4,0),knee+new Vector2(4,1),Ink,1.6f,true);
        var cuff=ankle.Lerp(knee,.43f);
        Bar(cuff,ankle,10,Boot);
        DrawLine(cuff-Vector2.Right*4,cuff+Vector2.Right*4,CanvasLight,1.6f,true);
        var toe=ankle+new Vector2(side*2,vertical>0?5:2);
        Bar(ankle,toe,10,Boot);
        DrawLine(toe+new Vector2(-5,3),toe+new Vector2(5,3),Ink,2,true);
        if(vertical<0 && recovery>.25f)DrawCircle(toe,3,Metal.Darkened(.45f));
    }

    void Pack(float x,float y,float width){
        Patch(x,y,width,30,HideBrown);
        Patch(x+2,y+3,width-4,24,CanvasBrown);
        Patch(x-1,y-1,width+2,9,CanvasLight);
        Patch(x+width*.5f-2,y+5,4,8,HideBrown);
        DrawCircle(new Vector2(x+width*.5f,y+10),1.5f,Brass);
        Patch(x+3,y+17,width-6,8,HideBrown);
        DrawLine(new(x+4,y+18),new(x+width-4,y+18),CanvasLight,1.5f,true);
    }
    void Head(Texture2D source,float y){
        if(vertical==0){
            DrawTextureRectRegion(source,new Rect2(-31,y-27,51,26),new Rect2(0,0,51,26));
            return;
        }
        Bar(new(0,y-8),new(0,y-17),18,Hair);
        if(vertical<0){
            Bar(new(-7,y-18),new(5,y-21),5,HideBrown,0);
            DrawLine(new(-8,y-12),new(-4,y-6),CanvasBrown,1.3f,true);
            DrawLine(new(7,y-15),new(5,y-8),HideBrown,2,true);
            return;
        }
        Bar(new(0,y-7),new(0,y-14),15,Skin,1);
        Bar(new(-7,y-17),new(6,y-20),6,Hair,1);
        DrawLine(new(-7,y-18),new(2,y-21),CanvasBrown,1.6f,true);
        for(int i=-1;i<=1;i+=2){
            DrawLine(new(i*6,y-13),new(i*2,y-12),Hair,1.6f,true);
            DrawCircle(new(i*4,y-10),1.15f,Ink);
        }
        DrawLine(new(0,y-10),new(-1,y-7),CanvasBrown,1.3f,true);
        DrawLine(new(-3,y-4),new(3,y-4),Hair,1.5f,true);
    }

    void UpperBody(Texture2D source,float run,float tuck){
        bool side=vertical==0,back=vertical<0;
        float free=holster*holster*(3-2*holster);
        float reach=Sin(PI*free);
        float sway=Sin(stride)*run;
        float top=-43+vertical*effort*run*3+Impact*3;
        float gunAngle=.15f-free*1.32f-.13f*tuck;
        Vector2 gunCenter=new((side?16:1)+free*10,-16-14*reach+2*sway-4*tuck);
        Vector2 Grip(float x)=>gunCenter+new Vector2(x*(1-.64f*free),0).Rotated(gunAngle);

        void Rifle(){
            if(free>=.995f)return;
            float w=1-free;
            Bar(Grip(-26),Grip(-10),7*w,HideBrown,w*1.6f);
            Bar(Grip(-10),Grip(16),6*w,Metal,w*1.6f);
            Bar(Grip(16),Grip(39),3*w,Metal,w);
            Bar(Grip(4),Grip(18),4*w,CanvasBrown,w);
            Bar(Grip(-5),Grip(-5)+new Vector2(-2,8)*w,4*w,Ink,0);
            DrawLine(Grip(-8),Grip(9),new Color("babeb0"),w,true);
        }
        void Arm(int sign){
            bool far=side && sign>0;
            float swing=sign*sway;
            var shoulder=new Vector2(side?sign*4:sign*15,top+5);
            Vector2 elbow,hand;
            if(side){
                elbow=shoulder+new Vector2(swing*(10+6*effort)-6,17-6*tuck);
                hand=elbow+new Vector2(10+swing*(9+4*effort),13-12*effort-10*Abs(swing)-19*tuck);
            }else{
                float front=swing*vertical;
                elbow=shoulder+new Vector2(sign*(5+3*effort+7*tuck),17-4*Abs(swing)-7*tuck);
                hand=elbow+new Vector2(sign*(2-7*front+7*tuck),14-12*Max(0,front)-6*effort-19*tuck);
            }
            var grip=Grip(sign<0?-8:14);
            var armedElbow=shoulder+new Vector2(side?-sign*2:sign*5,17-5*reach);
            elbow=armedElbow.Lerp(elbow,free);
            hand=grip.Lerp(hand,free)+new Vector2(0,-11*reach);
            var fabric=far?HideBrown:CanvasBrown;
            Bar(shoulder,elbow,10,fabric);
            Bar(elbow,hand,8,fabric);
            DrawLine(shoulder-Vector2.Right*2,elbow-Vector2.Right*2,far?CanvasBrown:CanvasLight,1.5f,true);
            Bar(hand.Lerp(elbow,.25f),hand,7,HideBrown);
            DrawCircle(hand,3,far?CanvasBrown:Skin,true,-1,true);
        }

        if(back)Rifle();
        if(side){Arm(1);Pack(-27,top+2,16);}
        if(back){Arm(-1);Arm(1);}
        Bar(new(0,-9),new(0,top+11),side?26:30,CanvasBrown);
        if(!back){
            float x=side?7:0;
            Patch(x-5,top,10,-top-5,Shirt);
            DrawLine(new(x,top),new(x,-6),Hair,1.5f,true);
            for(int i=0;i<4;i++)DrawCircle(new(x+2,top+7+i*7),1,Brass);
            for(int i=-1;i<=1;i+=2){
                if(side && i>0)continue;
                Bar(new(i*11,top+2),new(i*9,-13),4,HideBrown,1);
                DrawLine(new(i*10,top+3),new(i*9,-15),CanvasLight,1,true);
            }
        }
        Patch(-13,-6,26,5,Hair);
        Patch(-3,-6,6,4,Brass);
        if(back)Pack(-14,top+3,28);
        Bar(new(0,top-3),new(0,top+1),10,Skin);
        Head(source,top-2);
        if(!back){
            Rifle();
            if(!side)Arm(1);
            Arm(-1);
        }
    }

    async System.Threading.Tasks.Task TestDirections(){
        var old=Feet;
        SetPhysicsProcess(false);
        bool saved=Stowed,ok=true;
        using var key=new InputEventKey{Keycode=Key.H,Pressed=true};
        for(int i=0;i<2;i++){
            _UnhandledInput(key);
            for(int j=0;j<30;j++)Advance(1f/60,Vector2.Zero,false);
            ok &= Stowed==(i==0?!saved:saved) && holster==(Stowed?1:0);
            foreach(var dir in new[]{Vector2.Up,Vector2.Down,Vector2.Left,Vector2.Right}){
                Advance(1f/60,dir,i==1);
                ok &= vertical==Sign(dir.Y);
                if(dir.X!=0)ok &= left==(dir.X<0);
                Feet=old;
                foreach(var pose in new[]{(0f,0f,0f,0f),(1f,0f,0f,0f),(1f,1f,0f,0f),(1f,1f,.5f,0f),(0f,0f,0f,.5f)}){
                    (gait,effort,air,landing)=pose;
                    stride+=.65f;
                    QueueRedraw();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
                gait=effort=air=landing=0;
            }
        }
        Stream();
        SetPhysicsProcess(true);
        GD.Print("Four directions, rifle toggle and return: ",ok?"PASS":"FAIL");
        int before=0,after=0;
        for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
            var cell=new Vector2I(x,y);
            before+=Map.OriginalProps(cell).Count;
            after+=Map.Populate(cell).Count;
        }
        GD.Print($"81 chunks: {before} -> {after}, reduction {100*(1-after/(double)before):F2}%");
    }
}

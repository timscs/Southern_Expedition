using Godot;
using static System.MathF;

// Feet is always the player's ground projection. Height affects the pose,
// depth mask and shadow without changing terrain or save coordinates.
public partial class Expedition
{
    const float JogSpeed=4, SprintSpeed=8, AirTime=.64f, Peak=61;
    float stride, gait, effort, air, landing, breath;
    bool jumpRequested;
    float Height => Peak*4*air*(1-air);
    float Impact => Sin(PI*landing);
    float Tuck => Sin(PI*air);
    static float Approach(float value,float target,float amount) =>
        value+System.Math.Clamp(target-value,-amount,amount);

    void Advance(float dt,Vector2 direction,bool shift)
    {
        if(direction!=Vector2.Zero)vertical=direction.X==0?Sign(direction.Y):0;
        var delta=direction.Normalized()*dt*(shift?SprintSpeed:JogSpeed);
        var old=Feet;
        if(delta.X!=0){
            left=delta.X<0;
            var p=Feet+new Vector2(delta.X,0);
            if(Clear(p))Feet=p;
        }
        if(delta.Y!=0){
            var p=Feet+new Vector2(0,delta.Y);
            if(Clear(p))Feet=p;
        }
        if(Feet!=old)Stream();
        Animate(dt,old.DistanceTo(Feet),shift);
        QueueRedraw();
    }

    void Animate(float dt,float distance,bool shift)
    {
        holster=Approach(holster,Stowed?1:0,dt*2.4f);
        breath=(breath+dt*3.2f)%Tau;
        gait=Approach(gait,distance>0?1:0,dt*9);
        effort=Approach(effort,distance>0 && shift?1:0,dt*6);
        landing=Max(0,landing-dt/.16f);
        if(jumpRequested && air==0 && landing<.55f)air=.00001f;
        jumpRequested=false;
        if(air>0){
            air+=dt/AirTime;
            if(air>=1){air=0;landing=1;}
        }else if(distance>0){
            // Full stride lengths of 2.55 and 3.8 tiles.
            stride=(stride+Tau*distance/(2.55f+1.25f*effort))%Tau;
        }
    }

    static readonly Color Ink=new("191510"), Trouser=new("454339"), Boot=new("503423");
    void Leg(bool near,float hipY,float cycle,float run,float tuck)
    {
        float side=near?-1:1;
        float swing=Sin(cycle), recovery=Max(0,Cos(cycle));
        float reach=run*(19+10*effort);
        var hip=new Vector2(side*6,hipY);
        var foot=new Vector2(side*10+swing*reach,
            -9-run*recovery*(19+9*effort));
        foot=foot.Lerp(new Vector2(side*21,near?-31:-21),tuck);
        // Solve a two-link leg with a forward knee and limited extension.
        var axis=(foot-hip).Normalized();
        float length=Min(49.8f,foot.DistanceTo(hip));
        foot=hip+axis*length;
        var knee=hip+axis*(length*.5f)+new Vector2(axis.Y,-axis.X)*Sqrt(Max(0,625-length*length*.25f));
        var cloth=near?Trouser:Trouser.Darkened(.33f);
        var leather=near?Boot:Boot.Darkened(.3f);
        void Link(Vector2 a,Vector2 b,float width,Color color){
            DrawLine(a,b,color,width,true);
            DrawCircle(a,width*.5f,color,true,-1,true);
            DrawCircle(b,width*.5f,color,true,-1,true);
        }
        Link(hip,knee,16,Ink);Link(knee,foot,13,Ink);
        Link(hip,knee,12,cloth);Link(knee,foot,9,cloth);
        DrawLine(hip+new Vector2(3,0),knee+new Vector2(3,0),cloth.Lightened(.18f),2,true);
        DrawLine(knee+new Vector2(-4,1),knee+new Vector2(4,-1),Ink,1.6f,true);
        var cuff=foot.Lerp(knee,.41f);
        Link(cuff,foot,12,Ink);Link(cuff,foot,9,leather);
        float angle=.68f*recovery*run+.32f*tuck;
        var toe=foot+new Vector2(9,3).Rotated(angle);
        Link(foot+new Vector2(-1,2),toe,11,Ink);
        Link(foot+new Vector2(-1,1),toe-Vector2.Down,7,leather);
        DrawLine(cuff-new Vector2(4,0),cuff+new Vector2(4,0),new Color("99714b"),1.5f,true);
    }

    void Explorer(Texture2D source)
    {
        float tuck=Tuck,run=gait*(1-tuck);
        float lift=(1-Abs(Cos(stride)))*(5+3*effort)*run;
        float hipY=-55-lift+Impact*10;
        DrawSetTransform(Center,0,new Vector2(zoom,.31f*zoom));
        DrawCircle(Vector2.Zero,29-8*tuck,new Color(.06f,.04f,.02f,.38f-.17f*tuck),true,-1,true);
        DrawSetTransform(Center-Vector2.Down*Height,0,new Vector2(left&&vertical==0?-zoom:zoom,zoom));
        if(vertical!=0){
            ForwardLeg(-1,hipY,stride,run,tuck);
            ForwardLeg(1,hipY,stride+PI,run,tuck);
        }else{
            Leg(false,hipY,stride+PI,run,tuck);
            Leg(true,hipY,stride,run,tuck);
        }
        DrawRect(new Rect2(-12,hipY-6,24,11),Trouser);
        float lean=run*(.075f+.15f*effort)+.1f*Impact+.09f*tuck;
        float inhale=Sin(breath)*1.35f*(1-gait)*(1-tuck);
        DrawSetTransform(Center+new Vector2(0,hipY-Height+inhale)*zoom,
                         vertical!=0?.055f*run*Sin(stride):left?-lean:lean,new Vector2(left&&vertical==0?-zoom:zoom,zoom));
        UpperBody(source,run,tuck);
        DrawSetTransform(Vector2.Zero);
    }
    void TestMotion()
    {
        const float dt=1f/60;
        Vector2 origin=Feet;
        Advance(dt,Vector2.Right,false);
        float jog=Feet.DistanceTo(origin);
        Vector2 start=Feet;
        Advance(dt,new Vector2(1,1),true);
        float sprint=Feet.DistanceTo(start);
        bool ok=Abs(jog-4*dt)<.0001f && Abs(sprint-8*dt)<.0001f;
        Feet=origin;
        using var press=new InputEventKey{Keycode=Key.Space,Pressed=true};
        _UnhandledInput(press);
        float peak=0;
        for(int i=0;i<40;i++){
            if(i==15)_UnhandledInput(press);
            Advance(dt,Vector2.Zero,false);
            peak=Max(peak,Height);
        }
        ok &= peak>60 && air==0 && Feet==origin && landing>0;
        press.Echo=true;
        for(int i=0;i<12;i++){_UnhandledInput(press);Advance(dt,Vector2.Zero,false);}
        ok &= air==0;
        press.Echo=false;
        _UnhandledInput(press);
        Advance(dt,Vector2.Left,true);
        ok &= air>0 && Feet.X<origin.X && left;
        for(int i=0;i<51;i++)Advance(dt,Vector2.Zero,false);
        Feet=origin;left=false;Stream();
        GD.Print("Jog, diagonal sprint, jump, mid-air lockout, landing and repeat: ",ok?"PASS":"FAIL");
    }
}

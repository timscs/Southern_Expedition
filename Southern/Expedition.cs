using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static System.MathF;

public partial class Expedition : Node2D
{
    public Landscape Map{get;private set;}
    public Vector2 Feet{get;private set;}
    static readonly Vector2 Unit=new(48,36), Center=new(1024,576);
    readonly Dictionary<Vector2I,List<Landscape.Prop>> props=new();
    readonly Dictionary<Vector2I,ImageTexture> tiles=new();
    readonly Dictionary<Vector2I,Task<byte[]>> pending=new();
    readonly List<Landscape.Prop> visible=new();
    Atlas art;
    Vector2I home;
    float zoom=1,step,time;
    bool left,walking,ready;
    Label hint;
    public void Begin(int seed,Vector2 pos,Atlas atlas){
        Map=new Landscape(seed);Feet=pos;art=atlas;
        hint=new Label{Position=new(0,1068),Size=new(2048,60),HorizontalAlignment=HorizontalAlignment.Center};
        hint.AddThemeFontSizeOverride("font_size",27);
        hint.AddThemeConstantOverride("outline_size",9);
        hint.AddThemeColorOverride("font_outline_color",new Color("211d17"));
        AddChild(hint);hint.Text="Charting the wilderness…";
        Stream(true);
    }
    void Stream(bool init=false){
        var c=Landscape.Cell(Feet);
        if(init||home!=c){
            home=c;
            foreach(var key in new List<Vector2I>(props.Keys))
                if(Abs(key.X-c.X)>4||Abs(key.Y-c.Y)>4)props.Remove(key);
            for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
                var key=c+new Vector2I(x,y);
                if(!props.ContainsKey(key))props[key]=Map.Populate(key);
            }
        }
        foreach(var key in new List<Vector2I>(tiles.Keys))
            if(Abs(key.X-c.X)>1||Abs(key.Y-c.Y)>1)tiles.Remove(key);
        var extent=new Vector2(44,36);
        var lo=Landscape.Cell(Feet-extent);var hi=Landscape.Cell(Feet+extent);
        for(int y=lo.Y;y<=hi.Y;y++)for(int x=lo.X;x<=hi.X;x++){
            var key=new Vector2I(x,y);
            if(!pending.ContainsKey(key)&&!tiles.ContainsKey(key)){
                var world=Map;
                pending[key]=Task.Run(()=>world.Bake(key));
            }
        }
    }
    void Finish(){
        foreach(var key in new List<Vector2I>(pending.Keys)){
            var job=pending[key];
            if(!job.IsCompleted)continue;
            var im=Image.CreateFromData(Landscape.W,Landscape.H,false,Image.Format.Rgb8,job.Result);
            tiles[key]=ImageTexture.CreateFromImage(im);pending.Remove(key);QueueRedraw();
        }
        if(!ready&&pending.Count==0){
            ready=true;hint.Text="WASD   Move      •      Shift   Run      •      Wheel   Zoom      •      Esc   Save & return";
            QueueRedraw();
        }
    }
    bool Clear(Vector2 p){
        if(!Map.Dry(p))return false;
        var lo=Landscape.Cell(p-Vector2.One*2);var hi=Landscape.Cell(p+Vector2.One*2);
        for(int y=lo.Y;y<=hi.Y;y++)for(int x=lo.X;x<=hi.X;x++)
            foreach(var o in props[new(x,y)])
                if(o.Radius>0 && o.P.DistanceSquaredTo(p)<(o.Radius+.24f)*(o.Radius+.24f))return false;
        return true;
    }
    public override void _PhysicsProcess(double dt){
        if(pending.Count>0)Finish();
        if(!ready)return;
        time+=(float)dt;
        hint.Visible=time<8;
        int Down(Key a,Key b)=>Input.IsPhysicalKeyPressed(a)||Input.IsKeyPressed(b)?1:0;
        var dir=new Vector2(Down(Key.D,Key.Right)-Down(Key.A,Key.Left),Down(Key.S,Key.Down)-Down(Key.W,Key.Up));
        var delta=dir.Normalized()*(float)dt*(Input.IsKeyPressed(Key.Shift)?8:4);
        var old=Feet;
        if(delta.X!=0){left=delta.X<0;var p=Feet+new Vector2(delta.X,0);if(Clear(p))Feet=p;}
        if(delta.Y!=0){var p=Feet+new Vector2(0,delta.Y);if(Clear(p))Feet=p;}
        if(old!=Feet){
            step+=old.DistanceTo(Feet)*4.5f;walking=true;Stream();QueueRedraw();
        }else if(walking){walking=false;QueueRedraw();}
    }
    public override void _UnhandledInput(InputEvent e){
        if(e is InputEventMouseButton m && m.Pressed){
            zoom=Math.Clamp(zoom+(m.ButtonIndex==MouseButton.WheelUp?.1f:m.ButtonIndex==MouseButton.WheelDown?-.1f:0),.65f,1.65f);
            QueueRedraw();
        }
    }
    Vector2 Screen(Vector2 p)=>Center+(p-Feet)*Unit*zoom;
    void Stamp(Texture2D tex,Rect2 box,bool flip=false, float opacity=1){
        if(flip)box.Size=new(-box.Size.X,box.Size.Y);
        DrawTextureRect(tex,box,false,new Color(1,1,1,opacity));
    }
    void Deck(Vector2 p){
        for(int i=-17;i<=17;i++){
            var origin=Screen(p+new Vector2(-1.52f,i*.24f));
            var size=new Vector2(146,9)*zoom;
            DrawRect(new Rect2(origin,size+Vector2.One*zoom),new Color("392219"));
            DrawRect(new Rect2(origin+Vector2.One*zoom,size-new Vector2(2,2)*zoom),new Color(i%3==0?"95613b":"ae7948"));
            DrawLine(origin+Vector2.One*zoom,origin+new Vector2(144,1)*zoom,new Color("ddad71"),zoom);
            foreach(int x in new[]{10,135})DrawCircle(origin+new Vector2(x,4)*zoom,1.7f*zoom,new Color("342619"));
        }
    }
    public override void _Draw(){
        if(!ready)return;
        foreach(var pair in tiles){
            var p=Screen((Vector2)pair.Key*64);
            var q=Screen(((Vector2)pair.Key+Vector2.One)*64);
            Stamp(pair.Value,new Rect2(p.Round(),q.Round()-p.Round()));
        }
        float bx=Round((Feet.X+5)/116)*116-5;
        float by=Landscape.River(bx);
        by+=Round((Feet.Y-by)/142)*142;
        if(by<Map.Shore(bx)-5 && Abs(by-Feet.Y)<36 && Abs(bx-Feet.X)<42)Deck(new(bx,by));
        visible.Clear();
        for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
            foreach(var o in props[home+new Vector2I(i,j)]){
                var v=(o.P-Feet)*Unit*zoom;
                if(Abs(v.X)<1200 && v.Y>=-610 && v.Y<1100)visible.Add(o);
            }
        visible.Add(new(Feet,"player",1,0,left));
        visible.Sort((a,b)=>a.P.Y.CompareTo(b.P.Y));
        foreach(var o in visible){
            var sprite=art.Items[o.Id];
            var p=Screen(o.P);
            float s=o.Scale*zoom;
            var size=sprite.Texture.GetSize()*s;
            bool player=o.Id=="player";
            if(o.Radius>0||player||o.Id=="shrub"||o.Id=="berry"){
                float w=size.X*(player?.34f:.55f);
                DrawSetTransform(p,0,new Vector2(1,.32f));
                DrawCircle(Vector2.Zero,w,new Color(.07f,.052f,.02f,.34f),true,-1,true);
                DrawSetTransform(Vector2.Zero);
            }
            if(player){
                p.X+=(left?12:-12)*s;
                if(walking){p.Y-=Abs(Sin(step))*6*s;p.X+=Sin(step)*3*s;}
            }
            var rect=new Rect2(p-new Vector2(size.X/2,size.Y),size);
            bool fade=!player && o.P.Y>Feet.Y && rect.Intersects(new Rect2(Center-new Vector2(22,108)*zoom,new Vector2(44,108)*zoom));
            Stamp(sprite.Texture,rect,o.Flip,fade?.38f:1);
        }
    }
    // Optional software preview for headless inspection.
    void Preview(){
        var canvas=Image.CreateEmpty(2048,1152,false,Image.Format.Rgba8);
        for(int y=-1;y<=0;y++)for(int x=-1;x<=0;x++){
            var im=Image.CreateFromData(1024,768,false,Image.Format.Rgb8,Map.Bake(new(x,y)));
            im.Convert(Image.Format.Rgba8);
            var pos=(Vector2I)Screen(new(x*64,y*64));
            var src=im.GetRegion(new Rect2I(-pos/3,new(684,384)).Intersection(new(0,0,1024,768)));
            src.Resize(src.GetWidth()*3,src.GetHeight()*3);
            canvas.BlitRect(src,new(Vector2I.Zero,src.GetSize()),pos.Max(Vector2I.Zero));
        }
        for(int i=-17;i<=17;i++){
            var origin=(Vector2I)Screen(new(-6.52f,-4+i*.24f));
            canvas.FillRect(new(origin,new(146,9)),new Color("392219"));
            canvas.FillRect(new(origin+Vector2I.One,new(144,7)),new Color(i%3==0?"95613b":"ae7948"));
        }
        var objects=new List<Landscape.Prop>();
        foreach(var set in props.Values)foreach(var o in set){
            var p=Screen(o.P);
            if(p.X>=-130&&p.Y>=0&&p.X<=2178&&p.Y<=1452)objects.Add(o);
        }
        objects.Add(new(Feet,"player",1,0,false));
        objects.Sort((a,b)=>a.P.Y.CompareTo(b.P.Y));
        foreach(var o in objects){
            var im=(Image)art.Items[o.Id].Bitmap.Duplicate();
            var dim=(Vector2I)((Vector2)im.GetSize()*o.Scale);
            im.Resize(dim.X,dim.Y);
            if(o.Flip)im.FlipX();
            var p=(Vector2I)Screen(o.P);
            if(o.Radius>0||o.Id=="player"||o.Id=="berry"||o.Id=="shrub"){
                int w=(int)(dim.X*(o.Id=="player"?.34f:.55f));
                for(int j=-w/3;j<=w/3;j++)for(int i=-w;i<=w;i++){
                    int x=p.X+i,y=p.Y+j;
                    if(x>=0&&x<2048&&y>=0&&y<1152&&i*i+10*j*j<w*w)
                        canvas.SetPixel(x,y,canvas.GetPixel(x,y).Darkened(.32f));
                }
            }
            canvas.BlendRect(im,new(Vector2I.Zero,dim),p-new Vector2I(dim.X/2+(o.Id=="player"?12:0),dim.Y));
        }
        canvas.SavePng("user://preview.png");
    }
    public async Task Test(){
        while(pending.Count>0){
            Finish();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        if(Array.Exists(OS.GetCmdlineUserArgs(),a=>a=="preview"))Preview();
        bool ok=Clear(Feet)&&!Clear(new(38,-9))&&!Clear(new(0,108))&&Clear(new(-5,-4))&&props.Count==81;
        foreach(var o in props[home])if(o.Radius>0&&Clear(o.P))ok=false;
        var old=Feet;
        Feet=new(-66,-71);Stream();
        Feet=old;Stream();
        while(pending.Count>0){Finish();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        GD.Print("Testing terrain, crossing, collision and streaming: ",ok&&props.Count==81?"PASS":"FAIL");
    }
}

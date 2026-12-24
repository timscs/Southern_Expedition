using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node2D
{
    string SavePath="user://expedition.cfg";
    Control menu,settings;
    Button load;
    Atlas atlas;
    Expedition game;
    bool fullscreen;
    public override void _Ready(){
        GetWindow().MinSize=new(640,360);
        menu=new Control{Size=new(2048,1152)};
        AddChild(menu);
        menu.AddChild(new TextureRect{Texture=GD.Load<Texture2D>("res://Art/1.webp")});
        Button Spot(int y,Action action,string tip){
            var b=new Button{Position=new(124,y),Size=new(218,55),TooltipText=tip,MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            foreach(string style in new[]{"normal","disabled","hover","pressed","focus"}){
                var box=new StyleBoxFlat{BgColor=style=="disabled"?new Color(0,0,0,.5f):style=="hover"?new Color(1,.79f,.3f,.23f):style=="pressed"?new Color(0,0,0,.2f):Colors.Transparent};
                box.SetCornerRadiusAll(9);
                if(style=="focus"){box.BorderColor=new Color("f9ca78");box.SetBorderWidthAll(2);}
                b.AddThemeStyleboxOverride(style,box);
            }
            menu.AddChild(b);b.Pressed+=action;return b;
        }
        Spot(786,()=>Start(false),"Start a fresh expedition");
        load=Spot(852,()=>Start(true),"Continue your last expedition");
        load.Disabled=!FileAccess.FileExists(SavePath);
        Spot(918,()=>{settings.Show();settings.GetNode<Button>("Display").GrabFocus();},"Settings");
        Spot(984,()=>GetTree().Quit(),"Quit");
        settings=new ColorRect{Size=menu.Size,Color=new Color(.045f,.039f,.024f,.73f),Visible=false};
        menu.AddChild(settings);
        var panel=new Panel{Position=new(734,376),Size=new(580,400)};
        panel.AddThemeStyleboxOverride("panel",Box("211d17","a78552"));
        settings.AddChild(panel);
        var title=new Label{Text="SETTINGS",Position=new(734,414),Size=new(580,68),HorizontalAlignment=HorizontalAlignment.Center};
        title.AddThemeFontSizeOverride("font_size",43);title.AddThemeColorOverride("font_color",new Color("ffdda2"));settings.AddChild(title);
        Button Option(string name,string caption,int y){
            var b=new Button{Name=name,Text=caption,Position=new(828,y),Size=new(392,77)};
            b.AddThemeFontSizeOverride("font_size",30);
            foreach(string st in new[]{"normal","hover","pressed","focus"})
                b.AddThemeStyleboxOverride(st,st=="focus"?Box("00000000","ffcf76"):Box(st=="normal"?"58361f":"8b5427","ba8a50"));
            settings.AddChild(b);return b;
        }
        var display=Option("Display","Full screen   ·   Off",523);
        display.Pressed+=()=>{
            fullscreen=!fullscreen;
            GetWindow().Mode=fullscreen?Window.ModeEnum.Fullscreen:Window.ModeEnum.Windowed;
            display.Text="Full screen   ·   "+(fullscreen?"On":"Off");
        };
        Option("Back","Back",634).Pressed+=()=>settings.Hide();
        if(Array.Exists(OS.GetCmdlineUserArgs(),s=>s=="--test"))Test();
    }
    static StyleBoxFlat Box(string color,string edge){
        var box=new StyleBoxFlat{BgColor=new Color(color),BorderColor=new Color(edge)};
        box.SetCornerRadiusAll(10);box.SetBorderWidthAll(3);return box;
    }
    void Start(bool resume){
        int seed=Random.Shared.Next();
        Vector2 p=new(0,4);
        var cfg=new ConfigFile();
        if(resume && cfg.Load(SavePath)==Error.Ok){
            seed=cfg.GetValue("world","seed").AsInt32();
            p=cfg.GetValue("world","feet").AsVector2();
        }
        atlas??=new Atlas();
        menu.Hide();
        game=new Expedition();
        AddChild(game);game.Begin(seed,p,atlas);
        game.RestoreRifle(resume && cfg.GetValue("world","stowed",false).AsBool());
    }
    void Save(){
        if(game==null)return;
        var cfg=new ConfigFile();
        cfg.SetValue("world","seed",game.Map.Seed);
        cfg.SetValue("world","feet",game.Feet);
        cfg.SetValue("world","stowed",game.Stowed);
        load.Disabled=cfg.Save(SavePath)!=Error.Ok;
    }
    void Return(){
        Save();game.QueueFree();game=null;menu.Show();
    }
    public override void _Notification(int what){
        if(what==NotificationWMCloseRequest)Save();
    }
    public override void _Input(InputEvent e){
        if(e.IsActionPressed("ui_cancel")){
            if(game!=null)Return();else if(settings.Visible)settings.Hide();else GetTree().Quit();
            GetViewport().SetInputAsHandled();
        }
    }
    async void Test(){
        SavePath="user://test-only.cfg";
        menu.GetChild<Button>(3).EmitSignal(Button.SignalName.Pressed);
        bool ok=settings.Visible;
        settings.GetNode<Button>("Back").EmitSignal(Button.SignalName.Pressed);
        ok=ok&&!settings.Visible;
        menu.GetChild<Button>(1).EmitSignal(Button.SignalName.Pressed);
        await game.Test();
        game.RestoreRifle(true);
        int seed=game.Map.Seed;var p=game.Feet;
        Return();
        load.EmitSignal(Button.SignalName.Pressed);
        ok=ok&&game.Stowed;
        ok=ok&&game.Map.Seed==seed&&game.Feet==p&&!menu.Visible;
        await game.Test();
        GD.Print("Menu, settings, Back, save and load: ",ok?"PASS":"FAIL");
        menu.GetChild<Button>(4).EmitSignal(Button.SignalName.Pressed);
    }
}

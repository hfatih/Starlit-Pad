using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Ellipse=System.Windows.Shapes.Ellipse;
using System.Windows.Threading;
using static StarlitPad.Catalog;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private readonly Dictionary<int,(Border Led,Border Halo)> leds=[];
    private readonly Dictionary<int,(int Level,int Speed,bool? Single,byte[] Hsv)> effects=[];
    private readonly DispatcherTimer animation=new(){Interval=TimeSpan.FromMilliseconds(50)};
    private bool paused;
    private string? paintInk;
    private void PaintKey(int id)
    {
        if(tab!=2 || Pad.Mode!=5 || palettes || paintInk==null ||
           id<0 || id>=Pad.Spec.Keys || Local.LedLocked(id)) return;
        if(hexBox!=null && (hexBox.Text.Length!=6 || !hexBox.Text.All(Uri.IsHexDigit))) return;
        selected=id;
        if(Pad.Colors[id]!=paintInk) {Pad.Colors[id]=paintInk;dirty=true;}
        status=Position(id)+"   ·   #"+paintInk+"   ·   Taslak";
        Render();
    }
    private double phase;
    private string? brushColor;
    private TextBox? hexBox;
    private bool colorPending;
    private Action? refreshLights;

    private void SelectEffect(int mode,bool reset=false)
    {
        if(stripePreview) {
            stripePreview=false;
            if(Pad.Mode==mode && !reset) {Render();return;}
        }
        if(mode is <0 or >6 || Pad.Mode==mode && !reset) return;
        if(mode==6 && (!Pad.Spec.Main || !reset || !PadEdit.StripeRecord(StripePreset))) return;
        if(Pad.Mode!=0 && !reset)
            effects[Pad.Mode]=(Pad.Brightness,Pad.Speed,Pad.SingleColor,Pad.Hsv.ToArray());
        paintInk=null;
        Pad.Mode=mode;
        if(mode==0) Pad.SingleColor=false;
        else if(!reset && effects.TryGetValue(mode,out var saved)) {
            Pad.Brightness=saved.Level;Pad.Speed=saved.Speed;Pad.SingleColor=saved.Single;
            saved.Hsv.CopyTo(Pad.Hsv,0);
        } else if(MatchesProfile && live!.Presets.TryGetValue(mode,out var raw)) {
            Pad.Brightness=raw[3];Pad.Speed=raw[4];Pad.SingleColor=raw[6]!=0;
            raw[8..11].CopyTo(Pad.Hsv,0);
        } else {
            Pad.Brightness=4;Pad.Speed=1;Pad.SingleColor=false;
        }
        if(mode==5 && (selected>=Pad.Spec.Keys || Local.LedLocked(selected)))
            selected=Enumerable.Range(0,Pad.Spec.Keys).FirstOrDefault(i=>!Local.LedLocked(i),0);
        phase=0; brushColor=null;
        Edited();
    }

    private StackPanel Lights()
    {
        if(palettes && !ShowStripes) return PalettePanel();
        var modes=new UniformGrid{Columns=3,Rows=2};
        string[] shapes={
            "M 12,2 V 11 M 6,5 A 9,9 0 1 0 18,5",
            "M 12,7 A 5,5 0 1 0 12.01,7 M 12,1 V 4 M 12,20 V 23 M 1,12 H 4 M 20,12 H 23 M 4,4 L 6,6 M 4,20 L 6,18 M 18,6 L 20,4 M 18,18 L 20,20",
            "M 1,13 C 5,13 5,5 9,5 C 13,5 12,19 16,19 C 20,19 20,12 23,12",
            "M 12,8 A 4,4 0 1 0 12.01,8 M 6,6 A 8,8 0 0 0 6,18 M 18,6 A 8,8 0 0 1 18,18",
            "M 2,7 C 7,1 14,13 22,7 M 2,12 C 7,6 14,18 22,12 M 2,17 C 7,11 14,23 22,17",Paths[0]};
        for(int i=0;i<6;i++) {
            int m=i; bool active=!ShowStripes && Pad.Mode==i;
            string fg=active?Blue:Muted;
            var b=ActionButton(Stack(StrokeIcon(shapes[i],21,fg),Space(4),Centered(Modes[m],12.5,fg,true)),
                ()=>SelectEffect(m),active?"#2B3623":White,fg,active?"#829F48":Line);
            b.Margin=new(3);b.Height=61;b.Padding=new(1);
            b.ToolTip=m==3?"Tuşa basınca ışık yayılır":Modes[m];
            System.Windows.Automation.AutomationProperties.SetName(b,Modes[m]);
            modes.Children.Add(b);
        }
        var reset=ActionButton("Önayarı getir",()=>SelectEffect(Pad.Mode,true),Panel,Blue,null);
        reset.Visibility=!ShowStripes && Pad.Mode>0 && MatchesProfile && live!.Presets.ContainsKey(Pad.Mode)?
            Visibility.Visible:Visibility.Hidden;
        reset.Padding=new(3,2,3,2); reset.FontSize=12;
        reset.ToolTip="Cihazın bu efekt için bildirdiği parlaklık, hız ve renk ayarlarını taslağa al.";
        var pane=Stack(ArrangeParts(reset,Dock.Right,Caption("Işık efekti")),Space(5),modes);
        if(Pad.Spec.Main) pane.Children.Add(StripeSelector());
        if(ShowStripes) {
            pane.Children.Add(StripePanel());
            return pane;
        }
        if(Pad.Mode!=0) {
            pane.Children.Add(Space(12));
            pane.Children.Add(Level("Parlaklık",Pad.Brightness,["0","1","2","3","4"],i=>Pad.Brightness=i));
            if(Pad.Mode is 2 or 3 or 4) {
                pane.Children.Add(Space(10));
                pane.Children.Add(Level("Hız",Pad.Speed,["Yavaş","Orta","Hızlı"],i=>Pad.Speed=i));
            }
            if(Pad.Mode!=5) {
                pane.Children.Add(Space(10));
                pane.Children.Add(Level("Renk",Pad.SingleColor==true?1:0,["Otomatik","Tek renk"],i=>Pad.SingleColor=i==1));
            }
            if(Pad.Mode==5 && (selected<0 || selected>=Pad.Spec.Keys || Local.LedLocked(selected)))
                pane.Children.Add(Hint("Tuşa özel renk için kullanılabilir bir tuş seç."));
            else if(Pad.Mode==5 || Pad.SingleColor==true) {
                pane.Children.Add(Rule());
                pane.Children.Add(ColorPicker());
            }
        }
        var layouts=ActionButton("Renk düzenleri",()=>{paintInk=null;palettes=true;Render();},White,Blue);
        pane.Children.Add(Stack(Space(10),layouts));
        pane.Children.Add(SaveControls(null));
        return pane;
    }

    private UIElement Level(string name,int current,string[] labels,Action<int> set)
    {
        var head=Caption(name); head.Width=78;
        var buttons=labels.Select((label,i)=>{
            bool active=i==current;
            var b=ActionButton(label,()=>{set(i);Edited();},active?"#2C3826":White,
                active?Blue:Muted,active?"#738E44":Line);
            b.Height=34;b.FontSize=12.5;b.Padding=new(1);
            System.Windows.Automation.AutomationProperties.SetName(b,name+" "+label);
            return b;
        }).ToArray();
        return ArrangeParts(head,Dock.Left,EqualRow(buttons));
    }

    private StackPanel ColorPicker()
    {
        bool custom=Pad.Mode==5;
        var hex=custom?Pad.Colors[selected]:FromHsv(Pad.Hsv);
        var input=hexBox=new TextBox{Text=hex,MaxLength=6,Width=102,FontFamily=Mono,Padding=new(7),FontSize=15};
        var marker=Box(null,"#"+hex,6);marker.Width=marker.Height=31;
        var warn=Text("",12,"#FFC39B");warn.Visibility=Visibility.Collapsed;
        var wheel=Wheel();
        var rgb=new[]{new TextBox(),new TextBox(),new TextBox()};
        var fields=Row();
        var hsv=ToHsv(hex);
        double hue=hsv[0]/255.0, sat=hsv[1]/255.0;
        var value=new Slider{Minimum=0,Maximum=255,Value=hsv[2],IsMoveToPointEnabled=true,
            Width=151,ToolTip="Rengin açıklığı"};
        var target=At(wheel,new Ellipse{Stroke=Paint(Ink),StrokeThickness=2,Fill=Paint("#15000000"),
            IsHitTestVisible=false},0,0,12,12);
        target.Effect=Shadow(0,4,.95);
        bool syncing=false;
        void Pending(bool pending,string? error=null)
        {
            colorPending=pending;
            pendingInput=pending?()=>{
                if(warn.Visibility==Visibility.Visible) return false;
                Apply(false);
                return true;
            }:null;
            warn.Text=error??"";
            warn.Visibility=error==null?Visibility.Collapsed:Visibility.Visible;
            refreshLights?.Invoke();
        }
        void Sync(string color,bool fromWheel=false,bool fromRgb=false)
        {
            if(syncing) return;
            syncing=true;
            var bytes=Convert.FromHexString(color);
            if(!fromWheel) {
                var v=ToHsv(color);
                if(v[1]!=0) hue=v[0]/255.0;
                sat=v[1]/255.0;value.Value=v[2];
            }
            if(!fromRgb) for(int i=0;i<3;i++) rgb[i].Text=bytes[i].ToString();
            Canvas.SetLeft(target,55+55*sat*Math.Cos(2*Math.PI*hue));
            Canvas.SetTop(target,55+55*sat*Math.Sin(2*Math.PI*hue));
            marker.Background=Paint("#"+color);
            if(!input.Text.Equals(color,StringComparison.OrdinalIgnoreCase)) input.Text=color;
            if(custom && paintInk!=null) {
                paintInk=color;
                brushColor=null;Pending(false);
            } else {
                brushColor=color;
                Pending(!color.Equals(hex,StringComparison.OrdinalIgnoreCase));
            }
            UpdatePreview();
            syncing=false;
        }
        void WheelValue() {
            if(!syncing) Sync(FromHsv([(byte)Math.Round(hue*255),(byte)Math.Round(sat*255),(byte)value.Value]),true);
        }
        void Draw(Point point) {
            double dx=point.X-61,dy=point.Y-61;
            hue=(Math.Atan2(dy,dx)/(2*Math.PI)+1)%1;
            sat=Math.Min(1,Math.Sqrt(dx*dx+dy*dy)/60);
            WheelValue();
        }
        wheel.MouseLeftButtonDown+=(_,e)=>{wheel.CaptureMouse();Draw(e.GetPosition(wheel));};
        wheel.MouseMove+=(_,e)=>{if(wheel.IsMouseCaptured) Draw(e.GetPosition(wheel));};
        wheel.MouseLeftButtonUp+=(_,_)=>wheel.ReleaseMouseCapture();
        value.ValueChanged+=(_,_)=>WheelValue();
        for(int i=0;i<3;i++) {
            var box=rgb[i];box.MaxLength=3;box.Width=47;box.Padding=new(5);
            box.ToolTip=new[]{"Kırmızı","Yeşil","Mavi"}[i]+" (0–255)";
            box.TextChanged+=(_,_)=>{
                if(syncing) return;
                if(rgb.All(b=>byte.TryParse(b.Text,out _)))
                    Sync(Convert.ToHexString(rgb.Select(b=>byte.Parse(b.Text)).ToArray()),fromRgb:true);
                else Pending(true,"RGB değerleri 0–255 arasında olmalı.");
            };
            fields.Children.Add(box);fields.Children.Add(Space(5));
        }
        input.TextChanged+=(_,_)=>{
            if(syncing) return;
            if(input.Text.Length==6 && input.Text.All(Uri.IsHexDigit)) Sync(input.Text.ToUpperInvariant());
            else Pending(true,"Altı haneli renk kodu gir.");
        };
        void Apply(bool all) {
            if(warn.Visibility==Visibility.Visible || input.Text.Length!=6 || !input.Text.All(Uri.IsHexDigit)) return;
            string color=input.Text.ToUpperInvariant();
            if(!custom) ToHsv(color).CopyTo(Pad.Hsv,0);
            else if(all) {for(int i=0;i<Pad.Spec.Keys;i++) if(!Local.LedLocked(i)) Pad.Colors[i]=color;}
            else if(!Local.LedLocked(selected)) Pad.Colors[selected]=color;
            Edited();
        }
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter) Apply(false);};
        var title=Caption(custom?Position(selected)+" rengi"+(Local.Locked(selected)?"   ·   Atama kilitli":""):"Efekt rengi");
        var controls=Stack(Row(marker,Space(6),Text("#",13,Muted),Space(4),input),Space(6),
            Text("R            G            B",10,Muted,true),Space(3),fields,Space(5),value);
        var palette=new UniformGrid{Rows=1};
        foreach(var color in new[]{"F44E3B","FF9833","FFC941","CBF760","00FE2F","00BED0","1481FE","080CFE","975EFC","FE00E9","FFFFFF","000000"}) {
            var swatch=ActionButton("",()=>Sync(color),"#"+color,White,Line);
            swatch.Margin=new(2);swatch.Height=22;swatch.Padding=new(0);swatch.ToolTip="#"+color;
            palette.Children.Add(swatch);
        }
        Sync(custom?paintInk??hex:hex);
        var assign=ActionButton(custom?"Tuşa uygula":"Efekte uygula",()=>Apply(false));
        var pane=Stack(title,Space(8),Row(wheel,Space(20),controls),Space(9),palette,Space(7),warn);
        if(custom) {
            var brush=ActionButton(paintInk==null?"Fırçayı aç":"Fırçayı kapat",()=>{
                if(paintInk==null && (input.Text.Length!=6 || !input.Text.All(Uri.IsHexDigit))) return;
                paintInk=paintInk==null?input.Text.ToUpperInvariant():null;
                Render();
            },paintInk!=null?"#303B23":White,Blue);
            pane.Children.Add(EqualRow(brush,ActionButton("Tüm LED’lere uygula",()=>Apply(true))));
            if(paintInk==null) pane.Children.Add(assign);
            else pane.Children.Add(Stack(Space(6),Hint("Sol tıkla boya. Sağ tıkla rengi al.")));
        } else pane.Children.Add(assign);
        return pane;
    }

    private static Canvas Wheel()
    {
        var c=new Canvas{Width=122,Height=122,Cursor=Cursors.Cross,Background=Paint("#00000000")};
        var art=new DrawingGroup();
        using(var dc=art.Open()) {
            for(int i=0;i<256;i++) {
                double a=i*Math.PI/128;
                dc.DrawLine(new Pen(Paint("#"+FromHsv([(byte)i,255,255])),2.4),new Point(61,61),
                    new Point(61+60*Math.Cos(a),61+60*Math.Sin(a)));
            }
            dc.DrawEllipse(new RadialGradientBrush(Colors.White,Color.FromArgb(0,255,255,255)),null,new Point(61,61),61,61);
        }
        art.Freeze();
        At(c,new Image{Source=new DrawingImage(art),Clip=new EllipseGeometry(new Point(61,61),61,61)},0,0,122,122);
        return c;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using Path=System.Windows.Shapes.Path;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private const string Rail="#16191D", Panel="#191C21";
    private static LinearGradientBrush Gradient(string a,string b) => new(Paint(a).Color,Paint(b).Color,90);
    private static TextBlock Icon(string symbol,double size=16,string color=Blue)
    {
        var icon=Text(symbol,size,color);
        icon.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        icon.HorizontalAlignment=HorizontalAlignment.Center;
        icon.TextAlignment=TextAlignment.Center;
        return icon;
    }
    private static Viewbox StrokeIcon(string path,double size,string color,double stroke=1.7)
    {
        var grid=new Canvas{Width=24,Height=24};
        grid.Children.Add(new Path{Data=Geometry.Parse(path),Stroke=Paint(color),StrokeThickness=stroke,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
        return new Viewbox{Child=grid,Width=size,Height=size};
    }
    internal static DrawingImage Logo()
    {
        var drawing=new DrawingGroup();
        using(var ctx=drawing.Open()) {
            ctx.DrawRoundedRectangle(Paint(Blue),null,new Rect(0,0,36,36),10,10);
            ctx.DrawGeometry(Paint("#161C10"),null,Geometry.Parse(
                "M 8,8 H 20 L 16,16 H 6 Z M 23,8 H 30 L 26,16 H 19 Z M 10,20 H 17 L 13,28 H 6 Z M 20,20 H 30 L 27,28 H 16 Z"));
        }
        return new DrawingImage(drawing);
    }
    private static Border Dot(string color,double size=7)
    {
        var dot=Box(null,color,size/2); dot.Width=dot.Height=size;
        return dot;
    }
    private Border TitleBar()
    {
        var brand=Row(new Image{Source=Logo(),Width=32,Height=32},Space(11),Text("Starlit",18,Ink,true),Space(4),Text("Pad",18,Muted));
        brand.Children.Add(new Border {Background=Paint(Line),Height=24,Width=1,Margin=new(23,0,21,0)});
        brand.Children.Add(Dot(attachedId==null?Muted:"#67E5AE"));
        brand.Children.Add(Space(9));
        brand.Children.Add(Text(current?.Spec.Name??"Çevrimdışı",13,Ink,true));
        if(attachedId!=null) {brand.Children.Add(Space(8));brand.Children.Add(Text(Device.Writable?"USB · Yazma açık":"USB · Bağlı",11,Device.Writable?"#FFCB92":Muted,true));}
        Button ButtonFor(object content,string name,Action click,string bg=Rail,string? outline=null) {
            var b=ActionButton(content,click,bg,Ink,outline);
            b.Height=36; b.ToolTip=name; b.Padding=new(11,0,11,0);
            WindowChrome.SetIsHitTestVisibleInChrome(b,true);
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            return b;
        }
        Button Cmd(string glyph,string name,Action click) {
            var b=ButtonFor(Icon(glyph,11,Muted),name,click);
            b.Width=42;
            return b;
        }
        var tools=Row();
        if(current!=null) {
            var read=ButtonFor(StrokeIcon("M 20,9 A 8.4,8.4 0 1 0 20,16 M 20,4 V 9 H 15",18,Ink),
                "Cihazdan oku",async()=>await RefreshDevice(),White,Line);
            read.IsEnabled=!busy; tools.Children.Add(read);
            tools.Children.Add(Space(8));
            var open=ButtonFor(StrokeIcon("M 3,18 V 5 Q 3,4 4,4 H 9 L 11,7 H 19 Q 20,7 20,9 M 3,19 L 6,10 H 22 L 19,19 Z",17,Muted),
                "Dosya aç",OpenDraft,White,Line);
            open.IsEnabled=!busy;tools.Children.Add(open); tools.Children.Add(Space(7));
            var file=ButtonFor(StrokeIcon("M 12,3 V 15 M 7,10 L 12,15 L 17,10 M 4,15 V 20 H 20 V 15",17,Muted),
                "Dosyaya kaydet",SaveDraft,White,Line);
            file.IsEnabled=!busy;tools.Children.Add(file);tools.Children.Add(Space(12));
            var save=ButtonFor(Row(StrokeIcon("M 4,4 H 16 L 20,8 V 20 H 4 Z M 8,4 V 10 H 15 V 4 M 8,20 V 14 H 16 V 20",17,Paper),
                Space(8),Text("Cihaza kaydet",13,Paper,true)),"Cihaza kaydet",async()=>await SaveToDevice(),Blue,"#D6FF83");
            save.IsEnabled=CanSaveDirect;
            save.ToolTip=busy?"İşlem sürüyor.":replug!=null?"Önce bağlantı testini bitir.":
                !Pad.Spec.Main?"Bu model yalnızca okunabilir.":!MatchesProfile?"Önce etkin profili cihazdan oku.":
                $"Desteklenen tüm değişiklikler cihaza yazılır. Doğrulamadan sonra yerel P{Pad.Active+1} ve son JSON güncellenir.";
            ToolTipService.SetShowOnDisabled(save,true);
            tools.Children.Add(save);
            tools.Children.Add(new Border{Height=19,Width=1,Background=Paint(Line),Margin=new(18,0,9,0)});
        }
        else {
            var open=ButtonFor("Taslak aç","Bilgisayardaki taslağı aç",OpenDraft,White,Line);
            open.IsEnabled=!busy;tools.Children.Add(open);tools.Children.Add(Space(12));
        }
        tools.Children.Add(Cmd("\uE921","Küçült",()=>Owner!.WindowState=WindowState.Minimized));
        tools.Children.Add(Cmd("\uE922","Büyüt veya geri yükle",()=>{
            if(Owner is Window w) w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        }));
        tools.Children.Add(Cmd("\uE8BB","Kapat",()=>Owner?.Close()));
        return new Border {Background=Paint(Rail),Height=62,Padding=new(25,0,7,0),BorderThickness=new(0,0,0,1),
            BorderBrush=Paint("#2B3037"),Child=ArrangeParts(tools,Dock.Right,brand)};
    }
    private static readonly string[] Paths=[
        "M 3,3 H 10 V 10 H 3 Z M 14,3 H 21 V 10 H 14 Z M 3,14 H 10 V 21 H 3 Z M 14,14 H 21 V 21 H 14 Z",
        "M 3,7 H 6 L 8,18 L 12,3 L 15,20 L 18,11 H 22",
        "M 8,16 C 8,13 5,13 5,9 A 7,7 0 1 1 19,9 C 19,13 16,13 16,16 Z M 9,19 H 15 M 11,22 H 13 M 10,9 L 12,11 L 14,9 M 12,11 V 16",
        "M 2,8 L 12,3 L 22,8 L 12,13 Z M 2,12 L 12,17 L 22,12 M 2,16 L 12,21 L 22,16",
        "M 5,5 H 19 V 19 H 5 Z M 9,9 H 15 V 15 H 9 Z M 9,2 V 5 M 15,2 V 5 M 9,19 V 22 M 15,19 V 22 M 2,9 H 5 M 2,15 H 5 M 19,9 H 22 M 19,15 H 22"
        ,"M 12,21 V 3 M 9,6 L 12,2 L 15,6 M 12,16 L 6,12 V 9 M 12,13 L 18,9 V 6 M 5,8 H 7 V 10 H 5 Z M 17,5 H 19 V 7 H 17 Z M 10,21 A 2,2 0 1 0 14,21 A 2,2 0 1 0 10,21",
        "M 3,4 H 21 V 20 H 3 Z M 3,10 H 21 M 10,10 V 20",
        "M 3,7 H 21 M 16,2 L 21,7 L 16,12 M 21,17 H 3 M 8,12 L 3,17 L 8,22"
    ];
    private Border Sidebar()
    {
        var menu=Stack();
        for(int i=0;i<tabs.Length;i++) {
            int id=i;
            bool active=id==tab || id==0 && tab is 8 or 9 || id==4 && tab is 10 or 13 or 15 or 16 || id==3 && tab is 11 or 12 || id==7 && tab==14;
            string fg=active?Blue:Muted;
            var name=Text(tabs[i],12,fg,active);name.TextAlignment=TextAlignment.Center;
            var b=ActionButton(Stack(StrokeIcon(Paths[i],21,fg),Space(4),name),()=>Go(id),
                active?"#283125":Rail,fg,active?"#394331":null);
            b.ToolTip=tabs[i]; b.Height=46; b.Padding=new(0); b.Margin=new(9,2,9,2);
            b.IsEnabled=current!=null || id is 5 or 6;
            System.Windows.Automation.AutomationProperties.SetName(b,tabs[i]);
            menu.Children.Add(b);
        }
        var v=Text("v"+Program.Version,11,"#8A949F",false,true);v.TextAlignment=TextAlignment.Center;
        return new Border{Background=Paint(Rail),BorderBrush=Paint("#2B3037"),BorderThickness=new(0,0,1,0),
            Width=98,Padding=new(0,10,0,10),Child=ArrangeParts(v,Dock.Bottom,menu)};
    }
    private StackPanel SelectionHeader(Binding binding)
    {
        var badge=Box(StrokeIcon(selected<16?"M 4,4 H 20 V 20 H 4 Z M 8,8 H 16 V 15 H 8 Z":
            "M 12,2 A 10,10 0 1 1 11.99,2 M 12,5 V 10",23,Blue),"#293523",11);
        badge.BorderBrush=Paint("#506436"); badge.BorderThickness=new(1,1,1,3);
        badge.Height=badge.Width=48;
        var currentValue=MatchesProfile && live!.Profile.Keys[selected]==binding;
        var name=Text(Position(selected),23,Ink,true);
        var header=Row(badge,Space(13),Stack(Text(selected<16?"TUŞ ATAMASI":"DÜĞME ATAMASI",10.5,Muted,true),Space(1),name));
        var label=Row(Dot(currentValue?"#70D8B7":Blue,6),Space(8),Text(currentValue?"Cihazda   ":"Taslakta   ",13,Muted));
        var value=Text(Display(binding),14,Ink,true); value.TextAlignment=TextAlignment.Right;
        var details=Stack(header,Space(12),ArrangeParts(label,Dock.Left,value));
        if(MatchesProfile && !currentValue) {
            var device=Text(live!.Profile.Keys[selected].Label,14,Muted);
            device.TextAlignment=TextAlignment.Right;
            details.Children.Add(Space(4));
            details.Children.Add(ArrangeParts(Row(Dot(Muted,6),Space(8),Text("Cihazda   ",13,Muted)),Dock.Left,device));
        }
        return details;
    }
    private static UIElement Backdrop()
    {
        var grid=new Grid{IsHitTestVisible=false,Background=new RadialGradientBrush(Paint("#293039").Color,Paint("#111418").Color){
            RadiusX=.70,RadiusY=.77,Center=new Point(.5,.46),GradientOrigin=new Point(.5,.46)}};
        var dots=new DrawingBrush(new GeometryDrawing(Paint("#42525A64"),null,new EllipseGeometry(new Point(1,1),.9,.9))){
            TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,21,21),
            ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,21,21)};
        grid.Children.Add(new Border{Background=dots});
        return grid;
    }
    private Grid Stage()
    {
        var stage=new Grid();
        stage.Children.Add(Backdrop());
        var profileName=Text(Pad.Name,13,Ink,true);
        profileName.MaxWidth=187;profileName.TextTrimming=TextTrimming.CharacterEllipsis;
        profileName.TextWrapping=TextWrapping.NoWrap; profileName.ToolTip=Pad.Name;
        var profile=Row(StrokeIcon(Paths[3],16,Muted),Space(7),profileName);
        var actions=Row();
        if(tab==0) {
            if(Pad.Spec.Main && !keyboardOpen) {
                var test=ActionButton("Donanım testleri",()=>Go(15));
                test.Padding=new(10,6,10,6);
                test.ToolTip="Üç düğmenin atamaları, fiziksel testler ve bağlantı karşılaştırması";
                actions.Children.Add(test);actions.Children.Add(Space(8));
            }
            var keyboard=ActionButton(keyboardOpen?"Klavyeyi kapat":"Klavye",()=>{
                keyboardOpen=!keyboardOpen;Render();
            },keyboardOpen?"#2D3925":White,keyboardOpen?Blue:Ink);
            keyboard.Padding=new(12,6,12,6);
            keyboard.ToolTip="Sanal klavye ve sürükleyerek atama";
            actions.Children.Add(keyboard);actions.Children.Add(Space(8));
        }
        if(tab is 0 or 8) {
            var tryButton=ActionButton(tab==8?"Atamalara dön":"Dene",()=>Go(tab==8?0:8),White,Blue);
            tryButton.ToolTip="Tuşun veya düğmenin işlevini çalıştırmadan incele";
            tryButton.Padding=new(13,6,13,6);
            actions.Children.Add(tryButton);
        } else if(tab>=9) {
            var back=ActionButton(tab is 10 or 13?"Cihaza dön":tab is 11 or 12?"Profillere dön":"Atamalara dön",()=>Go(tab is 10 or 13?4:tab is 11 or 12?3:0),White,Blue);
            back.Padding=new(12,6,12,6);
            actions.Children.Add(back);
        } else actions.Children.Add(profile);
        var heading=ArrangeParts(actions,Dock.Right,Text(tab switch {8=>"Dene",9=>"Hızlı atama",10=>"Sürüm",11=>"Düzenler",12=>"Bilgisayarda",13=>"Yön testi",_=>tabs[tab]},24,Ink,true));
        var header=new Border{Padding=new(26,18,26,7),Child=heading};
        UIElement pad=Workbench();
        if(keyboardOpen && tab==0) pad=ArrangeParts(VirtualKeyboard(),Dock.Bottom,pad);
        stage.Children.Add(ArrangeParts(header,Dock.Top,pad));
        return stage;
    }
}

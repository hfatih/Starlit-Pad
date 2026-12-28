using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using static StarlitPad.Ui;
using static StarlitPad.Catalog;

namespace StarlitPad;

internal partial class Editor
{
    private static T At<T>(Canvas canvas,T child,double x,double y,double width,double height) where T:FrameworkElement
    {
        child.Width=width; child.Height=height;
        Canvas.SetLeft(child,x); Canvas.SetTop(child,y);canvas.Children.Add(child);
        return child;
    }
    private static Border Bevel(string top,string bottom,string edge,double radius,double thickness=1) =>
        new(){Background=Gradient(top,bottom),BorderBrush=Paint(edge),BorderThickness=new(thickness),CornerRadius=new(radius)};
    private static DropShadowEffect Shadow(double depth,double blur,double opacity,string color="#000000") =>
        new(){Color=Paint(color).Color,Direction=270,ShadowDepth=depth,BlurRadius=blur,Opacity=opacity};
    private static TextBlock Centered(string value,double size,string color,bool bold=false,bool mono=false)
    {
        var t=Text(value,size,color,bold,mono);
        t.TextAlignment=TextAlignment.Center;
        t.TextTrimming=TextTrimming.CharacterEllipsis;
        t.TextWrapping=TextWrapping.NoWrap;
        return t;
    }
    private static Button Contact(UIElement face,Action? click,string label)
    {
        const string clear="#00000000";
        var b=ActionButton(face,click,clear,Ink,null);
        b.Focusable=click!=null;
        b.Padding=b.BorderThickness=new Thickness(0);
        b.ToolTip=label;
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        if(click==null) b.Cursor=System.Windows.Input.Cursors.Arrow;
        return b;
    }
    private UIElement Workbench()
    {
        if(Pad.Spec.Keys!=12 || Pad.Spec.Knobs!=3) return ModelWorkbench();
        var board=new Canvas{Width=564,Height=584};
        // K12HUBN3 çizimindeki üst bağlantı bölümü, üç enkoder ve ortalı 4 × 3 matris.
        At(board,Bevel("#24272D","#08090B","#090A0C",33,2),0,41,564,542).Effect=Shadow(15,36,.78);
        At(board,Bevel("#697078","#363B42","#111316",33,1.6),0,36,564,538);
        At(board,Bevel("#41474F","#272B30","#575E66",31),3,39,558,532);
        At(board,Bevel("#373C43","#24282E","#21252A",28),8,44,548,522);
        var panel=At(board,Bevel("#3D434B","#2B3037","#51565C",27),9,45,546,519);
        panel.Background=new LinearGradientBrush(new GradientStopCollection {
            new(Paint("#454B52").Color,0),new(Paint("#32383F").Color,.36),
            new(Paint("#30343B").Color,.77),new(Paint("#282E34").Color,1)},70);
        Hub(board);
        var inspect=Contact(Box(null,"#00000000",15),()=>Go(5),"USB bağlantılarını incele");
        At(board,inspect,92,3,380,111);
        for(int i=0;i<3;i++) Knob(board,16+3*i,100+i*182,178);
        for(int i=0;i<12;i++) At(board,Keycap(i),78+(i%4)*104,253+(i/4)*104,96,96);
        var view=new Viewbox {Child=board,Stretch=Stretch.Uniform,
            Margin=new(22,8,22,12),MaxWidth=808,MaxHeight=824};
        var note=Centered(tab switch {
            1=>"Bağlı makroyu açmak için bir tuş seç.",
            2=>Pad.Mode==5?"Rengini ayarlamak istediğin tuşu seç.":"Tuş rengini değiştirmek için Tuşa özel modunu seç.",
            3=>"Hazır düzenler yalnız açık tuşları değiştirir.",
            4=>"Kontrolü seçerek atamasına dön.",
            8=>"Tuşu, düğmeyi veya yönü seç. Komutlar çalıştırılmaz.",
            13=>"Test etmek istediğin düğmeyi seç.",
            9=>"Bir işlevi tuşa veya düğmeye sürükle.",
            10 or 11 or 12=>"Pad çizimi açık taslağı gösterir.",
            _=>"Sağ tıkla hızlı ata. Tekerlekle düğme yönünü seç."
        },12.5,"#A8B1BA");
        note.Margin=new(10,11,10,19);
        return tab==0 && keyboardOpen?view:ArrangeParts(tab==2?PreviewBar():note,Dock.Bottom,view);
    }
    private UIElement ModelWorkbench()
    {
        var spec=Pad.Spec;
        int rows=spec.Keys/spec.Columns,knobs=spec.Knobs;
        bool above=spec.Name.StartsWith("K6HUB",StringComparison.Ordinal);
        int cols=knobs==4?2:1;
        int side=above || knobs==0?0:cols*176;
        int height=Math.Max(rows*104,above?0:(knobs+cols-1)/cols*127);
        int width=Math.Max(above?360:0,spec.Columns*104);
        int top=above?138:0;
        var board=new Canvas{Width=width+side+66,Height=height+top+66};
        At(board,Bevel("#383F47","#14171B","#090A0C",31,2),0,8,board.Width,board.Height-8).Effect=Shadow(12,26,.7);
        At(board,Bevel("#41474F","#272B30","#5F6670",29),2,1,board.Width-4,board.Height-12);
        At(board,Bevel("#343941","#25292E","#202328",25),9,8,board.Width-18,board.Height-26);
        for(int i=0;i<spec.Keys;i++)
            At(board,Keycap(i),37+(width-104*spec.Columns)/2+(i%spec.Columns)*104,
                32+top+(height-rows*104)/2+(i/spec.Columns)*104,96,96);
        for(int i=0;i<knobs;i++) {
            int count=(knobs+cols-1)/cols;
            int cx=above?33+width/2-88+176*i:33+width+88+176*(i%cols);
            int cy=above?77:84+(height-count*127)/2+(i/cols)*127;
            Knob(board,16+i*3,cx,cy);
        }
        var view=new Viewbox{Child=board,Margin=new(33),Stretch=Stretch.Uniform,MaxWidth=910,MaxHeight=730};
        var note=Centered($"{spec.Name}   ·   {spec.Keys} tuş   ·   {spec.Knobs} düğme   ·   Taslak",13,Muted);
        note.Margin=new(0,6,0,18);
        return tab==2?ArrangeParts(PreviewBar(),Dock.Bottom,view):ArrangeParts(note,Dock.Bottom,view);
    }
    private static void Hub(Canvas board)
    {
        At(board,Bevel("#505760","#171A1F","#15181B",24,1.5),90,1,384,119).Effect=Shadow(6,11,.54);
        At(board,Bevel("#4F555D","#272C32","#666C72",22),92,3,380,111);
        At(board,Bevel("#21252A","#363A41","#2B3036",6),174,0,216,15);
        At(board,Bevel("#42474C","#3C4148","#565D64",3),178,0,208,11);
        for(int i=0;i<3;i++) {
            int x=124+i*54;
            At(board,Bevel("#15171B","#535963","#202329",5),x,29,28,64);
            At(board,Bevel("#E4E8EF","#878D97","#090B0E",4),x+2,31,24,59);
            At(board,Bevel("#0B1016","#11161B","#313940",2),x+5,34,18,53);
            At(board,Bevel("#589BF8","#2362AC","#305380",1),x+6,37,6,47);
            for(int y=41;y<=76;y+=11) At(board,Box(null,"#6E7176",1),x+17,y,3,5);
        }
        At(board,Bevel("#181B20","#363B42","#555B64",7),270,29,176,64);
        At(board,Bevel("#D6DCE2","#6D737D","#07090B",10),278,38,18,46);
        At(board,Bevel("#080A0E","#22282E","#35393B",6),281,41,12,40);
        At(board,Box(null,"#778088",1),286,45,2,32);
        At(board,Bevel("#05070A","#15181B","#42474E",4),306,39,130,16);
        At(board,Bevel("#0B0C0F","#171B21","#4E535C",3),337,62,69,8);
        At(board,Box(null,"#1B1F23",2),361,76,21,15);
    }
    private void SelectKey(int id)
    {
        if(tab==2?Local.LedLocked(id):Local.Locked(id)) return;
        if(tab==2 && !ShowStripes && Pad.Mode==5 && paintInk!=null && id<Pad.Spec.Keys) {PaintKey(id);return;}
        selected=id;
        if(tab is 8 or 9 || tab==13 && id>=16) {Render();return;}
        if(tab==2) phase=0;
        if(tab==1 && Pad.Keys[id].Type==96 && !Local.Reserved(Pad.Keys[id].A)) macro=Pad.Keys[id].A;
        else if(tab!=2 || id>=16) tab=0;
        Render();
    }
    private Binding? dragging;
    private void EnableDrag(Button button,Func<Binding> value)
    {
        Point? origin=null;
        button.PreviewMouseLeftButtonDown+=(_,e)=>origin=e.GetPosition(button);
        button.PreviewMouseLeftButtonUp+=(_,_)=>origin=null;
        button.PreviewMouseMove+=(_,e)=>{
            if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed || origin is not Point start ||
                (e.GetPosition(button)-start).Length<6) return;
            origin=null;
            button.ReleaseMouseCapture();
            dragging=value();
            try { DragDrop.DoDragDrop(button,new DataObject("StarlitPad.Binding",Display(dragging)),DragDropEffects.Copy); }
            finally { dragging=null; }
        };
    }
    private void AcceptDrop(Button button,int id)
    {
        if(tab is not (0 or 9) || Local.Locked(id)) return;
        QuickAccess(button,id);
        button.AllowDrop=true;
        button.DragOver+=(_,e)=>{
            e.Effects=dragging!=null && e.Data.GetDataPresent("StarlitPad.Binding")?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;
        };
        button.Drop+=(_,e)=>{
            if(!e.Data.GetDataPresent("StarlitPad.Binding") || dragging is not Binding item ||
                Local.Locked(id) || !SingleKey.Assignable(item) || busy) return;
            e.Handled=AssignQuick(id,item);
        };
    }
    private Button Keycap(int id)
    {
        bool locked=Local.Locked(id);
        bool ledOnly=locked && !Local.LedLocked(id);
        bool enabled=!locked || ledOnly && tab==2;
        bool active=enabled && !ShowStripes && (selected==id && tab is 0 or 2 or 8 or 9 || tab==1 && Pad.Keys[id].Type==96 && Pad.Keys[id].A==macro);
        var binding=Pad.Keys[id];
        bool changed=!locked && MatchesProfile && live!.Profile.Keys[id]!=binding;
        var surface=new Canvas{Width=96,Height=96};
        var basePlate=At(surface,Bevel("#101215","#181A1E","#090A0C",12,1.3),0,0,96,96);
        basePlate.Effect=Shadow(3,5,.75);
        At(surface,Bevel(active?"#E4FFAC":"#616870",active?"#678831":"#171A1E",active?"#CDF66E":"#08090C",11),2,1,92,92);
        At(surface,Bevel(active?"#B5D958":"#464B54",active?"#95B63F":"#252A30",active?"#B1D854":"#20252A",10),5,4,86,85);
        var top=At(surface,Bevel(active?"#DBFF83":locked?"#292C31":"#4B5159",
            active?"#BBE854":locked?"#25282D":"#383D45",active?"#F0FFB8":locked?"#35383E":"#676F79",9),7,4,82,80);
        top.BorderBrush=Gradient(active?"#F5FFBF":"#757D85",active?"#B8E358":"#33373E");
        At(surface,Text($"{id+1:00}",10.5,active?"#4B5A27":locked?"#8A929A":"#ADB6BF",false,true),15,10,24,16);
        if(changed) At(surface,Dot(active?"#3F5220":Blue,6),72,14,6,6);
        string ink=active?"#19220F":"#F3F6F9";
        string label=locked?Local.KeyLabel+" · Atama kilitli"+(ledOnly?" · RGB açık":""):Display(binding);
        if(locked) {
            string fg=active?ink:"#B0B5BA";
            At(surface,StrokeIcon("M 6,10 H 18 V 20 H 6 Z M 8,10 V 7 A 4,4 0 0 1 16,7 V 10 M 12,14 V 16",24,fg),36,27,24,24);
            At(surface,Centered(ledOnly && tab==2?"Yalnız RGB":Local.KeyLabel,12,fg,true),9,52,78,18);
            if(!ledOnly) return Contact(surface,null,Position(id)+" · "+label);
        } else if(label.StartsWith("Num ") && label.Length==5) {
            At(surface,Centered(label[4..],29,ink,true),9,22,78,38);
            At(surface,Centered("NUM",9.5,active?"#47572A":"#BBC1CB",true,true),9,59,78,15);
        } else {
            bool empty=binding.Type==96 && Pad.Macros[binding.A].Count==0;
            var caption=Centered(label,label.Length<5?21:label.Length<=8?15:12.5,ink,true);
            caption.TextWrapping=TextWrapping.Wrap;
            At(surface,new Grid{Children={caption}},11,empty?21:25,74,empty?34:46);
            if(empty) At(surface,Centered("Boş",10,active?"#3F521C":"#F0C877"),9,55,78,17);
        }
        var led=At(surface,Box(null,Pad.Mode==5?"#"+Pad.Colors[id]:Pad.Mode==0?"#15191E":
            Pad.SingleColor==true?"#"+FromHsv(Pad.Hsv):"#E1E6ED",2),36,86,24,3);
        led.Opacity=Pad.Mode==0?0:.22+.195*Pad.Brightness;
        if(tab==2) {
            var halo=At(surface,new Border{CornerRadius=new(11),BorderThickness=new(2.4),
                IsHitTestVisible=false,Effect=Shadow(0,10,.96)},1,1,94,94);
            leds[id]=(led,halo);
        } else led.Effect=Shadow(0,6,.8,led.Background.ToString());
        var b=Contact(surface,enabled?()=>SelectKey(id):null,Position(id)+" · "+label+(tab==2 && !ShowStripes && Pad.Mode==5?" · #"+Pad.Colors[id]:""));
        if(!enabled) return b;
        AcceptDrop(b,id);
        if(tab==2 && !ShowStripes && Pad.Mode==5) b.PreviewMouseRightButtonDown+=(_,e)=>{
            if(hexBox!=null) {hexBox.Text=Pad.Colors[id];e.Handled=true;}
        };
        b.MouseEnter+=(_,_)=>top.BorderBrush=Paint(active?"#FFFCD9":Blue);
        b.MouseLeave+=(_,_)=>top.BorderBrush=Gradient(active?"#F5FFBF":"#757D85",active?"#B8E358":"#33373E");
        return b;
    }
    private void Knob(Canvas board,int start,int cx,int cy)
    {
        void Rotate(int offset,int x,bool left) {
            int id=DialIndex(start+offset);
            bool active=selected==id && tab is 0 or 8 or 9 or 13;
            var arrow=StrokeIcon("M 4,11 A 8,8 0 1 1 16,19 M 1,7 L 4,12 L 9,9",23,active?Paper:"#DBE0E7",2.2);
            if(!left) arrow.LayoutTransform=new ScaleTransform(-1,1);
            var bg=Box(arrow,active?Blue:"#00000000",18,6);
            var b=Contact(bg,()=>SelectKey(id),Position(id)+" · "+Display(Pad.Keys[id]));
            b.MouseEnter+=(_,_)=>bg.Background=Paint(active?Blue:"#49535D");
            b.MouseLeave+=(_,_)=>bg.Background=Paint(active?Blue:"#00000000");
            AcceptDrop(b,id);
            At(board,b,x-18,cy-18,36,36);
        }
        Rotate(1,cx-65,true);Rotate(2,cx+65,false);
        bool active=selected==start && tab is 0 or 8 or 9 or 13;
        var dial=new Canvas{Width=86,Height=86};
        Ellipse Circle(double rad,Brush fill,string outline) => At(dial,
            new Ellipse{Fill=fill,Stroke=Paint(outline),StrokeThickness=1},43-rad,43-rad,2*rad,2*rad);
        Circle(42,Gradient("#0C0E10","#050607"),"#171A1E").Effect=Shadow(5,9,.64);
        Circle(40,Gradient("#707881","#191C20"),active?Blue:"#0B0D11");
        for(int j=0;j<48;j++) {
            double angle=j*Math.PI/24;
            At(dial,new Rectangle{Fill=Paint("#181B20"),RenderTransformOrigin=new(.5,.5),
                RenderTransform=new RotateTransform(j*7.5)},42+37*Math.Sin(angle),40-37*Math.Cos(angle),2,6);
        }
        Circle(35,Gradient("#70767F","#14171C"),"#14181C");
        var cap=Circle(33.5,new RadialGradientBrush(Paint("#545C64").Color,Paint("#242931").Color){
            Center=new Point(.5,.25),GradientOrigin=new Point(.45,.1),RadiusX=.85,RadiusY=.8},active?Blue:"#646B72");
        At(dial,Box(null,active?Blue:"#E2E8EE",1.8),41.3,11,3.4,11);
        var key=Pad.Keys[start];
        string symbol=key.Type==48?(key.A+key.B*256) switch {
            205=>"M 4,5 L 14,12 L 4,19 Z M 17,5 V 19 M 21,5 V 19",
            404=>"M 3,4 H 21 V 17 H 3 Z M 12,17 V 20 M 8,21 H 16",
            226=>"M 3,9 H 7 L 12,5 V 19 L 7,15 H 3 Z M 16,9 L 22,15 M 22,9 L 16,15",
            551=>"M 20,10 A 8.5,8.5 0 1 0 20,15 M 20,4 V 10 H 14",
            _=>""}:"";
        FrameworkElement face=symbol!=""?StrokeIcon(symbol,22,active?Blue:Ink,1.9):
            Centered(((start-16)/3+1).ToString(),17,active?Blue:Ink,true,true);
        At(dial,face,32,34,22,22);
        var press=Contact(dial,()=>SelectKey(start),Position(start)+" · "+Display(key));
        AcceptDrop(press,start);
        press.PreviewMouseWheel+=(_,e)=>{
            if(tab is not (0 or 8 or 9 or 13) || e.Delta==0) return;
            e.Handled=true;
            SelectKey(DialIndex(start+(e.Delta>0?2:1)));
        };
        press.MouseEnter+=(_,_)=>cap.Stroke=Paint(Blue);
        press.MouseLeave+=(_,_)=>cap.Stroke=Paint(active?Blue:"#646B72");
        At(board,press,cx-43,cy-43,86,86);
        bool inGroup=selected>=start && selected<=start+2 && tab is 0 or 8 or 9 or 13;
        int target=inGroup?selected:start;
        string label=Display(tab==13 && MatchesProfile?live!.Profile.Keys[target]:Pad.Keys[target]);
        if(MatchesProfile && Enumerable.Range(start,3).Any(i=>Pad.Keys[i]!=live!.Profile.Keys[i])) label="◆  "+label;
        At(board,Centered(label,12,inGroup?Blue:"#DBDFE5",true),cx-83,cy+47,166,21);
    }
}

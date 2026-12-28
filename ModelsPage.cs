using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private string[] connected=[];
    private string modelChoice=PadModel.MainId;
    private string modelSearch="";
    private bool references;
    private void RefreshModels()
    {
        try {connected=UsbTree.Connected();}
        catch(IOException) {connected=[];}
        if(current!=null) modelChoice=Pad.Spec.Id;
        else modelChoice=PadModel.All.FirstOrDefault(m=>connected.Contains(m.Id))?.Id??PadModel.MainId;
        references=false;modelSearch="";
    }
    private static Profile ExampleLayout()
    {
        var profile=PadModel.Primary.Empty();
        var rules=LocalSettings.Current;
        profile.Name="Örnek düzen";
        byte[] commands=[29,28,6,25,4,9,22,19,17,18,23,26];
        string[] colors=["C0F261","A0EA78","76E29A","55D7BB",
                         "62D5F5","73B8FF","909BFF","BA90F9",
                         "FC8DAA","FF9F77","FFC268","FFE184"];
        for(int i=0;i<commands.Length;i++) {
            if(!rules.Locked(i)) profile.Keys[i]=new(32,1,commands[i],0);
            if(!rules.LedLocked(i)) profile.Colors[i]=colors[i];
        }
        int[] media=[226,233,234,205,181,182,551,549,548];
        for(int i=0;i<media.Length;i++)
            profile.Keys[16+i]=new(48,(byte)media[i],(byte)(media[i]>>8),0);
        rules.CheckDraft(profile,null);
        return profile;
    }
    private void StartModel(PadModel model,bool example=false)
    {
        if(busy || !ConfirmDiscard()) return;
        DetachPad();reconnect=false;
        if(example && model.Main) LoadProfile(ExampleLayout(),"Örnek düzen   ·   Çevrimdışı");
        else LoadProfile(model.Empty(),"Yeni taslak   ·   "+model.Name);
        Render();
    }
    private static Viewbox SmallLayout(PadModel m)
    {
        int w=Math.Max(m.Columns*28,m.Knobs*38),h=m.Keys/m.Columns*28;
        var board=new Canvas{Width=w+28,Height=h+(m.Knobs==0?26:66)};
        At(board,Bevel("#424851","#282D34","#656C73",14),0,0,board.Width,board.Height);
        for(int j=0;j<m.Knobs;j++) {
            int x=(int)board.Width/2-m.Knobs*19+j*38+4;
            At(board,Bevel("#707983","#171A20","#111419",15),x,11,30,30);
            At(board,Box(null,Blue,2),x+14,13,2,7);
        }
        for(int j=0;j<m.Keys;j++) {
            int x=(int)(board.Width-m.Columns*28)/2+j%m.Columns*28+1;
            int y=(m.Knobs==0?13:53)+j/m.Columns*28;
            At(board,Bevel("#565E68","#363D45","#15191E",4),x,y,26,26);
            At(board,Box(null,Blue,1),x+9,y+21,8,1.6);
        }
        return new Viewbox{Child=board,Height=150,Margin=new(15,17,15,18)};
    }
    private UIElement ModelsPage()
    {
        var search=new TextBox{Text=modelSearch,Padding=new(10,7,10,7),MaxLength=60,FontSize=14,
            ToolTip="Model adı veya USB kimliğiyle ara"};
        var list=Stack();
        var scroller=Scroll(list);
        var side=new ContentControl();
        var title=Text("Modeller",24,Ink,true);
        var refresh=ActionButton("USB’yi tara",()=>Go(6),White,Blue);
        var pads=ActionButton("Makro padler   ·   "+PadModel.All.Length,null);
        var others=ActionButton("Diğer kayıtlar   ·   "+PadModel.Other.Length,null);
        var bar=EqualRow(pads,others);
        void Draw() {
            list.Children.Clear();
            scroller.ScrollToTop();
            pads.Foreground=Paint(references?Muted:Blue);others.Foreground=Paint(references?Blue:Muted);
            pads.BorderBrush=Paint(references?Line:"#799B49");others.BorderBrush=Paint(references?"#799B49":Line);
            var buttons=new List<(Button Button,string Id)>();
            bool Match(string name,string id)=>name.Contains(modelSearch,StringComparison.OrdinalIgnoreCase) ||
                id.Replace(":","").Contains(modelSearch.Replace(":","").Replace("_",""),StringComparison.OrdinalIgnoreCase);
            void Select(string id) {
                modelChoice=id;
                foreach(var (button,code) in buttons) {
                    button.Background=Paint(code==id?"#263021":"#1B1F24");
                    button.BorderBrush=Paint(code==id?"#799B49":"#2D333B");
                }
                var m=PadModel.All.SingleOrDefault(x=>x.Id==id);
                bool found=connected.Contains(id);
                if(m==null) {
                    var item=PadModel.Other.Single(x=>x.Id==id);
                    side.Content=Stack(Title(item.Name),Space(8),Text(id,14,Blue,true,true),Rule(),
                        Text($"{item.Positions} konum   ·   {item.Lights} ışık kaydı",14,Ink,true),Space(),
                        Hint("SDTech paketindeki yerleşim bilgisi. Bu kayıt için USB ayar komutları ve düzenleyici açık değil."),Space(),
                        Hint("USB kimliği başka bir ürün tarafından da kullanılabilir."));
                    return;
                }
                var details=Stack(Title(m.Name),Space(7),Text(id,13,Blue,true,true),
                    SmallLayout(m),Centered($"{m.Columns} × {m.Keys/m.Columns} tuş   /   {m.Knobs} düğme",14,Ink,true),
                    Rule(),Text(found?"USB kimliği bulundu":"Çevrimdışı düzen",14,found?Blue:Muted,true),
                    Space(7),Hint(m.Main?"Atama, RGB ve makro yazımı ancak cihazdan okuma ve ayrı onayla açılır.":
                    "Tuşlar, ışıklar ve makrolar taslakta düzenlenebilir. USB okuma deneysel. Cihaza yazma kapalı."),
                    Space(14));
                if(found) {
                    details.Children.Add(Primary("Cihazdan oku",async()=>await RefreshDevice(m)));
                    details.Children.Add(Space(8));
                }
                details.Children.Add(ActionButton("Yeni taslak oluştur",()=>StartModel(m)));
                if(m.Main) {
                    details.Children.Add(Space(8));
                    details.Children.Add(ActionButton("Örnek düzeni aç",()=>StartModel(m,true),White,Blue));
                }
                details.Children.Add(Stack(Rule(),Caption("Düğme yönleri"),Space(6),
                    Hint(m.Knobs==0?"Bu modelde çevirmeli düğme yok.":m.Swap?
                        "SDTech bu modelde sol ve sağ hareketleri ters sırada saklıyor. Okunurken düzeltilir.":
                        "Her düğmenin basma, sola ve sağa çevirme atamaları ayrıdır.")));
                side.Content=details;
            }
            void Add(string id,string label,string desc) {
                bool present=connected.Contains(id);
                var meta=Text(id,12,Muted,false,true);
                var content=ArrangeParts(Row(Dot(present?"#6CE0B9":"#505860"),Space(13)),Dock.Left,
                    ArrangeParts(meta,Dock.Right,Stack(Text(label,14,Ink,true),Space(2),Text(desc,12,Muted))));
                var b=ActionButton(content,()=>Select(id));
                b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new(14,9,14,9);
                b.Margin=new(0,0,4,6);
                System.Windows.Automation.AutomationProperties.SetName(b,label+" "+id);
                list.Children.Add(b);buttons.Add((b,id));
            }
            if(references) {
                foreach(var m in PadModel.Other.Where(m=>Match(m.Name,m.Id)).OrderByDescending(m=>connected.Contains(m.Id)))
                    Add(m.Id,m.Name,$"{m.Positions} konum   ·   Yalnız katalog");
            } else {
                foreach(var m in PadModel.All.Where(m=>Match(m.Name,m.Id)).OrderByDescending(m=>connected.Contains(m.Id))
                    .ThenByDescending(m=>m.Main).ThenBy(m=>m.Keys).ThenBy(m=>m.Knobs))
                    Add(m.Id,m.Name,$"{m.Keys} tuş   ·   {m.Knobs} düğme"+(m.Main?"   ·   Okuma ve yazma":"   ·   Okuma ve taslak"));
            }
            if(buttons.Count==0) {list.Children.Add(Hint("Bu aramada eşleşen model yok."));side.Content=null;return;}
            Select(buttons.Any(b=>b.Id==modelChoice)?modelChoice:buttons[0].Id);
        }
        search.TextChanged+=(_,_)=>{modelSearch=search.Text.Trim();Draw();};
        pads.Click+=(_,_)=>{references=false;search.Clear();Draw();};
        others.Click+=(_,_)=>{references=true;search.Clear();Draw();};
        Draw();
        var top=Stack(ArrangeParts(refresh,Dock.Right,title),Space(13),bar,Space(11),
            ArrangeParts(Row(Text("Model veya USB kimliği",13,Muted),Space(12)),Dock.Left,search),Space(13));
        return SplitView(ArrangeParts(top,Dock.Top,scroller),side);
    }
}

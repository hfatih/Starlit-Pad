using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using static StarlitPad.Ui;
using static StarlitPad.Catalog;

namespace StarlitPad;

internal partial class Editor
{
    private string quickLanguage="Türkçe",quickQuery="";
    private static Binding? Chord(int code,int mask)
    {
        if(mask is <0 or >255 || code is <0 or >255) return null;
        if(code is >=224 and <=231) { mask|=1<<(code-224);code=0; }
        var b=new Binding(32,(byte)mask,(byte)code,0);
        return SingleKey.Supported(b)?b:null;
    }
    private bool AssignQuick(int index,Binding next)
    {
        if(busy || !Pad.Spec.Targets.Contains(index) || Local.Locked(index) ||
            !SingleKey.Assignable(next) || next.Type==96 && Local.Reserved(next.A)) return false;
        selected=index;
        if(Pad.Keys[index]!=next) {Pad.Keys[index]=next;dirty=true;}
        status=Position(index)+"   ·   "+Display(next)+"   ·   Taslak";
        Render();return true;
    }
    private void QuickAccess(Button button,int index)
    {
        if(tab is not (0 or 9) || Local.Locked(index)) return;
        button.PreviewMouseRightButtonDown+=(_,e)=>{
            if(busy) return;
            e.Handled=true;selected=index;Go(9);
        };
    }
    private UIElement ChordField()
    {
        var field=new TextBox{Text="Tıkla ve kısayolu tuşla",IsReadOnly=true,IsReadOnlyCaretVisible=false,
            IsUndoEnabled=false,ContextMenu=null,Padding=new(7,9,7,9),FontSize=13,Focusable=true};
        var accept=ActionButton("Uygula",null,White,Blue);
        accept.IsEnabled=false;
        Binding? pending=null;
        field.GotKeyboardFocus+=(_,_)=>field.Text=pending?.Label??"Tuş bekleniyor…";
        field.LostKeyboardFocus+=(_,_)=>field.Text=pending?.Label??"Tıkla ve kısayolu tuşla";
        field.PreviewKeyDown+=(_,e)=>{
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Tab && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift) return;
            e.Handled=true;
            if(e.IsRepeat) return;
            int mask=0;
            Key[] mods=[Key.LeftCtrl,Key.LeftShift,Key.LeftAlt,Key.LWin,Key.RightCtrl,Key.RightShift,Key.RightAlt,Key.RWin];
            for(int i=0;i<mods.Length;i++) if(Keyboard.IsKeyDown(mods[i])) mask|=1<<i;
            var code=StepRecorder.KeyCode(key);
            pending=code==0?null:Chord(code,mask);
            field.Text=pending?.Label??"Desteklenmeyen tuş";
            accept.IsEnabled=pending!=null;
            pendingInput=()=>pending!=null && AssignQuick(selected,pending);
        };
        field.PreviewKeyUp+=(_,e)=>e.Handled=true;
        accept.Click+=(_,_)=>{if(pending!=null) AssignQuick(selected,pending);};
        return ArrangeParts(Row(Space(6),accept),Dock.Right,field);
    }
    private static IEnumerable<(int Id,Binding Item,string Name)> Commands(LocalSettings local,bool main=true)
    {
        int[] media=[233,234,226,205,183,182,181,387,547,551,550,549,548,554,545,402,404,394,112,111];
        for(int i=0;i<media.Length;i++) {
            int code=media[i];
            yield return (i<18?60001+i:60030+i-18,new(48,(byte)code,(byte)(code>>8),0),Media[code]);
        }
        int id=70001;
        foreach(byte code in new byte[]{1,4,2,16,8}) yield return(id++,new(16,code,0,0),MouseKeys[code]);
        id=80001;
        foreach(var (code,name) in Shortcuts) yield return (id++,new(32,1,code,0),name);
        if(main) foreach(var (code,name) in LocalShortcuts)
            yield return(0,new(32,1,code,0),name);
        id=80010;
        foreach(var (code,name) in Power) yield return (id++,new(64,code,0,0),name);
        id=80020;
        var actions=main?PadKeys:OtherPadKeys;
        foreach(byte code in main?new byte[]{0,1,2,3,4,5,6,19}:new byte[]{0,3,5,6,4,1,2,19})
            yield return(code==19?80040:id++,new(31,code,0,0),actions[code]);
        for(byte i=0;i<16;i++) if(!local.Reserved(i)) yield return(0,new(96,i,1,0),"M"+i);
        foreach(var (code,name) in Keys.Where(k=>k.Key is >0 and <=101)) yield return(0,new(32,0,code,0),name);
        foreach(var (mask,name) in Mods) yield return(0,new(32,(byte)mask,0,0),name);
    }

    private StackPanel QuickPanel()
    {
        var search=new TextBox{Text=quickQuery,MaxLength=64,Padding=new(8),FontSize=14,ToolTip="Türkçe ad, seçili dil veya tuş adı"};
        string[] names=["Türkçe",..Library.Languages.Keys];
        int language=Math.Max(0,Array.IndexOf(names,quickLanguage));
        var list=Stack();
        var count=Caption("");
        var all=Commands(Local,Pad.Spec.Main).ToArray();
        var scroller=Scroll(list);scroller.MaxHeight=316;
        void Draw()
        {
            list.Children.Clear();
            var term=quickQuery.Trim();
            int shown=0;
            var labels=Library.Languages.GetValueOrDefault(quickLanguage);
            foreach(var (id,item,name) in all) {
                string? translated=labels?.GetValueOrDefault(id.ToString());
                if(translated is not {Length:>0 and <80} || translated.Any(char.IsControl)) translated=null;
                var text=translated??name;
                string detail=item.Type==96?MacroName(item.A):item.Type==32 && (id!=0 || item.A==1 && LocalShortcuts.ContainsKey(item.B))?Display(item):
                    translated!=null && name!=text?name:"";
                if(term.Length>0 && !(text+" "+name+" "+Display(item)+" "+detail).Contains(term,StringComparison.OrdinalIgnoreCase) &&
                    !(text+" "+name+" "+Display(item)+" "+detail).Contains(term,StringComparison.CurrentCultureIgnoreCase)) continue;
                bool active=Pad.Keys[selected]==item;
                var label=Text(text,13,active?Blue:Ink,true);
                var content=Stack(label);
                if(detail!="") content.Children.Add(Text(detail,12,Muted));
                var button=ActionButton(content,()=>AssignQuick(selected,item),active?"#303B23":White,Ink,active?"#728D40":Line);
                button.HorizontalContentAlignment=HorizontalAlignment.Left;button.Padding=new(10,6,10,6);
                button.Margin=new(0,0,4,4);
                button.ToolTip="Seçili hedefe uygula veya pad’e sürükle";
                System.Windows.Automation.AutomationProperties.SetName(button,name);
                EnableDrag(button,()=>item);
                list.Children.Add(button);shown++;
            }
            count.Text=$"{shown} işlev";
            if(shown==0) list.Children.Add(Hint("Eşleşme yok. Tuş adını veya kısayolu ara."));
            scroller.ScrollToTop();
        }
        search.TextChanged+=(_,_)=>{quickQuery=search.Text;Draw();};
        var picker=Pick(names,language,i=>{quickLanguage=names[i];Draw();});
        Draw();
        return Stack(SelectionHeader(Pad.Keys[selected]),Comparison(),Rule(),Caption("Kısayol yakala"),Space(6),
            ChordField(),Space(6),Hint("Yalnız bu alan odaktayken çalışır. Windows bazı kısayolları kendisi kullanır."),
            Rule(),ArrangeParts(count,Dock.Right,Caption("SDTech işlevlerini ara")),Space(6),search,
            Space(9),Caption("İşlev adlarının dili"),Space(5),picker,Space(10),scroller,
            Space(5),Hint("Tıkla veya hedefe sürükle. Yalnız taslak değişir."));
    }
}

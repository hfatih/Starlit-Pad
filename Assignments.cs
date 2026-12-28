using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Catalog;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private StackPanel Assignments()
    {
        var binding=Pad.Keys[selected];
        var panel=Stack(SelectionHeader(binding),Space(5));
        if(Local.Locked(selected)) {
            panel.Children.Add(Notice(Local.KeyLabel+" · Kilitli"));
            panel.Children.Add(Space(10));
            panel.Children.Add(Hint("Bu tuşun ataması korunuyor. Başka bir tuş seç."));
            return panel;
        }
        if(selected>=16)
        {
            int start=selected-(selected-16)%3;
            Button Switch(int i,string label) => ActionButton(label,()=>SelectKey(i),
                i==selected?"#334127":White,i==selected?Blue:Ink,i==selected?"#779640":Line);
            panel.Children.Add(EqualRow(Switch(DialIndex(start+1),"↶  Sol"),Switch(start,"Bas"),Switch(DialIndex(start+2),"Sağ  ↷")));
            panel.Children.Add(Space(4));
            if(Pad.Spec.Main) panel.Children.Add(ActionButton("Düğme yönlerini kontrol et",()=>OpenDials((start-16)/3),Panel,Blue,null));
        }
        panel.Children.Add(Comparison());
        if(binding.Type==96 && Pad.Macros[binding.A].Count==0)
        {
            panel.Children.Add(Space());
            panel.Children.Add(Notice($"M{binding.A} boş. Bir makro adımı ekle veya tuşa başka bir işlev ata."));
        }
        panel.Children.Add(Rule());
        int kind=binding.Type switch {48=>1,16=>2,64=>3,31=>4,96=>5,_=>0};
        var detail=Stack();
        var groupButtons=new List<Button>();
        Func<bool>? applySelection=null;
        void Changed()=>pendingInput=applySelection;
        Button ApplyButton(Action action) {
            var button=ActionButton("Seçimi uygula",action);
            button.ToolTip="Başka bir tuşa geçmeden önce seçimi düzenlemeye ekle. Üstteki Cihaza kaydet doğrudan yazar.";
            applySelection=()=>{
                if(!button.IsEnabled) return false;
                action();return true;
            };
            button.Height=43;
            return button;
        }
        void SetBinding(Binding b) {
            if(b==Pad.Keys[selected]) { status="Bu atama zaten seçili."; Render(); return; }
            if(Local.Locked(selected) || b.Type==96 && Local.Reserved(b.A)) return;
            Pad.Keys[selected]=b;
            Edited();
        }
        void ChangeKind(int group)
        {
            pendingInput=applySelection=null;
            detail.Children.Clear();
            for(int i=0;i<groupButtons.Count;i++) {
                var button=groupButtons[i];
                button.Background=Paint(group==i?"#303B26":White);
                button.BorderBrush=Paint(group==i?"#89AB49":Line);
                button.Foreground=Paint(group==i?Blue:Muted);
            }
            if(group==0)
            {
                var codes=Keys.Keys.Where(c=>c is >0 and <=101).ToList();
                codes.Insert(0,0);
                var key=Pick(codes.Select(c=>c==0?"Yalnız değiştirici":Keys[c]),binding.Type==32?codes.IndexOf(binding.B):-1);
                int mods=binding.Type==32?binding.A:0;
                var apply=ApplyButton(()=>SetBinding(new(32,(byte)mods,codes[key.SelectedIndex],0)));
                void Valid()=>apply.IsEnabled=key.SelectedIndex>0 || key.SelectedIndex==0 && mods!=0;
                CheckBox Toggle(int bit)
                {
                    var check=new CheckBox{ Foreground=Paint(Ink), Content=Mods[bit], IsChecked=(mods & bit)!=0,
                        Margin=new(2), FontSize=12, Cursor=System.Windows.Input.Cursors.Hand, VerticalContentAlignment=VerticalAlignment.Center };
                    check.Click+=(_,_)=>{mods=check.IsChecked==true?mods|bit:mods&~bit;Valid();Changed();};
                    return check;
                }
                Valid();
                key.SelectionChanged+=(_,_)=>{Valid();Changed();};
                detail.Children.Add(Stack(Caption("Tuş"),Space(5),key,Space(12),Caption("Değiştirici tuşlar"),
                    Space(5),EqualRow(Toggle(1),Toggle(2),Toggle(4),Toggle(8)),EqualRow(Toggle(16),Toggle(32),Toggle(64),Toggle(128)),Space(12),apply));
            }
            else if(group==1)
            {
                var codes=Media.Keys.ToList();
                var picker=Pick(Media.Values,binding.Type==48?codes.IndexOf(binding.A+binding.B*256):0);
                if(picker.SelectedIndex<0) picker.SelectedIndex=0;
                picker.SelectionChanged+=(_,_)=>Changed();
                detail.Children.Add(Stack(Caption("İşlev"),Space(5),picker,Space(18),ApplyButton(()=>{
                    int code=codes[picker.SelectedIndex]; SetBinding(new(48,(byte)code,(byte)(code>>8),0));
                })));
            }
            else if(group is 2 or 3 or 4)
            {
                var choices=new List<(string Label,Binding Value)>();
                if(group==2) foreach(var (code,name) in MouseKeys) choices.Add((name,new(16,code,0,0)));
                if(group==3) {
                    foreach(var (code,name) in Shortcuts)
                        choices.Add(($"{name}  ·  Ctrl + {Keys[code]}",new(32,1,code,0)));
                    if(Pad.Spec.Main) foreach(var (code,name) in LocalShortcuts)
                        choices.Add((name,new(32,1,code,0)));
                    foreach(var (code,name) in Power) choices.Add((name,new(64,code,0,0)));
                }
                if(group==4) foreach(var (code,name) in Pad.Spec.Main?PadKeys:OtherPadKeys) choices.Add((name,new(31,code,0,0)));
                var list=new List<Button>();
                int choice=choices.FindIndex(item=>item.Value==binding);
                var apply=ApplyButton(()=>SetBinding(choices[choice].Value));
                var warn=Hint("");
                void Choose(int index) {
                    choice=index;
                    for(int i=0;i<list.Count;i++) {
                        list[i].Background=Paint(i==choice?"#2D3B23":White);
                        list[i].Foreground=Paint(i==choice?Blue:Ink);
                        list[i].BorderBrush=Paint(i==choice?"#789B42":Line);
                    }
                    apply.IsEnabled=index>=0;
                    warn.Text=index<0?"":choices[index].Value switch {
                        {Type:32,A:1,B:75 or 78} when Pad.Spec.Main=>
                            choices[index].Value.Label+" Starlit Pad öndeyken kayıtlı taslağı açar. Başka uygulamalarda o uygulamanın kısayolu çalışır.",
                        {Type:64}=>"Fiziksel tuşa bastığında Windows güç ayarlarına göre oturum kesilebilir.",
                        {Type:31,A:19} when Pad.Spec.Main=>"Yalnız taslak. V101 bu komutu işlemiyor. Uygulama içinde geçiş için Kısayol → Sonraki yerel profil seç.",
                        {Type:31,A:19}=>"Bu model için yalnız taslak.",
                        {Type:31,A:var code} when Pad.Spec.Main=>$"V101   ·   1F {code:X2} 00 00   ·   Fiziksel test bekliyor.",
                        _=>""
                    };
                    warn.Visibility=warn.Text==""?Visibility.Collapsed:Visibility.Visible;
                }
                for(int i=0;i<choices.Count;i++) {
                    int index=i;
                    var item=ActionButton(choices[index].Label,()=>{Choose(index);Changed();});
                    item.Padding=new(4);item.Height=39;item.FontSize=12.5;item.Margin=new(2);
                    item.ToolTip="Seç veya doğrudan bir tuşa sürükle.";
                    EnableDrag(item,()=>choices[index].Value);
                    list.Add(item);
                }
                var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
                foreach(var b in list) grid.Children.Add(b);
                detail.Children.Add(Stack(Caption(new[]{"Fare düğmesi","Kısayollar ve güç","Pad işlevleri"}[group-2]),
                    Space(6),grid,Space(8),warn,Space(5),apply));
                Choose(choice);
            }
            else
            {
                var slots=Enumerable.Range(0,16).Where(i=>!Local.Reserved(i)).ToArray();
                if(slots.Length==0) {detail.Children.Add(Hint("Kullanılabilir yuva yok."));return;}
                var picker=Pick(slots.Select(MacroName),binding.Type==96?Math.Max(0,Array.IndexOf(slots,(int)binding.A)):0);
                var times=new TextBox{Text=(binding.Type==96?Math.Max(1,(int)binding.B):1).ToString(),Padding=new(7),MaxLength=3};
                int mode=binding.Type==96 && binding.C<=3?binding.C:0;
                var count=Stack(Space(8),Caption("Tekrar sayısı (1–255)"),Space(5),times);
                var run=Pick(["Belirli sayıda çalıştır","Tuşu bırakana kadar","Herhangi bir tuşa basana kadar","Aynı tuşa tekrar basana kadar"],mode);
                var apply=ApplyButton(()=>SetBinding(new(96,(byte)slots[picker.SelectedIndex],
                    run.SelectedIndex==0?byte.Parse(times.Text):(byte)1,(byte)run.SelectedIndex)));
                void Refresh() {
                    count.Visibility=run.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;
                    apply.IsEnabled=run.SelectedIndex!=0 || byte.TryParse(times.Text,out byte n) && n>0;
                }
                picker.SelectionChanged+=(_,_)=>Changed();
                run.SelectionChanged+=(_,_)=>{Refresh();Changed();};
                times.TextChanged+=(_,_)=>{Refresh();Changed();};Refresh();
                detail.Children.Add(Stack(Caption("Makro yuvası"),Space(5),picker,Space(10),
                    Caption("Çalıştırma biçimi"),Space(5),run,count,Space(15),apply,
                    Space(8),ActionButton("Makro adımlarını düzenle",()=>{macro=slots[picker.SelectedIndex]; Go(1);})));
            }
        }
        foreach(string label in new[]{"Tuşlar","Medya","Fare","Kısayol","Pad","Makro"}) {
            int group=groupButtons.Count;
            var button=ActionButton(label,()=>{
                ChangeKind(group);
                if(group!=kind && group is 1 or 5) Changed();
            });
            button.Height=39;
            button.Padding=new(0);button.FontSize=11.5;
            groupButtons.Add(button);
        }
        panel.Children.Add(Stack(Caption("Atama türü"),Space(7),EqualRow(groupButtons.ToArray()),Space(13),detail));
        ChangeKind(kind);
        panel.Children.Add(Stack(Space(10),ActionButton("Hızlı atama ve kısayol yakalama",()=>Go(9),White,Blue)));
        return panel;
    }

    private string MacroName(int i) => $"M{i}   ·   "+(Local.Reserved(i)?"Kilitli":Pad.Macros[i].Count==0?"Boş":$"{Pad.Macros[i].Count} adım");
    private StackPanel MacroEditor()
    {
        var steps=Pad.Macros[macro];
        var links=Pad.Spec.Targets.Where(i=>Pad.Keys[i].Type==96 && Pad.Keys[i].A==macro).Select(Position);
        var panel=Stack(
            EqualRow(ActionButton("SDTech’ten al",ImportMacros),ActionButton("Dışarı aktar",ExportMacros)),
            Space(10),Pick(Enumerable.Range(0,16).Select(MacroName),macro,i=>{macro=i; Render();}),
            Space(10),Hint(string.Join(", ",links.DefaultIfEmpty("Bir tuşa bağlı değil."))),Space(12));
        if(Local.Reserved(macro)) {
            panel.Children.Add(Notice("Bu makro yuvası yerel ayarlarda kilitli."));
            return panel;
        }
        var record=ActionButton("Makro kaydet",RecordSteps,White,Blue);
        record.IsEnabled=Pad.Steps-steps.Count<1008;
        var clear=ActionButton("Adımları temizle",()=>{
            if(MessageBox.Show(Owner!,$"M{macro} taslağındaki {steps.Count} adım silinsin mi? Cihaz değişmeyecek.",
                "Adımları temizle",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            steps.Clear();Edited();
        });
        clear.IsEnabled=steps.Count>0;
        panel.Children.Add(EqualRow(record,clear));
        panel.Children.Add(SaveControls(macro));
        if(MatchesProfile && Enumerable.Range(0,16).Count(i=>!Local.Reserved(i) &&
            !Pad.Macros[i].SequenceEqual(live!.Profile.Macros[i]))>1)
            panel.Children.Add(ActionButton("Değişen makroları incele",()=>Go(7),White,Blue));
        panel.Children.Add(Space(10));
        var codes=Keys.Keys.Where(c=>c>0 && (c<=101 || c>=224)).ToList();
        var choices=codes.Select(code=>new Step(2,true,code,0)).ToList();
        foreach(byte mouse in new byte[]{1,2,4,8,16}) choices.Add(new(3,true,mouse,0));
        choices.Add(new(4,false,255,0)); choices.Add(new(4,false,1,0));
        var act=Pick(["Bas ve bırak","Bas","Bırak"],0);
        var key=Pick(choices.Select(s=>s.Label),0,i=>{
            act.IsEnabled=choices[i].Type!=4;
            act.SelectedIndex=act.IsEnabled?0:2;
        });
        var delay=new TextBox { Text="80", MaxLength=5, Padding=new(6), FontSize=14 };
        var msg=Text("",12,"#FFC39B");
        msg.Visibility=Visibility.Collapsed;
        var add=ActionButton("Adım ekle",()=>{
            msg.Visibility=Visibility.Visible;
            if(!ushort.TryParse(delay.Text,out ushort ms)) {msg.Text="0 ile 65.535 ms arası bir sayı gir.";return;}
            if(Pad.Steps+(act.SelectedIndex==0?2:1)>1008) {msg.Text="Makro belleği dolu.";return;}
            var choice=choices[key.SelectedIndex];
            if(act.SelectedIndex==0) steps.Add(choice with {Down=true,Delay=35});
            steps.Add(choice with {Down=act.SelectedIndex==1,Delay=ms});
            Edited();
        });
        var duration=Text($"{steps.Sum(s=>s.Delay):N0} ms",12,Muted,true,true);
        panel.Children.Add(Stack(Caption("Klavye veya fare hareketi"),Space(5),EqualRow(key,act),Space(10),
            Caption("Adım sonrası bekleme (ms)"),Space(5),EqualRow(delay,add),msg,Rule(),
            ArrangeParts(duration,Dock.Right,
                Text($"Adımlar   ·   {steps.Count}",16,Ink,true)),Space(8)));
        if(steps.Count==0) panel.Children.Add(Hint($"M{macro} için kayıtlı adım yok."));
        for(int i=0;i<steps.Count;i++)
        {
            int index=i;
            var step=steps[i];
            var edit=new TextBox{Text=step.Delay.ToString(), Width=56,Padding=new(4), MaxLength=5,
                ToolTip="Adım sonrası bekleme süresi (ms)"};
            void ApplyDelay()
            {
                if(ushort.TryParse(edit.Text,out ushort value) && index<steps.Count && value!=steps[index].Delay)
                { steps[index]=step with { Delay=value }; dirty=true; status=""; duration.Text=$"{steps.Sum(s=>s.Delay):N0} ms"; refreshSteps?.Invoke(); }
                else if(index<steps.Count && !ushort.TryParse(edit.Text,out _)) edit.Text=steps[index].Delay.ToString();
            }
            edit.TextChanged+=(_,_)=>{ if(ushort.TryParse(edit.Text,out _)) ApplyDelay(); };
            edit.LostFocus+=(_,_)=>ApplyDelay();
            edit.KeyDown+=(_,e)=>{ if(e.Key==System.Windows.Input.Key.Enter){ ApplyDelay(); Render(); } };
            Button Move(int direction) {
                int next=index+direction;
                var move=ActionButton(Icon(direction<0?"\uE70E":"\uE70D",12,Muted),()=>{
                    if(next<0 || next>=steps.Count) return;
                    (steps[index],steps[next])=(steps[next],steps[index]);
                    Edited();
                },Panel,Ink,null);
                move.IsEnabled=next>=0 && next<steps.Count;
                move.Padding=new(5,5,5,5);move.Width=23;
                move.ToolTip=direction<0?"Adımı yukarı taşı":"Adımı aşağı taşı";
                System.Windows.Automation.AutomationProperties.SetName(move,move.ToolTip.ToString()!);
                return move;
            }
            var del=ActionButton("Sil",()=>{steps.RemoveAt(index); Edited();});
            var rowMenu=new ContextMenu();
            foreach(var (title,to) in new[]{("En başa taşı",0),("En sona taşı",steps.Count-1)}) {
                var move=new MenuItem { Header=title,IsEnabled=to!=index };
                move.Click+=(_,_)=>{var value=steps[index];steps.RemoveAt(index);steps.Insert(to,value); Edited();};
                rowMenu.Items.Add(move);
            }
            del.Padding=new(7,5,7,5);
            var row=ArrangeParts(Row(Move(-1),Move(1),Space(4),edit,Text(" ms  ",12,Muted),del),Dock.Right,
                Text($"{i+1}.  {step.Label}  ·  {(step.Type==4?"Kaydır":step.Down?"Bas":"Bırak")}",13.5,Ink,true));
            row.ContextMenu=rowMenu;row.ToolTip="İlk veya son sıraya taşımak için sağ tıkla.";
            panel.Children.Add(row);
            panel.Children.Add(Space(5));
        }
        return panel;
    }
}

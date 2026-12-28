using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private record Finding(string Title,string Detail,int Page,int Index);

    private List<Finding> InspectDraft()
    {
        var issues=new List<Finding>();
        foreach(int i in Pad.Spec.Targets.Where(i=>!Local.Locked(i))) {
            var key=Pad.Keys[i];
            if(key.Type==0 || key is {Type:32,A:0,B:0,C:0}) continue;
            string? problem=key switch {
                {Type:96} when Local.Reserved(key.A)=>$"M{key.A} bu bilgisayarda kilitli. Başka bir işlev seç.",
                {Type:31,A:19} when Pad.Spec.Main=>"Sonraki profil, V101’de yalnızca taslakta saklanır.",
                _ when !SingleKey.Assignable(key)=>"Atama kodu veya tekrar biçimi desteklenmiyor.",
                {Type:96} when Pad.Macros[key.A].Count==0=>$"M{key.A} boş. Adım ekle veya farklı bir işlev seç.",
                _=>null
            };
            if(problem!=null) issues.Add(new(Position(i),problem,0,i));
        }
        for(int m=0;m<16;m++) {
            if(Local.Reserved(m) || Pad.Macros[m].Count==0) continue;
            try {PadEdit.Encode(Pad.Macros[m]);}
            catch(InvalidDataException e) {issues.Add(new($"M{m}",e.Message,1,m));}
        }
        return issues;
    }

    private UIElement DraftReview()
    {
        var issues=InspectDraft();
        var controls=Pad.Spec.Targets.Where(i=>!Local.Locked(i)).ToArray();
        var slots=Enumerable.Range(0,16).Where(m=>!Local.Reserved(m)).ToArray();
        var used=slots.Where(m=>Pad.Macros[m].Count!=0).ToArray();
        var locks=Local.LockedKeys.Select(n=>Position(n-1)).Concat(Local.ReservedMacros.Select(m=>$"M{m}")).ToArray();
        var rows=Stack();
        var heading=Stack(ArrangeParts(ActionButton("Farklara dön",()=>Go(7)),Dock.Right,
                Text("Taslak denetimi",23,Ink,true)),Space(6),
            Hint("Atamalar ve makro adımları bu bilgisayarda incelendi. USB’ye komut gönderilmedi."),Rule());
        void Entry(string name,string detail,string button,Action open,bool warn=false) {
            var edit=ActionButton(button,open,White,Blue);
            edit.Padding=new(11,7,11,7);
            rows.Children.Add(Stack(ArrangeParts(Row(Space(10),edit),Dock.Right,
                Stack(Text(name,15,warn?"#F5C981":Ink,true),Space(4),Hint(detail))),Rule()));
        }
        if(issues.Count==0)
            rows.Children.Add(Stack(Text("Atamalarda ve makrolarda sorun bulunmadı",17,Blue,true),Space(12)));
        else {
            rows.Children.Add(Stack(Caption("Düzeltilmesi gerekenler"),Space(14)));
            foreach(var f in issues)
                Entry(f.Title,f.Detail,"Düzenle",()=>{
                    if(f.Page==1) macro=f.Index; else selected=f.Index;
                    Go(f.Page);
                },true);
        }
        rows.Children.Add(Stack(Caption("Makro bağlantıları"),Space(14)));
        if(used.Length==0) rows.Children.Add(Hint("Kullanılabilir yuvalarda kayıtlı makro yok."));
        foreach(int m in used) {
            var steps=Pad.Macros[m];
            var links=controls.Where(i=>Pad.Keys[i].Type==96 && Pad.Keys[i].A==m).Select(Position);
            Entry($"M{m}    ·    {steps.Count} adım    ·    {steps.Sum(s=>s.Delay):N0} ms / tur",
                string.Join(", ",links.DefaultIfEmpty("Bir tuşa veya düğmeye bağlı değil.")),
                "Makroyu aç",()=>{macro=m;Go(1);});
        }
        var side=Stack(Text(Pad.Spec.Name,20,Ink,true),Space(6),Hint($"Profil {Pad.Active+1}   ·   {Pad.Name}"),Rule(),
            Text(issues.Count==0?"Denetim tamamlandı":$"{issues.Count} uyarı",18,issues.Count==0?Blue:"#F5C981",true),
            Space(9),Hint($"{controls.Length} kontrol   ·   {used.Length} / {slots.Length} dolu makro"),
            Space(5),Hint($"{Pad.Steps:N0} / 1.008 adım"),Rule(),Text("Yerel kilitler",16,Ink,true),Space(7),
            Text(locks.Length==0?"Kilit yok":string.Join("    ·    ",locks),14,locks.Length==0?Muted:Blue,true),
            Space(6),Hint("Kilitli atamalar ve makro yuvaları korunur."),Rule(),
            Text("Aydınlatma",16,Ink,true),Space(7),Hint($"{Enumerable.Range(0,Pad.Spec.Keys).Count(i=>!Local.LedLocked(i))} düzenlenebilir LED"),Space(5),Hint(Catalog.Modes[Pad.Mode]+
                (Pad.Mode==6?"   ·   Deneysel önayar":Pad.Mode==0?"":$"   ·   Parlaklık {Pad.Brightness}/4")),
            Rule(),Hint("Bu kontrol fiziksel çıktıyı veya cihazdaki boş belleği doğrulamaz."));
        return SplitView(ArrangeParts(heading,Dock.Top,Scroll(rows)),side);
    }
}

using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static StarlitPad.Ui;
using static StarlitPad.Catalog;

namespace StarlitPad;

internal partial class Editor
{
    private SdLibrary? package;
    private SdLibrary Library=>package??=SdLibrary.Inspect(SdLibrary.Installed);
    private int templateIndex;
    private bool templateDials=true;
    private Binding[]? beforeTemplate;
    private Binding[]? afterTemplate;

    private StackPanel PackagePanel()
    {
        var info=Library;
        int? device=live==null?null:BitConverter.ToUInt16(live.Raw,4286);
        string comparison=device==null?"Sürüm karşılaştırması için pad’i oku.":
            info.Firmware==device?"Cihaz ve kurulu paket aynı sürümde.":
            info.Firmware>device?"Kurulu pakette daha yeni bir sürüm var.":"Cihazın sürümü paketten yeni.";
        var pane=Stack(Title("SDTech paketi"),Space(7),Hint("Kurulu uygulamayı açmadan bu modele ait sürüm ve düzen bilgilerini okur."),Rule());
        if(info.Error!="") pane.Children.Add(Hint(info.Error));
        else {
            pane.Children.Add(Stack(Text("SDTech Options   ·   "+info.Version,15,Ink,true),Space(9),
                Text($"Paket   {info.Firmware}      /      USB   {device?.ToString()??"—"}",14,Blue,true,true),
                Space(6),Hint(comparison),Space(11),Caption("Paketteki firmware   ·   SHA-256"),Space(5),
                Text(info.Digest,12,Muted,false,true),Space(8),
                Hint(info.Templates.Length==6?"Bilinen K12HUBN3 dosyasıyla eşleşiyor.":"Bu dosyanın düzen tablosu tanınmadı.")));
        }
        pane.Children.Add(Stack(Space(10),EqualRow(ActionButton("Tekrar kontrol et",()=>{
            package=SdLibrary.Inspect(SdLibrary.Installed);Render();
        }),ActionButton("Paket seç",()=>{
            var file=new OpenFileDialog{Filter="SDTech Options paketi|app.asar|ASAR paketi|*.asar"};
            if(file.ShowDialog(Owner)!=true) return;
            package=SdLibrary.Inspect(file.FileName);Render();
        })),Rule(),Hint("Sürüm denetimi yerel pakete aittir. Firmware yüklenmez ve fiziksel sıfırlama yapılmaz.")));
        if(info.Templates.Length==6) pane.Children.Add(Stack(Space(13),ActionButton("Başlangıç düzenlerini gör",()=>Go(11),White,Blue)));
        if(live!=null && live.Status.Length==4) {
            var s=live.Status;
            pane.Children.Add(Stack(Rule(),Text("Bağlantı bilgisi",16,Ink,true),Space(6),
                Text($"Çalışma modu   {s[0]}   ·   Bağlantı   {s[1]}",13,Ink),
                Space(3),Text($"Pil alanı   {s[2]}   ·   Şarj alanı   {s[3]}",13,Ink),Space(5),
                Hint("USB yanıtındaki ham değerlerdir. Bu alanlar tek başına pil bulunduğunu göstermez.")));
        }
        return pane;
    }
    private IEnumerable<int> TemplateTargets()=>Pad.Spec.Targets.Where(i=>!Local.Locked(i) && (templateDials || i<16));
    private void UseTemplate()
    {
        if(!Pad.Spec.Main || templateIndex<0 || templateIndex>=Library.Templates.Length) return;
        var layout=Library.Templates[templateIndex];
        var allowed=TemplateTargets().ToArray();
        if(!allowed.All(i=>SingleKey.Supported(layout[i]))) return;
        beforeTemplate=[..Pad.Keys];
        foreach(int i in allowed) Pad.Keys[i]=layout[i];
        afterTemplate=[..Pad.Keys];
        Device.LockWrites();
        Edited();
    }
    private void UndoTemplate()
    {
        if(!Pad.Spec.Main || beforeTemplate==null || afterTemplate==null || !Pad.Keys.SequenceEqual(afterTemplate)) return;
        foreach(int i in Pad.Spec.Targets.Where(i=>!Local.Locked(i))) Pad.Keys[i]=beforeTemplate[i];
        beforeTemplate=afterTemplate=null;
        Edited();
    }
    private StackPanel TemplatesPanel()
    {
        var layouts=Library.Templates;
        if(layouts.Length!=6) return Stack(Title("Başlangıç düzenleri"),Space(12),
            Hint("Bu sürüm için doğrulanmış düzen tablosu bulunamadı."),Space(10),ActionButton("Paketi incele",()=>Go(10)));
        var pane=Stack(Title("Başlangıç düzenleri"),Space(8),
            Hint("SDTech’in V101 dosyasındaki altı atama tablosu. Bunlar cihazdaki kayıtlı profillerden farklı olabilir."),Rule());
        var options=Enumerable.Range(0,6).Select(i=>$"Düzen {i+1}   ·   "+(i==0?"Sayısal":layouts[i][0].Label)).ToArray();
        var target=Pick(options,templateIndex,i=>{templateIndex=i;Render();});
        var include=Pick(["Yalnız tuşlar","Tuşlar ve düğmeler"],templateDials?1:0,i=>{templateDials=i==1;Render();});
        var rows=Stack();
        int changed=0;
        foreach(int index in TemplateTargets()) {
            var after=layouts[templateIndex][index];
            bool differs=after!=Pad.Keys[index];
            if(differs) changed++;
            var name=Text(Position(index),12.5,Muted);name.Width=112;
            var preview=Text(after.Label,13,differs?Blue:Ink,true);
            preview.ToolTip="Taslakta   ·   "+Pad.Keys[index].Label;
            rows.Children.Add(Stack(ArrangeParts(name,Dock.Left,preview),Space(7)));
        }
        var apply=Primary($"Taslağa uygula   ·   {changed} değişiklik",UseTemplate);
        apply.IsEnabled=changed>0;
        pane.Children.Add(Stack(target,Space(7),include,Space(11),apply));
        if(afterTemplate!=null && Pad.Keys.SequenceEqual(afterTemplate))
            pane.Children.Add(Stack(Space(6),ActionButton("Önceki atamalara dön",UndoTemplate)));
        pane.Children.Add(Stack(Space(9),Hint("Kilitli tuşlar, makrolar ve RGB korunur. Cihazın etkin profili değişmez."),
            Rule(),Caption("Uygulanacak değerler"),Space(10),rows));
        return pane;
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Catalog;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private record Difference(string Name,string Before,string After,int Page,int Index,Action Restore);
    private List<Difference> Differences()
    {
        var list=new List<Difference>();
        if(!MatchesProfile) return list;
        var original=live!.Profile;
        foreach(int i in Pad.Spec.Targets.Where(i=>!Local.Locked(i))) {
            var was=original.Keys[i];
            if(was!=Pad.Keys[i] && !(was.Type==96 && Local.Reserved(was.A)))
                list.Add(new(Position(i),Display(was),Display(Pad.Keys[i]),0,i,()=>Pad.Keys[i]=was));
        }
        foreach(int m in Enumerable.Range(0,16).Where(m=>!Local.Reserved(m))) {
            var old=original.Macros[m];
            var next=Pad.Macros[m];
            if(!old.SequenceEqual(next)) {
                string Describe(List<Step> timeline)=>$"{timeline.Count} adım  ·  {timeline.Sum(x=>x.Delay)} ms";
                int changed=next.Zip(old).TakeWhile(x=>x.First==x.Second).Count()+1;
                list.Add(new($"M{m}   ·   İlk fark {changed}. adım",Describe(old),Describe(next),1,m,()=>Pad.Macros[m]=[..old]));
            }
        }
        if(original.Mode!=Pad.Mode || Pad.Mode!=0 && (original.Brightness!=Pad.Brightness ||
            original.Speed!=Pad.Speed || original.SingleColor!=Pad.SingleColor || !original.Hsv.SequenceEqual(Pad.Hsv))) {
            string Describe(Profile p)=>p.Mode==0?Modes[0]:$"{Modes[p.Mode]} · {p.Brightness}/4"+
                (p.Mode is 2 or 3 or 4?$" · Hız {p.Speed}":"")+
                (p.Mode==5?"":p.SingleColor==true?" · #"+FromHsv(p.Hsv):" · Otomatik");
            list.Add(new("Işık efekti",Describe(original),Describe(Pad),2,-1,()=>{
                effects.Clear();Pad.Mode=original.Mode;Pad.Brightness=original.Brightness;Pad.Speed=original.Speed;
                Pad.SingleColor=original.SingleColor;original.Hsv.CopyTo(Pad.Hsv,0);
            }));
        }
        foreach(int i in Enumerable.Range(0,Pad.Spec.Keys).Where(i=>!Local.LedLocked(i))) {
            if(!original.Colors[i].Equals(Pad.Colors[i],StringComparison.OrdinalIgnoreCase))
                list.Add(new(Position(i)+"   ·   RGB","#"+original.Colors[i],"#"+Pad.Colors[i],2,i,()=>Pad.Colors[i]=original.Colors[i]));
        }
        return list;
    }

    private async Task RefreshReference(bool backup)
    {
        if(busy || !Pad.Spec.Main) return;
        if(replug!=null) {status="Önce bağlantı testini bitir veya durdur.";Render();return;}
        if(tab==16) maintenanceNote="";
        busy=true;Device.LockWrites();status="Etkin profil okunuyor…";Render();
        try {
            var image=await Task.Run(Device.ReadStable);
            UpdateReference(image,true);
            if(backup) await Task.Run(()=>SingleKey.Backup(image,BackupDirectory));
            status=backup?"Etkin profil bilgisayara yedeklendi ve doğrulandı.":MatchesProfile?
                "Cihaz yeniden okundu. Taslak korundu.":$"Cihazda profil {image.Profile.Active+1} etkin. Taslak profil {Pad.Active+1} için.";
        }
        catch(Exception e) {
            DetachPad();status=e is InvalidDataException || e is IOException?e.Message:"Okuma veya yedekleme başarısız. Taslak korundu.";
        }
        finally {if(tab==16) maintenanceNote=status;busy=false;Render();}
    }
    private UIElement Review()
    {
        var rows=Stack();
        var changes=Differences();
        var heading=ArrangeParts(ActionButton("Taslağı denetle",()=>Go(14),White,Blue),Dock.Right,
            Text("Değişiklikler",23,Ink,true));
        var side=Stack(Text(Pad.Spec.Name,20,Ink,true),Space(6),
            Text($"Profil {Pad.Active+1}   /   {Pad.Steps} makro adımı",13,Muted),Rule(),
            Text(MatchesProfile?$"{changes.Count} fark":"Karşılaştırma bekliyor",18,Blue,true),Space(8),
            Hint("Solda cihazdan okunan son değer, sağda taslağın var. Geri al yalnızca taslağı değiştirir."));
        if(Pad.Spec.Main) {
            side.Children.Add(Stack(Space(15),ActionButton("Taslağı koruyarak oku",async()=>await RefreshReference(false)),
                Space(8),ActionButton("Cihazı bilgisayara yedekle",async()=>await RefreshReference(true)),
                Space(9),Hint("Yedek etkin profilin atamalarını, RGB ayarlarını ve makrolarını içerir. Okuma sırasında USB yazımı kapanır.")));
        }
        if(changes.Any(x=>x.Page==1)) side.Children.Add(BatchMacros());
        if(Device.Writable && CanUndoEdit && undoEdit!.Slots.Length>1)
            side.Children.Add(Stack(Space(10),UndoButton()));
        if(changes.Count>0) {
            side.Children.Add(Stack(Rule(),ActionButton("Tüm farkları geri al",()=>{
                if(MessageBox.Show(Owner!,"Tüm farklar taslaktan kaldırılacak. Cihaz değişmeyecek.","Taslak",
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                foreach(var change in changes) change.Restore();
                Edited();
            })));
        }
        if(!MatchesProfile) rows.Children.Add(Hint(Pad.Spec.Main?"Aynı profili cihazdan okuyarak taslağınla karşılaştır.":"Bu modelde karşılaştırma için canlı bir cihaz kaydı yok."));
        else if(changes.Count==0) rows.Children.Add(Stack(Text("Ayarlar aynı",19,Ink,true),Space(7),
            Hint("Tuşlarda, düğmelerde, makrolarda ve ışıklarda fark bulunamadı.")));
        foreach(var change in changes) {
            var open=ActionButton("Düzenle",()=>{
                if(change.Page==1) macro=change.Index;
                else if(change.Index>=0) selected=change.Index;
                Go(change.Page);
            },White,Blue);
            var restore=ActionButton("Geri al",()=>{change.Restore();Edited();});
            open.Padding=restore.Padding=new(10,6,10,6);
            var pair=EqualRow(Text(change.Before,13,Muted),Text("→   "+change.After,13,Blue,true));
            rows.Children.Add(Stack(ArrangeParts(Row(open,Space(6),restore),Dock.Right,
                Text(change.Name,14,Ink,true)),Space(7),pair,Rule()));
        }
        if(changes.Any(x=>x.Page==2 && x.Index>=0) && Pad.Mode!=5)
            side.Children.Add(Stack(Space(12),Hint("Tuş renkleri yalnız Tuşa özel modunda geçerli.")));
        return SplitView(ArrangeParts(Stack(heading,Space(8),Hint("Cihaz   →   Taslak"),Rule()),Dock.Top,Scroll(rows)),side);
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private sealed record Batch(PadEdit Plan,Difference[] Rows,int Skipped);
    private Batch? lastBatch;

    private Batch PrepareBatch(List<Difference> changes)
    {
        if(!MatchesProfile) throw new InvalidOperationException("Önce etkin profili oku.");
        var plan=PadEdit.AllChanges(live!,Pad);
        var rows=changes.Where(c=>c.Page switch {
            0=>true,1=>plan.Slots.Contains(c.Index),
            2 when c.Index<0=>plan.Global,
            2=>plan.SendsColor(c.Index),_=>false
        }).ToArray();
        if(rows.Length!=plan.ChangeCount)
            throw new InvalidDataException("Liste cihaz komutlarıyla eşleşmedi. Önce yeniden oku.");
        return new(plan,rows,changes.Count-rows.Length);
    }

    private UIElement BatchControls(List<Difference> changes)
    {
        var box=Stack(Space(14));
        if(replug!=null) {
            box.Children.Add(Hint("Yazmadan önce yeniden bağlantı testini bitir."));
            return box;
        }
        if(changes.Count>0) {
            try {
                var job=PrepareBatch(changes);
                if(job.Plan.Changed) {
                    box.Children.Add(Primary("Tümünü incele",async()=>await SendBatch(job,false)));
                    box.Children.Add(Stack(Space(8),Hint($"{job.Rows.Length} değişiklik tek onayla yazılır. İşlem öncesi otomatik yedek alınır.")));
                }
                if(job.Skipped>0)
                    box.Children.Add(Stack(Space(8),Hint($"{job.Skipped} renk taslakta kalır. Korumalı tuşların renkleri ve etkin olmayan renkler toplu gönderilmez.")));
            } catch(Exception e) when(e is InvalidDataException or InvalidOperationException) {
                box.Children.Add(Notice("Toplu yazma bekliyor. "+e.Message));
            }
        }
        if(lastBatch is { } previous && previous.Plan.Matches(live!))
            box.Children.Add(Stack(Space(9),ActionButton("Toplu yazmayı geri al",async()=>await SendBatch(previous,true),White,Blue)));
        return box;
    }

    private UIElement BatchPreview(Batch job,bool reverse,Button cancel,Action approve)
    {
        var plan=job.Plan;
        var list=Stack();
        foreach(var row in job.Rows) {
            var pair=reverse?(row.After,row.Before):(row.Before,row.After);
            list.Children.Add(Stack(Text(row.Name,13,Muted,true),Space(4),
                EqualRow(Text(pair.Item1,14,Ink),Text("→  "+pair.Item2,14,Blue,true)),Rule()));
        }
        var title=Stack(Text($"K12HUBN3    /    P{Pad.Active+1}",12,Blue,true,true),Space(7),
            Text(reverse?"Son toplu yazmayı geri al":"Cihaza yazılacaklar",22,Ink,true),Space(6),
            Hint($"{plan.Assignments} atama   ·   {plan.Slots.Length} makro   ·   {plan.Leds} LED"+(plan.Global?"   ·   Genel ışık":"")),Rule());
        if(!reverse && plan.Slots.Any(m=>Pad.Macros[m].Count==0)) {
            var names=plan.Slots.Where(m=>Pad.Macros[m].Count==0).Select(m=>$"M{m}");
            list.Children.Add(Stack(Notice("Boşaltılacak yuvalar · "+string.Join(", ",names)),Space(8)));
        }
        if(plan.Global) list.Children.Add(Stack(Hint("Genel efekt tüm tuşların görünümünü etkiler."),Space(7)));
        if(reverse) list.Children.Add(Stack(Hint("Yalnız cihaz geri alınır. Düzenleyici ve iki dosya son kaydı korur."),Space(7)));
        if(!reverse && job.Skipped>0) list.Children.Add(Stack(Hint($"{job.Skipped} renk değişikliği yalnız taslakta kalacak."),Space(7)));
        if(!reverse && job.Rows.Any(r=>r.Page==0 && Pad.Keys[r.Index].Type==64))
            list.Children.Add(Stack(Notice("Sistem tuşları bilgisayarı kapatabilir veya uykuya alabilir."),Space(8)));
        if(!reverse && job.Rows.Any(r=>r.Page==0 && Pad.Keys[r.Index] is {Type:96,C:>0}))
            list.Children.Add(Stack(Notice("Bazı makrolar durdurulana kadar tekrarlanır."),Space(8)));
        var submit=Primary(reverse?"Cihazda geri al":$"{job.Rows.Length} değişikliği yaz",approve);
        var bottom=Stack(Rule(),Hint("Deneysel işlem. Önce etkin profil yedeklenir. İşlem bitene kadar tuşlara basma veya USB’yi çıkarma. Kesinti olursa değişikliklerin bir kısmı kalabilir."),
            Space(14),EqualRow(cancel,submit));
        return new Border {Background=Paint(Panel),Padding=new(22),
            Child=ArrangeParts(title,Dock.Top,ArrangeParts(bottom,Dock.Bottom,Scroll(list)))};
    }

    private async Task SendBatch(Batch job,bool reverse)
    {
        if(busy || Owner==null || !MatchesProfile || replug!=null || !job.Plan.Matches(live!)) return;
        var before=live!;
        var snapshot=Pad.Serialize();
        var dialog=new Window{
            Title=reverse?"Toplu işlemi geri al":"Toplu yazmayı incele",Owner=Owner,Icon=Logo(),
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
            Background=Paint(Panel),FontFamily=Body,Width=520,Height=Math.Min(680,SystemParameters.WorkArea.Height),
            MinWidth=460,MinHeight=380
        };
        var cancel=ActionButton("Vazgeç",()=>dialog.DialogResult=false);
        cancel.IsCancel=true;
        dialog.Content=BatchPreview(job,reverse,cancel,()=>dialog.DialogResult=true);
        dialog.ContentRendered+=(_,_)=>cancel.Focus();
        if(dialog.ShowDialog()!=true) return;
        if(busy || replug!=null || !MatchesProfile || !ReferenceEquals(live,before) || snapshot!=Pad.Serialize()) {
            status="Profil veya taslak değişti. Değişiklikleri yeniden incele.";Render();return;
        }
        await ApplyBatch(job,reverse);
    }

    private async Task ApplyBatch(Batch job,bool reverse,bool saveLocal=false)
    {
        if(!CanSaveDirect || !job.Plan.Changed || !job.Plan.Matches(live!)) return;
        var before=live!;
        busy=true;status="Etkin profil yedekleniyor ve değişiklikler doğrulanıyor…";Render();
        try {
            var result=await Task.Run(()=>WriteConfirmed(true,()=>job.Plan.Apply(BackupDirectory)));
            live=result with {Presets=job.Plan.Global?result.Presets:before.Presets};
            undo=null;undoEdit=null;
            lastBatch=null;
            if(reverse) {
                dirty=true;
                status="Cihaz önceki ayarlara döndü. Düzenleyici ve dosyalar değişmedi.";
            } else {
                lastBatch=job with {Plan=job.Plan.Reverse()};
                if(job.Skipped==0 && Pad.Name==live.Profile.Name && Differences().Count==0) dirty=false;
                status=$"P{Pad.Active+1} · {job.Rows.Length} değişiklik cihaza kaydedildi ve doğrulandı."+
                    (job.Skipped>0?$" {job.Skipped} renk gönderilmedi.":"");
                if(saveLocal) SaveVerifiedProfile(ProfileFolder,job.Skipped,job.Rows.Length);
            }
        } catch(Exception e) {
            DetachPad();status="Toplu işlem durdu. Cihazı yeniden oku.";
            MessageBox.Show(Owner!,e.Message+"\n\n"+status+"\n"+BackupDirectory,"Starlit Pad",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        } finally {busy=false;Render();}
    }
}

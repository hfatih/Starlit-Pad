using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private string maintenanceNote="";
    private string? priorDraft,preparedDraft;
    private bool priorDirty;
    private Profile FirstSetup()
    {
        if(!Pad.Spec.Main || Library.Templates.Length!=6 || Pad.Active>=6)
            throw new InvalidDataException("Bilinen V101 başlangıç tablosu gerekiyor.");
        var draft=Profile.Parse(Pad.Serialize());
        var initial=Library.Templates[draft.Active];
        foreach(int id in draft.Spec.Targets.Where(i=>!Local.Locked(i))) {
            if(!SingleKey.Supported(initial[id])) throw new InvalidDataException("Düzen uyumsuz.");
            draft.Keys[id]=initial[id];
        }
        for(int id=0;id<draft.Spec.Keys;id++) if(!Local.LedLocked(id)) draft.Colors[id]="00FF00";
        for(int m=0;m<16;m++) {
            if(Local.Reserved(m) || Local.LockedKeys.Any(n=>draft.Keys[n-1].Type==96 && draft.Keys[n-1].A==m)) continue;
            draft.Macros[m].Clear();
        }
        draft.Mode=4;draft.Brightness=4;draft.Speed=2;draft.SingleColor=false;
        Array.Fill(draft.Hsv,(byte)255);
        Local.CheckDraft(draft,live?.Profile);
        return draft;
    }

    private void PrepareDraft(Profile draft,string note)
    {
        Local.CheckDraft(draft,live?.Profile);
        var previous=Pad.Serialize();priorDirty=dirty;
        Device.LockWrites();
        LoadProfile(draft,note);
        priorDraft=previous;preparedDraft=draft.Serialize();
        dirty=true;tab=16;maintenanceNote=note;
        Render();
    }
    private bool CanRevertDraft=>priorDraft!=null && preparedDraft==Pad.Serialize();
    private void RevertDraft()
    {
        if(!CanRevertDraft) return;
        var previous=Profile.Parse(priorDraft!);
        Local.CheckDraft(previous,live?.Profile);
        Device.LockWrites();
        LoadProfile(previous,"Önceki taslak");
        priorDraft=preparedDraft=null;
        dirty=priorDirty;tab=16;maintenanceNote="Önceki taslak geri geldi.";
        Render();
    }
    private void MaintenanceAction(Action action)
    {
        if(busy || !Pad.Spec.Main) return;
        try { action(); }
        catch(Exception e) {
            maintenanceNote=e is InvalidDataException or InvalidOperationException?e.Message:
                "Dosya açılamadı. Yedek ve yanındaki .sha256 dosyasını kontrol et.";
            Render();
        }
    }
    private void ReadSavedImage()
    {
        var picker=new OpenFileDialog{Title="Etkin profil yedeğini doğrula",
            Filter="Starlit Pad ham yedeği|*.bin",InitialDirectory=Directory.Exists(BackupDirectory)?BackupDirectory:DraftFolder()};
        if(picker.ShowDialog(Owner)!=true) return;
        var image=SingleKey.VerifiedBackup(picker.FileName);
        var draft=image.Profile;
        Local.CheckDraft(draft,live?.Profile);
        if(!ConfirmDiscard()) return;
        PrepareDraft(draft,$"P{draft.Active+1} yedeği doğrulandı ve taslağa açıldı. USB değişmedi.");
    }
    private void CheckFirmware()
    {
        var file=new OpenFileDialog{Title="Yerel V101 paket dosyasını karşılaştır",Filter="Firmware dosyası|*.bin"};
        if(file.ShowDialog(Owner)!=true) return;
        using var stream=File.OpenRead(file.FileName);
        maintenanceNote=stream.Length==32768 && Convert.ToHexString(SHA256.HashData(stream))==SdLibrary.KnownFirmware?
            "Dosya bilinen K12HUBN3 V101 paketiyle birebir aynı. Yükleme yapılmadı.":
            "Bu dosya bilinen K12HUBN3 V101 kaydıyla eşleşmiyor. Yükleme yapılmadı.";
        Render();
    }
    private UIElement Maintenance()
    {
        bool known=Library.Templates.Length==6;
        var restore=ActionButton("Başlangıç taslağı oluştur",()=>MaintenanceAction(()=>{
            var draft=FirstSetup();
            if(Owner==null || MessageBox.Show(Owner,
                $"P{draft.Active+1} için SDTech tuş ve düğme tablosu, Dalga ve yeşil tuş renkleri taslağa alınacak. Açık makrolar taslaktan silinecek. Kilitli alanlar ve cihaz korunacak. Devam edilsin mi?",
                "Başlangıç taslağı",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            PrepareDraft(draft,"Başlangıç düzeni hazır. Farkları inceleyebilirsin.");
        }));
        restore.IsEnabled=known;
        var backup=ActionButton("Etkin profili yedekle",async()=>await RefreshReference(true),White,Blue);
        backup.IsEnabled=live!=null && replug==null;
        var rows=Stack(Title("Bakım ve kurtarma"),Space(5),Hint("Bu ekrandaki işlemler pad’e ayar yazmaz."),Rule(),
            Text("Profil yedeği",17,Ink,true),Space(6),
            Hint("Cihazı iki kez oku ve etkin profili bilgisayara kaydet. Ham yedekten dönmek için .bin ve .sha256 dosyaları birlikte olmalı. JSON gerekmez."),
            Space(12),EqualRow(backup,ActionButton("Yedeği taslağa aç",()=>MaintenanceAction(ReadSavedImage))),
            Rule(),Text("Başlangıç düzeni",17,Ink,true),Space(6),
            Hint(known?"Açık profilin V101 atamalarını, Dalga efektini ve yeşil tuş renklerini hazırlar. Kullanılabilir makroları taslakta temizler. Cihaz ayarları korunur.":
                "Başlangıç taslağı için bilinen SDTech V101 paketini seç."),Space(12),restore);
        if(CanRevertDraft) rows.Children.Add(Stack(Space(7),
            EqualRow(ActionButton("Önceki taslağa dön",()=>MaintenanceAction(RevertDraft)),
            ActionButton("Farkları incele",()=>Go(7),White,Blue))));
        rows.Children.Add(Stack(Rule(),Text("Firmware kontrolü",17,Ink,true),Space(6),
            Hint("Bir .bin dosyasını bilinen V101 paketiyle karşılaştır. Bu işlem çipteki yazılımın tamamını okuyamaz. Yazılım güncellemesi başlatılmaz."),
            Space(12),EqualRow(ActionButton("Dosyayı doğrula",()=>MaintenanceAction(CheckFirmware)),
                ActionButton("SDTech paketini aç",()=>Go(10)))));
        var side=Stack(Text("K12HUBN3",20,Ink,true),Space(5),Text("SDINNOVATION   ·   0819:D18A",13,Blue,true,true),
            Rule(),Caption("Cihaz / paket"),Space(5),
            Text((live==null?"Bağlı değil":"V"+BitConverter.ToUInt16(live.Raw,4286))+"   /   "+
                (Library.Firmware>0?"V"+Library.Firmware:"Bilinmiyor"),16,Ink,true),
            Space(9),Hint(known?"32.768 baytlık V101 dosyası bilinen kayıtla aynı.":"V101 paketi doğrulanmadı."),Rule(),
            Caption("Denetleyici"),Space(6),Text(known?"ZXWMicroChip":"Parça kodu bilinmiyor",15,Ink,true),Space(5),
            Hint(known?"Bu ad paketteki önyükleyici metninde geçiyor. Kesin yonga kodu için kart işareti gerekir.":"USB kimliği çipin tam parça kodunu vermiyor."),
            Rule(),Caption("Yerel koruma"),Space(6),
            Hint("Toplu sıfırlama ve firmware yükleme, kilitleri koruyamadığı için çalıştırılmaz. Yedek yalnız etkin profili içerir."),Space(12),
            ActionButton("Cihaza dön",()=>Go(4)));
        if(maintenanceNote!="") side.Children.Insert(2,Stack(Space(10),Text(maintenanceNote,13,Blue,true)));
        return SplitView(Scroll(rows),side);
    }
}

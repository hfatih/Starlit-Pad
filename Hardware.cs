using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;
using static StarlitPad.Catalog;

namespace StarlitPad;

internal partial class Editor
{
    private PadImage? connectedImage;
    private PadImage? live {
        get=>connectedImage;
        set {
            if(value==null || connectedImage==null || !connectedImage.Same(value)) {
                testResults=null;
                lastBatch=null;
            }
            connectedImage=value;
        }
    }
    private (PadImage Before, int Key)? undo;
    private PadEdit? undoEdit;
    private bool CanUndoEdit => MatchesProfile && undoEdit!=null && undoEdit.Matches(live!);
    private bool MatchesProfile => current!=null && current.Spec.Main && live!=null && live.Profile.Model==current.Model && live.Profile.Active==Pad.Active;
    private bool CanUndo => MatchesProfile && undo is { } last && !Local.Locked(last.Key) &&
        live!.HasChange(last.Before,last.Key,last.Before.Profile.Keys[last.Key]) &&
        live.Profile.Keys[last.Key]!=last.Before.Profile.Keys[last.Key];
    private static string BackupDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StarlitPad","Yedekler");

    private string FooterLabel()
    {
        if(live==null) return current!=null && !Pad.Spec.Main?$"{Pad.Spec.Id}   ·   USB yazımı kapalı":"Çevrimdışı taslak";
        if(!MatchesProfile) return "Farklı profil   ·   Yazma kapalı";
        int different=Visible.Count(i=>Pad.Keys[i]!=live.Profile.Keys[i]);
        return different>0 ? $"◆   {different} farklı atama   ·   Profil {Pad.Active+1}" :
            $"Profil {Pad.Active+1}/{Pad.Count}   ·   {Pad.Steps} makro adımı";
    }
    private StackPanel Hardware()
    {
        if(!Pad.Spec.Main) {
            var m=Pad.Spec;
            return Stack(Title(m.Name),Space(),Text(m.Id+"   /   V1",16,Blue,true,true),Space(),
                Hint($"{m.Keys} tuş, {m.Knobs} düğme ve {m.Targets.Length} düzenlenebilir hareket."),
                Rule(),Hint("Aygıttan okuma deneyseldir. Tuşlar, makrolar ve ışıklar bilgisayara taslak olarak kaydedilir. USB yazımı bu modelde kapalı."),
                Space(),ActionButton("Modelleri göster",()=>Go(6)),Space(),ActionButton("USB bağlantısını incele",()=>Go(5)));
        }
        var info=DeviceInfo();
        var guide=Stack(Title("Kullanım kılavuzu"));
        var toggle=ActionButton("Kullanım kılavuzu",null,White,Blue);
        guide.Visibility=Visibility.Collapsed;
        toggle.Click+=(_,_)=>{
            bool show=guide.Visibility!=Visibility.Visible;
            info.Visibility=show?Visibility.Collapsed:Visibility.Visible;
            guide.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            toggle.Content=show?"Cihaz bilgilerine dön":"Kullanım kılavuzu";
        };
        void Topic(string title,string body) =>
            guide.Children.Add(Stack(Rule(),Text(title,15,Ink,true),Space(6),Hint(body)));
        Topic("Tuş ve düğme seçimi","Bir tuşa, düğme yüzüne veya yön okuna tıkla. Fare tekerleği ile çevirme yönünü seçebilirsin. Klavye görünümünde bir tuşu pad’e sürüklemek taslağı değiştirir.");
        Topic("Düğme yönleri","K12HUBN3 okları fiziksel sırayı izler. Cihaz → Donanım testleri içinde önce sağa, sonra sola çevir. Sonucu kaydetmeden kapatabilirsin.");
        Topic("Düğmeye basma","Donanım testleri → Basma testi içinde başlat. Düğmeyi çevirmeden basıp bırak. Windows komutları çalışır. Pencere arkaya geçerse de test en çok 60 saniye sürer.");
        Topic("Hızlı atama","Atamalar ekranında tuşa veya düğme yönüne sağ tıkla. Kısayolu odaklanmış alanda tuşla veya bir işlev ara. SDTech kuruluysa farklı dillerdeki işlev adları da aranır.");
        Topic("Fırça","Tuşa özel ışıkta bir renk seçip Fırçayı aç’a tıkla. Sol tık boyar, sağ tık örnek alır. Yalnız taslağın değişir.");
        Topic("Profilleri sakla","Profiller içinde yerel profillere kaydet veya V101 dosyasından bir başlangıç düzeni seç. Bu işlemler USB profilini değiştirmez.");
        Topic("Birden çok makro","Farklar ekranında değişen makroları ve boş alanı incele. Toplu işlem yalnız farklı ve kilitsiz yuvalar içindir.");
        Topic("Otomatik algılama","USB ağacı takılan aygıtları gösterir. Tüm USB, bu bilgisayardaki fiziksel USB aygıtlarını listeler. Salt okuma açıkken profil ve efekt bilgisi izlenir.");
        Topic("Taslak denetimi","Farklar → Taslağı denetle ile eksik bırakma adımlarını, boş makro bağlantılarını ve yerel kilitleri çevrimdışı incele. Atamalar → Dene, seçtiğin komutun adımlarını gösterir.");
        Topic("Yerel profil kısayolları","Starlit Pad öndeyken Ctrl + 1–6 kayıtlı taslağı açar. Ctrl + Page Up / Page Down boş konumları atlar. Bu kısayollar yalnızca uygulama içinde çalışır. SDTech’in 1F 13 ataması V101’de fiziksel geçiş sağlamıyor.");
        Topic("Efekt 06","V101’de tüm tuşların sabit yandığı gözlendi. Aydınlatma ekranında cihazın kendi 06 önayarını inceleyebilirsin.");
        Topic("Efekti dene","Aydınlatma’da bir efekt seç. Tepki için pad çizimindeki tuşa tıkla. Önayarı getir ile cihazın bildirdiği değerleri taslağa al. Ekrandaki hareket yaklaşık bir önizlemedir.");
        Topic("Renk seçimi","Tek renk veya Tuşa özel modunda renk çarkını, RGB alanlarını veya renk kodunu kullan. Tuşa özel modunda sağ tık rengi örnekler. Rengi uygulamak için Enter’a bas.");
        Topic("Birlikte yaz","Makroyu taslağa ekle ve Atamalar’dan bir tuşa bağla. Farklar → Tümünü incele ile değişen atamaları, makroları ve ışıkları tek onayla yaz. İşlemden sonra Farklar’dan toplu yazmayı geri alabilirsin.");
        Topic("Cihaza kaydet","Üst çubuktaki Cihaza kaydet, etkin profili yedekler ve desteklenen tüm değişiklikleri tek tıkla yazar. Doğrulanan ayarları bilgisayardaki aynı profile ve son JSON’a kaydeder. İşlem bitene kadar USB’yi çıkarma.");
        Topic("Seçili atamayı yaz","Atamalar’da tuşu veya düğme hareketini seç. Seçimi uygula → Yazmayı incele ile eski ve yeni işlevi karşılaştır. Yalnız bu atamayı yaz tek seferlik izin verir. Makro içeriği, ışıklar ve diğer atamalar korunur.");
        Topic("Tuş testi","Cihaz → Tuş testi yalnız ön planda çalışır. Sayısal tuşları sırayla veya rastgele dene. Düğmelerin mevcut medya komutları Windows’ta çalışır, testte düğmelere dokunma.");
        Topic("Geri alma","Her yazımda etkin profil yedeklenir. Son yazımı Cihaz bölümünden geri alabilirsin. Bağlantı kesilirse önce yeniden oku. Yedeklerde özel tuş dizileri bulunabilir.");
        return Stack(toggle,Space(13),info,guide);
    }

    private void ToggleAccess()
    {
        if(busy || !MatchesProfile) return;
        if(Device.Writable) Device.LockWrites();
        else {
            if(replug!=null) {status="Önce bağlantı testini bitir veya durdur.";Render();return;}
            if(Owner==null || MessageBox.Show(Owner,"Bu bağlantı için USB yazma düğmeleri açılsın mı? Her işlem ayrıca onay ister. Yerel kilitler korunur.",
                "Yazma izni",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            Device.EnableWrites();
        }
        status=Device.Writable?"USB yazımı bu bağlantı için açık.":"Salt okuma açık.";
        Render();
    }
    private StackPanel DeviceInfo()
    {
        var access=ActionButton(Device.Writable?"Salt okumaya dön":"Bu bağlantıda yazmayı aç",ToggleAccess,White,Device.Writable?"#FFCB92":Blue);
        access.IsEnabled=MatchesProfile;
        var watch=ActionButton(monitorSettings?"Otomatik okumayı durdur":"Otomatik okumayı başlat",()=>{
            monitorSettings=!monitorSettings;monitorFailures=0;Render();
        });
        var inputTest=ActionButton("Tuş testi",async()=>await OpenPadTest(),White,Blue);
        inputTest.IsEnabled=MatchesProfile && !Device.Writable && replug==null;
        var panel=Stack(Title("Cihaz bilgileri"),Space(10),
            ActionButton("Donanım testleri",()=>Go(15),White,Blue),Space(7),
            ActionButton("Bakım ve kurtarma",()=>Go(16),White,Blue),Space(7),
            ActionButton("Taslağı denetle",()=>Go(14),White,Blue),Space(7),
            EqualRow(inputTest,ActionButton("Düğme yönleri",()=>OpenDials(selected>=16?(selected-16)/3:0),White,Blue)),Space(7),
            ActionButton("SDTech sürümünü denetle",()=>Go(10),White,Blue),Space(7),access,Space(7),watch,Space(7),
            Hint("Pencere etkinken salt okuma modunda profil ve ışık değişiklikleri izlenir."),Space(13),Text("SDINNOVATION",16,Ink,true),
            Space(3),Hint("SIDE-KEYBOARD   ·   K12HUBN3"),Space(14),
            Caption("USB kimliği ve firmware"),Space(5),Text("0819:D18A    /    101",15,Blue,true,true),
            Space(12),Caption("Ayar bağlantısı"),Space(5),Text("SDCX   ·   HID MI_02   ·   FF00:0002",13.5,Ink,true,true),
            Space(10),Hint("12 tuş, üç düğme ve altı profil. Veriler etkin profilden okunur."),
            Space(8),Text($"Firmware 101  ·  {live?.Presets.Count??0} efekt önayarı",13,Blue,true),
            Space(7),Hint("Sürüm denetimi bilgisayardaki SDTech paketini okur."),
            Rule(),Text("Cihaza yazma",16,Ink,true),Space(6),
            Hint("Atama, makro ve ışık değişiklikleri ayrı yazılır. Yeni yazımlar deneysel. F13–F24 USB tanımının dışında."),
            Space(10),Caption("Otomatik yedek klasörü"),Space(4),Text(BackupDirectory,12,Muted,false,true));
        if(MatchesProfile) {
            panel.Children.Add(Space(10));
            panel.Children.Add(ActionButton("Taslağı cihazdan yenile",async()=>await RefreshDevice()));
            panel.Children.Add(Space(10));
            panel.Children.Add(ActionButton("Atama yedeğiyle karşılaştır",FindBackup));
        }
        if(CanUndo && undo is { } previous) {
            panel.Children.Add(Space(10));
            panel.Children.Add(ActionButton($"{Position(previous.Key)} → {previous.Before.Profile.Keys[previous.Key].Label} geri yükle",async()=>await Transfer(previous.Key,true)));
        }
        if(Device.Writable && CanUndoEdit) {
            panel.Children.Add(Space(10));
            panel.Children.Add(UndoButton());
        }
        panel.Children.Add(Rule());
        if(!MatchesProfile) {panel.Children.Add(Hint("Karşılaştırma için aynı profili cihazdan oku."));return panel;}
        panel.Children.Add(Text("Cihazdaki atamalar",16,Ink,true));
        foreach(int i in Visible) {
            var key=live!.Profile.Keys[i];
            panel.Children.Add(Space(7));
            panel.Children.Add(ArrangeParts(Text(Position(i)+"    ",13,Muted),Dock.Left,
                Text(Local.Locked(i)?"Kilitli":key.Label,13,Ink,true)));
        }
        return panel;
    }

    private void FindBackup()
    {
        if(!MatchesProfile || busy) return;
        var file=new Microsoft.Win32.OpenFileDialog {Filter="Starlit Pad yedeği|StarlitPad-*.bin",
            InitialDirectory=Directory.Exists(BackupDirectory)?BackupDirectory:DraftFolder()};
        if(file.ShowDialog(Owner)!=true) return;
        try {
            undo=SingleKey.Recovery(live!,file.FileName);
            status="Tek tuş farkı bulundu. Geri yüklemek için sağdaki düğmeyi kullan.";
        }
        catch(Exception ex) {status=ex is InvalidDataException ? ex.Message : "Yedeği ve yanındaki .sha256 dosyasını kontrol et.";}
        Render();
    }

    private StackPanel Comparison()
    {
        var panel=Stack(Space(4));
        if(!Pad.Spec.Main) {
            panel.Children.Add(Hint("Bu modelde düzenlemeler bilgisayara kaydedilir."));
            return panel;
        }
        if(!MatchesProfile) {
            panel.Children.Add(Hint("Bu taslak çevrimdışı. Cihazdan okumadan önce değişikliklerini kaydet."));
            return panel;
        }
        var before=live!.Profile.Keys[selected];
        var next=Pad.Keys[selected];
        var changed=before!=next;

        if(changed) {
            panel.Children.Add(Space(5));
            if(next.Type==96 && Pad.Macros[next.A].Count==0)
                panel.Children.Add(ActionButton($"Önce M{next.A} makrosunu düzenle",()=>{macro=next.A; Go(1);}));
            else if(next.Type==96 && !Pad.Macros[next.A].SequenceEqual(live.Profile.Macros[next.A]))
                panel.Children.Add(Primary("Makro ve atamayı birlikte incele",()=>Go(7)));
            else if(SingleKey.Supported(next) && !Local.Locked(selected))
                panel.Children.Add(Primary("Yazmayı incele",async()=>await Transfer(selected,false)));
            else panel.Children.Add(Notice("Bu atama yalnız taslakta kullanılabilir."));
            panel.Children.Add(Space(6));
            panel.Children.Add(ActionButton("Taslak değişikliğini geri al",()=>{Pad.Keys[selected]=before;Edited();}));
        }
        if(CanUndo && undo?.Key==selected) {
            panel.Children.Add(Space(8));
            panel.Children.Add(ActionButton($"Geri yükle  ·  {undo.Value.Before.Profile.Keys[selected].Label}",async()=>await Transfer(selected,true)));
        }
        return panel;
    }

    private async Task Transfer(int id,bool reverse)
    {
        if(busy || !MatchesProfile || !Visible.Contains(id) || Local.Locked(id) || Owner==null) return;
        if(replug!=null) {status="Önce bağlantı testini bitir veya durdur.";Render();return;}
        var expected=live!;
        if(!reverse && id!=selected) return;
        if(reverse && (!CanUndo || undo?.Key!=id)) return;
        var previous=reverse?undo!.Value.Before:null;
        var target=previous?.Profile.Keys[id]??Pad.Keys[id];
        var start=expected.Profile.Keys[id];
        if(!reverse && target.Type==96 && !Pad.Macros[target.A].SequenceEqual(expected.Profile.Macros[target.A])) return;
        try {SingleKey.Guard(expected,expected,id,target,previous);}
        catch(Exception e) {status=e.Message;Render();return;}
        bool oneShot=!Device.Writable;
        if(!ConfirmAssignment(id,start,target,reverse,oneShot)) return;
        if(!ReferenceEquals(expected,live) || !MatchesProfile || busy || !oneShot && !Device.Writable ||
            !reverse && (selected!=id || Pad.Keys[id]!=target) || reverse && undo?.Before!=previous) {
            status="Seçim veya bağlantı değişti. Yazma iptal edildi.";Render();return;
        }
        busy=true;
        status="Yedekleme ve USB doğrulaması sürüyor…";
        Render();
        try {
            live=(await Task.Run(()=>WriteConfirmed(oneShot,()=>
                SingleKey.Apply(expected,id,target,BackupDirectory,undo:previous)))) with {Presets=expected.Presets};
            undoEdit=null;
            undo=reverse?null:(expected,id);
            if(reverse && Pad.Keys[id]==start) {Pad.Keys[id]=target;dirty=true;}
            status=$"{Position(id)}   ·   {target.Label} cihazdan doğrulandı. Yedek alındı.";
        }
        catch(Exception ex) {
            DetachPad();
            status="İşlem sonrasında cihazı tekrar oku.";
            MessageBox.Show(Owner!,ex.Message+"\n\n"+status+"\n"+BackupDirectory,"Starlit Pad",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        finally {busy=false;Render();}
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace StarlitPad;

internal partial class Editor
{
    internal static void CheckOffline()
    {
        static void Require(bool ok,string title) {
            if(!ok) throw new InvalidDataException("Çevrimdışı test · "+title);
        }
        static void Blocked(Action action) {
            try {action();}
            catch(Exception ex) when(ex is InvalidDataException or InvalidOperationException) {return;}
            throw new InvalidDataException("Kilitli işlem kabul edildi.");
        }
        if(Device.Writable) throw new InvalidOperationException("Salt okuma gerekli.");
        ModelChecks.Run();
        var sample=WriteChecks.Sample();
        WriteChecks.Run(sample);
        TestDialInputs(sample);
        var editor=new Editor {directions=new DialChoice?[3]};
        Device.EnableWrites();
        editor.LoadDevice(sample);
        Require(!Device.Writable,"Yeni profil yüklenince salt okuma");
        editor.StartModel(PadModel.Primary,true);
        Require(editor.live==null && !Device.Writable && !editor.dirty &&
            editor.Pad.Spec.Targets.All(i=>editor.Local.Locked(i)==(editor.Pad.Keys[i].Type==0)) &&
            editor.Pad.Serialize()==Profile.Parse(editor.Pad.Serialize()).Serialize(),"Çevrimdışı örnek düzen");
        editor.LoadProfile(Profile.Parse(sample.Profile.Serialize()),"Sanal profil");
        editor.CheckDials();
        var local=LocalSettings.Current;
        var oldLock=new LocalSettings([1],[],"Kilitli");
        var lamp=oldLock with {EditableLeds=[1]};
        Require(oldLock.LedLocked(0) && lamp.Locked(0) && !lamp.LedLocked(0),"LED istisnası");
        var colorOnly=Profile.Parse(sample.Profile.Serialize());
        colorOnly.Colors[0]="24E1D0";
        Blocked(()=>oldLock.CheckDraft(colorOnly,sample.Profile));
        lamp.CheckDraft(colorOnly,sample.Profile);
        colorOnly.Keys[0]=new(48,181,0,0);
        Blocked(()=>lamp.CheckDraft(colorOnly,sample.Profile));
        Blocked(()=>lamp.Allow(0,colorOnly.Keys[0]));
        var defaults=LocalSettings.Default;
        Require(defaults.LockedKeys.Length==0 && defaults.ReservedMacros.Length==0 &&
            Commands(defaults).Count(x=>x.Item.Type==96)==16,"Genel sürüm varsayılanları");
        editor.SetLayout(false);
        var map=PadInput.KeyMap(editor.Pad);
        Require(map.Count==12-local.LockedKeys.Length && map.Values.All(i=>!local.Locked(i)),"Tuş testi kapsamı");
        Require(PadInput.IsPad(@"\\?\HID#VID_0819&PID_D18A&MI_01#test") &&
            !PadInput.IsPad(@"\\?\HID#VID_0819&PID_D18A&MI_02#test") &&
            !PadInput.IsPad(@"\\?\HID#VID_0819&PID_D18B&MI_01#test"),"Klavye ayrımı");
        var key=map.Values.First();
        var slot=Enumerable.Range(0,16).First(i=>!local.Reserved(i));
        var direct=new Editor {directions=new DialChoice?[3]};
        Button SaveButton()=>Find<Button>(direct).Single(b=>
            System.Windows.Automation.AutomationProperties.GetName(b)=="Cihaza kaydet");
        direct.StartModel(PadModel.Primary,true);
        direct.CaptureTestView("DosyaKaydi",960,560);
        Require(!SaveButton().IsEnabled && direct.DirectChanges()==null,"Bağlantısız kayıt kapalı");
        direct.LoadDevice(sample);
        direct.SelectKey(key);
        direct.CaptureTestView("DogrudanKaydet",960,560);
        Require(SaveButton().IsEnabled && !SaveButton().IsDefault && direct.DirectChanges() is {Plan.Changed:false},
            "Doğrudan kayıt açık, kendiliğinden yazma yok");
        var input=Find<ComboBox>(direct).Single();
        input.SelectedIndex=0;
        Require(direct.DirectChanges()==null && direct.pendingInput!=null,"Geçersiz atamayı koru");
        input.SelectedIndex=30;
        Require(direct.DirectChanges()?.Plan.Assignments==1 && direct.Pad.Keys[key]!=sample.Profile.Keys[key],
            "Son tuş seçimi ara işlem gerektirmez");
        direct.SelectKey(17);
        direct.CaptureTestView("DugmeKaydi");
        Find<Button>(direct).Single(b=>Equals(b.Content,"Medya")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(direct.DirectChanges()?.Plan.Assignments==2 && direct.Pad.Keys[17].Type==48,"Yön ve tuş birlikte");
        direct.SelectKey(key);
        direct.Go(2);direct.SelectEffect(5);
        direct.hexBox!.Text="FF";
        Require(direct.DirectChanges()==null && direct.colorPending,"Eksik renk diğer yazımları da engeller");
        direct.hexBox.Text="F36232";
        var directBatch=direct.DirectChanges();
        Require(directBatch?.Plan is {Assignments:2,Global:true,Leds:1} && directBatch.Plan.SendsColor(key) &&
            direct.Pad.Colors[key]=="F36232" && !Device.Writable,"Renk doğrudan kayda dahil");
        direct.busy=true;
        Require(direct.DirectChanges()==null,"İkinci yazma engellendi");
        direct.busy=false;
        direct.DetachPad();
        Require(direct.DirectChanges()==null,"Bağlantı kopunca yazma engellendi");
        var folder=Directory.CreateTempSubdirectory("StarlitPad-test-").FullName;
        var activeFile=LocalFile(folder,0);
        var otherFile=LocalFile(folder,1);
        var recentFile=Path.Combine(folder,"StarlitPad-P1-Son.json");
        var customFile=Path.Combine(folder,"Profilim.json");
        var digest=Path.ChangeExtension(customFile,".sha256");
        try {
            direct.LoadDevice(sample);
            direct.StoreLocal(folder,1,false);
            var untouched=File.ReadAllText(otherFile);
            var rgbSeed=sample.Raw.ToArray();
            rgbSeed[177]=5;
            var startImage=Device.ReadBackup(rgbSeed);
            var device=new WriteChecks.Simulator(startImage);
            direct.LoadDevice(startImage);
            direct.Pad.Macros[slot]=[new(2,true,225,35),new(2,false,225,0)];
            direct.Pad.Keys[key]=new(96,(byte)slot,1,0);
            direct.Pad.Keys[17]=new(48,233,0,0);
            direct.Pad.Colors[key]="36BAF0";
            var mixed=direct.DirectChanges()??throw new InvalidDataException("Karma kayıt hazırlanamadı.");
            Require(mixed.Rows.Length==4 && mixed.Skipped==0,"Karma kayıt kapsamı");
            var written=mixed.Plan.Execute(device.Read,device.Send);
            direct.live=written;
            direct.SaveVerifiedProfile(folder,0,mixed.Rows.Length);
            Require(device.Trace.Count==5 && written.Profile.Serialize()==direct.Pad.Serialize() &&
                File.ReadAllText(activeFile)==written.Profile.Serialize() &&
                File.ReadAllText(recentFile)==written.Profile.Serialize() &&
                direct.status.Contains("4 değişiklik") && !direct.dirty,"Karma kayıtta iki JSON doğrulandı");
            var restored=mixed.Plan.Reverse().Execute(device.Read,device.Send);
            Require(device.Trace.Count==10 && restored.Same(startImage) &&
                File.ReadAllText(activeFile)==written.Profile.Serialize() &&
                File.ReadAllText(recentFile)==written.Profile.Serialize(),"Geri alma yalnız cihazı etkiledi");
            direct.LoadDevice(restored);
            direct.SaveVerifiedProfile(folder,0);
            Require(File.ReadAllText(activeFile)==startImage.Profile.Serialize() &&
                File.ReadAllText(recentFile)==startImage.Profile.Serialize() &&
                File.ReadAllText(otherFile)==untouched,"Geri alınmış profil iki dosyayla eşleşti");
            direct.LoadDevice(sample);
            direct.Pad.Name="Deneme";
            direct.Pad.Colors[key]="ABCDEF";
            direct.SaveVerifiedProfile(folder,1);
            var localCopy=Profile.Parse(File.ReadAllText(activeFile));
            Require(localCopy.Name=="Deneme" && localCopy.Colors[key]==sample.Profile.Colors[key] &&
                direct.dirty && File.ReadAllText(recentFile)==localCopy.Serialize(),
                "İki kayıt yalnız doğrulanan renkleri içerir");
            direct.LoadDevice(sample);
            direct.SaveVerifiedProfile(folder,0);
            Require(!direct.dirty && File.ReadAllText(activeFile)==sample.Profile.Serialize() &&
                File.ReadAllText(recentFile)==sample.Profile.Serialize() && File.ReadAllText(otherFile)==untouched,
                "Etkin profil ve son JSON güncellendi, diğer profil korundu");
            StoreProfile(customFile,localCopy,false);
            RememberJson(folder,0,customFile,localCopy.Serialize());
            direct.SaveVerifiedProfile(folder,0);
            Require(!direct.dirty && File.ReadAllText(customFile)==sample.Profile.Serialize(),"Seçilen JSON güncel");
            StoreProfile(customFile,localCopy,true);
            direct.SaveVerifiedProfile(folder,0);
            Require(direct.dirty && direct.status.Contains("Son JSON yazılamadı") &&
                File.ReadAllText(customFile)==localCopy.Serialize(),"Dışarıdan değiştirilen dosya korunur");
            RememberJson(folder,0,customFile,localCopy.Serialize());
            File.WriteAllText(digest,"test");
            direct.SaveVerifiedProfile(folder,0);
            Require(direct.dirty && File.ReadAllText(customFile)==localCopy.Serialize() &&
                !ExternalProfile(folder,customFile) && !ExternalProfile(folder,otherFile),
                "Otomatik yedek ve diğer kayıtlar son JSON olamaz");
            direct.SaveVerifiedProfile(activeFile,0);
            Require(direct.dirty && direct.status.Contains("başarısız") &&
                File.ReadAllText(activeFile)==sample.Profile.Serialize(),"Yerel hata önceki kaydı korur");
        } finally {
            File.Delete(LastPath(folder,0));File.Delete(digest);File.Delete(customFile);File.Delete(recentFile);
            File.Delete(activeFile);File.Delete(otherFile);
            Directory.Delete(folder);
        }
        var before=editor.Pad.Serialize();
        foreach(int n in local.LockedKeys)
            Require(!editor.AssignQuick(n-1,new(32,0,4,0)),"Kilitli tuş");
        foreach(int m in local.ReservedMacros) {
            var blocked=new Binding(96,(byte)m,1,0);
            Require(!editor.AssignQuick(key,blocked) && !Commands(local).Any(c=>c.Item==blocked),"Kilitli makro seçimi");
            Blocked(()=>SingleKey.Report(key,blocked));
            var bad=Profile.Parse(before);
            bad.Macros[slot]=[new(4,false,255,0)];
            bad.Macros[m]=[new(4,false,1,0)];
            var incoming=MacroFile.Read(MacroFile.Write(bad.Macros));
            Blocked(()=>editor.MergeSlots(incoming,true));
            Blocked(()=>editor.MergeSlots(incoming,false));
            Blocked(()=>local.CheckDraft(bad,null));
            Blocked(()=>PadEdit.MacroSet(sample,bad));
            Require(editor.Pad.Serialize()==before,"İçe aktarma kısmi uygulandı");
        }
        Require(editor.InspectDraft().Count==0,"Geçerli taslak");
        editor.Pad.Keys[key]=new(96,(byte)slot,1,0);
        Require(editor.InspectDraft() is [{Page:0}],"Boş makro bağlantısı");
        editor.Pad.Macros[slot]=[new(2,true,4,35)];
        editor.Pad.Keys[17]=new(31,19,0,0);
        Require(editor.InspectDraft() is [{Page:0,Index:17},{Page:1}],"Profil komutu ve eksik bırakma");
        var saved=editor.Pad.Serialize();
        editor.Go(7);
        editor.CaptureTestView("Farklar");
        Find<Button>(editor).Single(b=>Equals(b.Content,"Taslağı denetle")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        editor.CaptureTestView("Denetim");
        editor.CaptureTestView("DenetimDar",960,560);
        Require(editor.tab==14 && saved==editor.Pad.Serialize(),"Denetim taslağı değiştirdi");
        Find<Button>(editor).Single(b=>Equals(b.Content,"Makroyu aç")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(editor.macro==slot && editor.tab==1,"Makroya git");
        editor.Pad.Macros[slot].Add(new(2,false,4,0));
        editor.Pad.Keys[17]=sample.Profile.Keys[17];
        Require(editor.InspectDraft().Count==0 && !Device.Writable,"Düzeltilmiş taslak");
        editor.Go(14);editor.CaptureTestView("DenetimTemiz");
        editor.LoadDevice(sample);
        editor.Pad.Keys[key]=new(32,1,6,0);
        editor.Pad.Keys[17]=new(48,233,0,0);
        editor.Go(7);
        editor.CaptureTestView("TopluIncele");
        editor.CaptureTestView("TopluDar",960,560);
        Require(Find<Button>(editor).Single(b=>Equals(b.Content,"Tümünü incele")).IsEnabled &&
            !Device.Writable,"Toplu yazma incelemesi");
        var batch=editor.PrepareBatch(editor.Differences());
        editor.Content=editor.BatchPreview(batch,false,Ui.ActionButton("Vazgeç",null),()=>throw new Exception());
        editor.CaptureTestView("TopluOnay",500,510);
        Require(batch.Rows.Length==2 && !Find<Button>(editor).Single(b=>Equals(b.Content,"2 değişikliği yaz")).IsDefault &&
            !Device.Writable,"Toplu işlem varsayılan onay değil");
        editor.selected=key;
        editor.Go(0);
        editor.CaptureTestView("SeciliTus");
        Require(Find<Button>(editor).Single(b=>Equals(b.Content,"Yazmayı incele")).IsEnabled &&
            !Find<Button>(editor).Any(b=>Equals(b.Content,"Yalnız bu atamayı yaz")),"İki aşamalı izin");
        editor.Go(9);
        editor.CaptureTestView("HizliYazma");
        Require(Find<Button>(editor).Any(b=>Equals(b.Content,"Yazmayı incele")),"Hızlı atama incelemesi");
        editor.Content=editor.AssignmentPreview(key,sample.Profile.Keys[key],editor.Pad.Keys[key],
            false,true,Ui.ActionButton("Vazgeç",null),()=>throw new Exception("Onaysız işlem"));
        editor.CaptureTestView("TekOnay",444,390);
        Require(!Find<Button>(editor).Single(b=>Equals(b.Content,"Yalnız bu atamayı yaz")).IsDefault &&
            !Device.Writable,"Onay varsayılan olamaz");
        editor.Pad.Keys[key]=new(31,19,0,0);
        editor.Go(0);editor.UpdateLayout();
        Require(!Find<Button>(editor).Any(b=>Equals(b.Content,"Yazmayı incele")),"Yalnız taslak komutu");
        var simulated=WriteConfirmed(true,()=>WriteChecks.OneKey(sample,key,new(32,1,6,0)));
        Require(!Device.Writable && sample.HasChange(simulated,key,new(32,1,6,0)) &&
            simulated.Profile.Keys[17]==sample.Profile.Keys[17],"Yalnız seçili atama");
        try {WriteConfirmed(true,()=>throw new IOException("Sanal kesinti"));throw new Exception();}
        catch(IOException) {}
        Require(!Device.Writable,"Hata sonrası salt okuma");
        Blocked(()=>WriteConfirmed(false,()=>sample));
        var run=new DirectionRun();
        Blocked(()=>run.Record(20));
        run.Record(17);Blocked(()=>run.Record(17));
        foreach(int move in new[]{18,21,20,23,24}) run.Record(move);
        Require(run.Step==6 && run.Result is [{Reversed:true,Measured:true},{Reversed:false,Measured:true},
            {Reversed:true,Measured:true}],"Üç düğmenin yönü");
        Blocked(()=>run.Record(23));
        var image=sample with {Presets=Enumerable.Range(1,6).ToDictionary(i=>i,
            i=>new byte[]{1,0,(byte)i,4,2,0,0,7,255,255,255})};
        var test=new ReplugTest(image);
        Require(test.Compare(image).Contains("algılanmadı"),"Bağlantı kesilmeden sonuç yok");
        test.Removed=true;
        Require(test.Compare(image).Contains("Altı önayar da aynı") &&
            test.Compare(sample).Contains("Karşılaştırılamayan"),"Önayar farkları");
        foreach(var (offset,name) in new[]{(2,"atama"),(100,"tuş rengi"),(178,"ışık efekti"),(256,"makro alanı"),(4289,"Profil")}) {
            var changed=image with {Raw=image.Raw.ToArray()};
            changed.Raw[offset]^=1;
            Require(test.Compare(changed).Contains(name),"Yeniden bağlantı · "+name);
        }
        var other=image with {Presets=new(image.Presets)};
        other.Presets[3]=image.Presets[3].ToArray();other.Presets[3][3]--;
        Require(test.Compare(other).Contains("önayar 3"),"Değişen önayar");
        Require(Device.ReadBackup(image.Raw).Same(image),"Ham yedek");
        Blocked(()=>Device.ReadBackup(image.Raw[..200]));
        var invalid=image.Raw.ToArray();invalid[4284]=0;
        Blocked(()=>Device.ReadBackup(invalid));
        editor.LoadDevice(image);
        foreach(int n in local.EditableLeds) {
            int i=n-1;
            editor.Go(2);editor.SelectEffect(5);editor.SelectKey(i);
            Require(editor.selected==i && editor.leds.ContainsKey(i),"RGB seçildi");
            editor.paintInk="24E1D0";editor.PaintKey(i);
            Require(editor.Pad.Colors[i]=="24E1D0" && editor.Pad.Keys[i]==image.Profile.Keys[i],"Fırça atama koruması");
            var layout=editor.LayoutFromPad();editor.UseRamp(Ramps[0].Stops);
            Require(editor.Pad.Colors[i]!="24E1D0","Kilitli atama için palet");
            editor.UseLayout(layout);Require(editor.Pad.Colors[i]=="24E1D0","LED dosyası geri alma");
            editor.Go(0);editor.SelectKey(i);Require(editor.selected!=i,"Atama korunuyor");
            editor.LoadDevice(image);
        }
        editor.Go(15);editor.CaptureTestView("DonanimTestleri",960,560);
        editor.Go(2);editor.SelectEffect(6,true);
        Require(editor.Pad.Mode==6 && PadEdit.Lighting(image,editor.Pad).Global && !Device.Writable,"Efekt 06 taslağı");
        Require(Enumerable.Range(0,12).All(i=>StripeTone(i,editor.StripePreset).R>0),"06 tüm tuşlarda sabit");
        editor.CaptureTestView("Efekt06Taslak");
        editor.Go(16);editor.CaptureTestView("Bakim",960,560);
        if(editor.Library.Templates.Length==6) {
            var prior=editor.Pad.Serialize();
            var reset=editor.FirstSetup();
            local.CheckDraft(reset,image.Profile);
            Require(reset.Mode==4 && reset.Keys[key]==editor.Library.Templates[0][key],"Başlangıç profili");
            editor.PrepareDraft(reset,"Test");editor.RevertDraft();
            Require(editor.Pad.Serialize()==prior && !Device.Writable,"Başlangıç taslağı geri alma");
        }
        File.WriteAllText("offline-check.txt",$"OK · {PadModel.All.Length} model, {12-Enumerable.Range(0,12).Count(local.LedLocked)} tek LED ve geri alma, atama kilidi, doğrulanmış ham yedek, Efekt 06, 3 basma ve bırakma, 6 yön, 9 hücre ve tek atama adresi, oturum sayaçları, yeniden bağlantı, sanal USB, doğrudan kayıt, yerel profil ve son JSON, tek onayla karma yazma, her pakette kesinti ve geri alma, kilitli LED koruması, tek atama, kesintide salt okumaya dönüş, yönler, {map.Count} fiziksel tuş eşlemesi, taslak denetimi, engelli içe aktarma ve genel sürüm varsayılanları. {local.LockedKeys.Length} kilitli tuş, {local.ReservedMacros.Length} kilitli makro. USB bağlantısı açılmadı.");
    }
}

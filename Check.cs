using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StarlitPad;

// Arayüz testi pencere açmaz. USB üzerinden yalnızca okuma sorguları yapılır.
internal partial class Editor
{
    private static void DeleteEmptyTestFolder(string folder)
    {
        // Windows can keep a delete-pending file alive briefly after File.Delete.
        for(int attempt=0;;attempt++) {
            try {Directory.Delete(folder);return;}
            catch(IOException ex) when((ex.HResult & 0xffff)==145 && attempt<10) {
                Thread.Sleep(75);
            }
        }
    }
    private void CheckDials()
    {
        static void Require(bool ok) {
            if(!ok) throw new InvalidDataException("Yön ölçümü veya komut eşlemesi tutarsız.");
        }
        static void Reject(Action action) {
            try {action();}
            catch(InvalidDataException) {return;}
            throw new InvalidDataException("Belirsiz yön kabul edildi.");
        }
        var sample=PadModel.Primary.Empty();
        var saved=Pad.Serialize();
        foreach(int start in new[]{16,19,22}) {
            int n=(start-16)/3;
            byte a=new byte[]{233,181,205}[n], b=new byte[]{234,182,183}[n];
            sample.Keys[start+1]=new(48,a,0,0);
            sample.Keys[start+2]=new(48,b,0,0);
            Require(DialProbe.Eligible(sample,start));
            Require(DialProbe.Decode(sample,start,[3,0,0])==0);
            int first=DialProbe.Decode(sample,start,[3,a,0]);
            int second=DialProbe.Decode(sample,start,[3,b,0]);
            Require(first==start+1 && second==start+2);
            Reject(()=>DialProbe.Resolve(start,first,first));
            Reject(()=>DialProbe.Decode(sample,start,[1,a,0]));
            Reject(()=>DialProbe.Decode(sample,start,[3,226,0]));
            Reject(()=>DialProbe.Decode(sample,start,[3,b]));
            sample.Keys[0]=sample.Keys[start+1];
            Require(!DialProbe.Eligible(sample,start));
            sample.Keys[0]=new(0,0,0,0);
            directions[n]=DialProbe.Resolve(start,second,first);
            Require(DialIndex(first)==first && DialIndex(second)==second);
            directions[n]=DialProbe.Resolve(start,first,second);
            Require(DialIndex(first)==second && DialIndex(second)==first && DialIndex(start)==start);
            Require(Position(second)==Catalog.Position(first) && Position(first)==Catalog.Position(second));
            Require(Catalog.Visible.All(i=>DialIndex(DialIndex(i))==i));
            Require(Pad.Serialize()==saved);
        }
        foreach(var (id,command,_) in Commands(Local).Where(c=>c.Item.Type==31 && c.Id<80040)) {
            Require(id==80020+command.A);
            Require(Commands(Local,false).Single(c=>c.Id==id).Item.A==new byte[]{0,3,5,6,4,1,2}[command.A]);
        }
    }
    private void CaptureTestView(string file,int w=1320,int h=864)
    {
        Measure(new Size(w,h));
        Arrange(new Rect(0,0,w,h));
        UpdateLayout();
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(this);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var s=File.Create(file+".png"); encoder.Save(s);
    }
    private static IEnumerable<T> Find<T>(DependencyObject parent) where T:DependencyObject
    {
        if(parent is T t) yield return t;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
            foreach(var child in Find<T>(VisualTreeHelper.GetChild(parent,i))) yield return child;
    }
    internal static void Check()
    {
        static void Assert(bool ok,string message)
        {
            if(!ok) throw new Exception(message);
        }
        static void Reject(Action operation)
        {
            try {operation();}
            catch(Exception ex) when (ex is InvalidOperationException or InvalidDataException) { return; }
            throw new Exception("Geçersiz işlem kabul edildi.");
        }
        Assert(!Device.Writable,"Başlangıç salt okunur olmalı.");
        Reject(Device.RequireWrites);
        var Local=LocalSettings.Current;
        var device=Device.ReadImage();
        Assert(Local.ReservedMacros.All(m=>device.Profile.Macros[m].Count==0),"Kilitli makro boş değil.");
        File.WriteAllLines("onayarlar.txt",device.Presets.Select(row=>$"{row.Key}  {Convert.ToHexString(row.Value)}"));
        WriteChecks.Run(device);
        var defaults=LocalSettings.Default;
        Assert(Enumerable.Range(0,12).All(i=>!defaults.Locked(i)) &&
            Enumerable.Range(0,16).All(i=>!defaults.Reserved(i)),"Genel sürüm varsayılanları");
        // A hidden WPF source exercises the startup path without interacting with the desktop.
        using(var hidden=new HwndSource(new HwndSourceParameters("Starlit read test"){
            WindowStyle=0,Width=960,Height=560 })) {
            var startup=new Editor();
            var frame=new DispatcherFrame();
            Exception? error=null;
            var timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(20)};
            timeout.Tick+=(_,_)=>frame.Continue=false;
            startup.Loaded+=async (_,_)=>{
                try {await startup.DetectUsb(true);}
                catch(Exception ex) {error=ex;}
                finally {frame.Continue=false;}
            };
            timeout.Start();
            hidden.RootVisual=startup;
            Dispatcher.PushFrame(frame);
            timeout.Stop();
            if(error!=null) throw error;
            Assert(startup.attachedId==PadModel.MainId && startup.MatchesProfile && device.Same(startup.live!) &&
                startup.usbReport?.Ports.Any(x=>x.Id==PadModel.MainId)==true && !Device.Writable,
                "Otomatik açılış ve ikinci okuma · "+startup.status);
            hidden.RootVisual=null;
        }
        Assert(Device.ReadIfChanged(device)==null,"Profil veya ışık değişti");
        var json=device.Profile.Serialize();
        var editor=new Editor {directions=new DialChoice?[3]};
        editor.LoadDevice(device);
        editor.Render();
        var p=editor.Pad;
        Assert(p.Serialize()==json,"Taslak dönüşümü");
        var bytes=new byte[4096];
        bytes[1]=1;
        bytes[256]=80; bytes[258]=66; bytes[259]=4; bytes[262]=130; bytes[263]=4;
        var decoded=Device.DecodeMacros(bytes);
        Assert(decoded[0].Count==2 && decoded[0][0]==new Step(2,true,4,80)
            && !decoded[0][1].Down && decoded[0][1].Label=="A","Makro adresi");
        Assert(MacroFile.Read(MacroFile.Write(decoded))[0].SequenceEqual(decoded[0]),"SDTech dosya dönüşümü");
        bytes[1]=20;
        Reject(()=>Device.DecodeMacros(bytes));
        Reject(()=>Device.Snapshot((req,reply)=>65));
        void Layout(int w=1320,int h=864)
        {
            editor.Measure(new Size(w,h));
            editor.Arrange(new Rect(0,0,w,h));
            editor.UpdateLayout();
        }
        void Capture(string file,int w=1320,int h=864)=>editor.CaptureTestView(file,w,h);
        void Click(string label)
        {
            Layout();
            Find<Button>(editor).Single(b=>Equals(b.Content,label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        Capture("StarlitPad");
        Capture("AtamalarDar",960,560);
        Click("Donanım testleri");
        Assert(editor.tab==15 && !Device.Writable,"Ana ekran donanım testleri");
        editor.Go(0);
        foreach(var size in new[]{(1320,864),(960,560),(1190,740)}) {
            Layout(size.Item1,size.Item2);
            var apply=Find<Button>(editor).SingleOrDefault(b=>Equals(b.Content,"Taslağa işle"));
            if(apply!=null) {
                var box=apply.TransformToAncestor(editor).TransformBounds(new Rect(0,0,apply.ActualWidth,apply.ActualHeight));
                Assert(box.Bottom<=size.Item2-37,"İlk atama düğmesi sığmadı");
            }
            var square=Find<Button>(editor).Where(b=>b.ToolTip is string label && label.StartsWith("Tuş ")).ToArray();
            Assert(square.Length==12 && square.All(b=>b.ActualWidth==96 && b.ActualHeight==96),"Kare tuş oranı");
            foreach(var button in square) {
                var box=button.TransformToAncestor(editor).TransformBounds(new Rect(0,0,96,96));
                Assert(Math.Abs(box.Width-box.Height)<.01 && box.Bottom<size.Item2 && box.Left>0,"Tuş kesildi");
            }
        }
        foreach(var id in Catalog.Visible)
        {
            var prior=editor.selected;
            editor.SelectKey(id);
            Layout(960,560);
            Assert(editor.selected==(Local.Locked(id)?prior:id),"Seçim kilidi");
        }
        Capture("Dugme");
        editor.SelectKey(17); Capture("Yon");
        Click("Düğme yönlerini kontrol et"); Capture("YonTesti");
        Assert(editor.tab==13 && editor.selected==16,"Yön paneli");
        Click("Düğme 3");Capture("YonDar",960,560);Assert(editor.selected==22,"Üçüncü düğme");
        editor.Go(4); Capture("Cihaz");
        Click("Donanım testleri");Capture("DonanimTestleri");Capture("DonanimDar",960,560);
        Assert(Find<Button>(editor).Single(b=>Equals(b.Content,"Basma testi")).IsEnabled==(new PressRun(device.Profile).Total>0),"Basma uygunluğu");
        Assert(editor.testResults==null && !Device.Writable,"Başlangıç testi kapalı");
        Click("Cihaza dön");
        Click("Bakım ve kurtarma");Capture("Bakim");Click("Cihaza dön");
        Click("Düğme yönleri");Assert(editor.tab==13,"Cihaz yön testi");
        editor.Go(4);
        Click("Kullanım kılavuzu");Capture("Kilavuz");Click("Cihaz bilgilerine dön");
        editor.Go(3); Capture("Profiller");
        var testKey=Enumerable.Range(0,12).First(i=>!Local.Locked(i));
        var replacement=new Binding(32,0,device.Profile.Keys[testKey].B==4?(byte)5:(byte)4,0);
        var changed=device with { Raw=device.Raw.ToArray(),Profile=Profile.Parse(json) };
        changed.Profile.Keys[testKey]=replacement;
        SingleKey.Report(testKey,replacement)[9..13].CopyTo(changed.Raw,4*testKey);
        Assert(!SingleKey.Supported(new(32,0,104,0)) && SingleKey.Supported(replacement),"Klavye aralığı");
        SingleKey.Guard(device,device,testKey,replacement);
        SingleKey.Guard(changed,changed,testKey,p.Keys[testKey],device);
        editor.LoadProfile(changed.Profile,"Örnek taslak");
        editor.Render();
        Assert(editor.selected==testKey && editor.FooterLabel().Contains("1 farklı atama"),"Karşılaştırma");
        Capture("TekTus");
        Click("Taslak değişikliğini geri al");
        Assert(editor.Pad.Serialize()==json,"Taslak geri alma");
        editor.LoadDevice(device);
        p=editor.Pad;
        var folder=Path.Combine(Path.GetTempPath(),"StarlitPad-"+Guid.NewGuid().ToString("N"));
        var file=SingleKey.Backup(device,folder);
        try {
            var restored=SingleKey.VerifiedBackup(file+".bin");
            Assert(restored.Same(device) && restored.Profile.Serialize()==json,"Tam profil yedeği");
            Local.CheckDraft(restored.Profile,device.Profile);
            var prev=SingleKey.Recovery(changed,file+".bin");
            Assert(prev.Key==testKey && prev.Before.Same(device),"Tek tuş kurtarma");
            changed.Raw[63]^=1;
            Reject(()=>SingleKey.Recovery(changed,file+".bin"));
            Reject(()=>SingleKey.Guard(changed,changed,testKey,p.Keys[testKey],device));
            changed.Raw[63]^=1;
            File.WriteAllText(file+".sha256",new string('0',64));
            Reject(()=>SingleKey.VerifiedBackup(file+".bin"));
            Reject(()=>SingleKey.Recovery(changed,file+".bin"));
        }
        finally {
            foreach(var suffix in new[]{".bin",".json",".sha256"}) File.Delete(file+suffix);
            DeleteEmptyTestFolder(folder);
        }
        foreach(var number in Local.LockedKeys) {
            int i=number-1;
            Reject(()=>SingleKey.Report(i,replacement));
            Reject(()=>SingleKey.Guard(device,device,i,replacement));
            var draft=Profile.Parse(json);
            draft.Keys[i]=new Binding(32,0,draft.Keys[i].B==5?(byte)4:(byte)5,0);
            Reject(()=>Local.CheckDraft(draft,device.Profile));
            draft=Profile.Parse(json);
            draft.Colors[i]=draft.Colors[i]=="AABBCC"?"FFFFFF":"AABBCC";
            if(Local.LedLocked(i)) Reject(()=>Local.CheckDraft(draft,device.Profile));
            else Local.CheckDraft(draft,device.Profile);
        }
        foreach(int slot in Local.ReservedMacros) {
            Reject(()=>SingleKey.Report(testKey,new Binding(96,(byte)slot,1,0)));
            var draft=Profile.Parse(json);
            draft.Macros[slot].Add(new Step(2,true,4,50));
            Reject(()=>Local.CheckDraft(draft,device.Profile));
            editor.macro=slot; editor.Go(1); Layout();
            Assert(!Find<Button>(editor).Any(b=>Equals(b.Content,"Adım ekle")),"Makro kilidi");
            Capture("Kilit");
        }
        foreach(bool developer in new[]{true,false})
        {
            editor.SetLayout(developer);editor.Edited();
            Local.CheckDraft(p,device.Profile);
            Assert(p.Keys.Skip(12).SequenceEqual(device.Profile.Keys.Skip(12)),"Düğme atamaları");
            Assert(p.Keys.Take(12).Select((key,i)=>Local.Locked(i)?key==device.Profile.Keys[i]:SingleKey.Supported(key)).All(ok=>ok),"Hazır düzen");
            Capture(developer?"Kodlama":"Sayisal");
        }
        editor.SelectKey(testKey); Layout();
        Click("Klavye");Capture("KlavyeTam");
        Click("F7");
        Assert(p.Keys[testKey]==new Binding(32,0,64,0),"Ekran klavyesi");
        Click("Klavyeyi kapat");
        Click("Medya");
        Click("Taslağa işle");
        Assert(p.Keys[testKey].Type==48,"Medya ataması");
        Click("Fare");Click("Sol tık");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(16,1,0,0),"Fare ataması");
        Click("Pad");Click("Sonraki efekt");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(31,1,0,0),"Efekt ataması");
        Capture("PadIslevleri");
        editor.Go(8);Capture("EfektKodu");editor.Go(0);
        Assert(EffectHint(1,4).Contains("Tuşa özel") && EffectHint(2,1).Contains("hız") &&
            EffectHint(5,0).Contains("kapalı") && EffectHint(19,2).Contains("yerel"),"V101 önizleme");
        Click("Kısayol");Click("Kopyala  ·  Ctrl + C");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(32,1,6,0),"Kısayol ataması");
        Click("Kısayol");Click("Sonraki yerel profil");Capture("ProfilKisayolu");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(32,1,78,0),"Sonraki yerel profil tuşu");
        Click("Kısayol");Click("Önceki yerel profil");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(32,1,75,0),"Önceki yerel profil tuşu");
        Click("Pad");Click("Sonraki profil");Click("Taslağa işle");
        Assert(p.Keys[testKey]==new Binding(31,19,0,0) && !SingleKey.Supported(p.Keys[testKey]),"SDTech profil tuşu yalnız taslak");
        Capture("ProfilKodu");
        Click("Makro");Layout();
        Find<ComboBox>(editor).Last().SelectedIndex=2;Click("Taslağa işle");
        Assert(p.Keys[testKey].Type==96 && p.Keys[testKey].C==2 && !Local.Reserved(p.Keys[testKey].A),"Döngü seçimi");
        Capture("Tekrar");
        editor.LoadDevice(device);p=editor.Pad;
        editor.SelectKey(testKey);editor.Go(2); Layout();
        editor.SelectEffect(5); Layout();
        Find<TextBox>(editor).First(b=>b.MaxLength==6).Text="AABBCC";
        Click("Tüm LED’lere uygula");
        Assert(p.Colors.Take(12).Select((c,i)=>c==(Local.LedLocked(i)?device.Profile.Colors[i]:"AABBCC")).All(ok=>ok),"Renkler");
        Capture("RgbYaz");
        foreach(int number in Local.EditableLeds) {
            int i=number-1;
            editor.LoadDevice(device);editor.Go(2);editor.SelectEffect(5);Layout();
            var cap=Find<Button>(editor).Single(b=>b.ToolTip is string text && text.StartsWith(Catalog.Position(i)+" ·"));
            Assert(!cap.AllowDrop && cap.Focusable && editor.leds.ContainsKey(i),"Ataması kilitli tuşta LED seçimi");
            cap.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Layout();
            Assert(editor.selected==i && editor.hexBox!=null,"RGB seçimi");
            var color=editor.Pad.Colors[i]=="24E1D0"?"798FFF":"24E1D0";
            editor.hexBox!.Text=color;Click("Tuşa uygula");Layout();
            Capture("YalnizRGB");
            Assert(editor.Pad.Colors[i]==color && editor.Pad.Keys.SequenceEqual(device.Profile.Keys)
                && !Device.Writable && editor.LayoutFromPad().Colors[i]==color,"Yalnız ışık taslağı");
            Local.CheckDraft(editor.Pad,device.Profile);
            if(device.Profile.Mode==5) {
                var delta=editor.Differences().Single(d=>d.Index==i && d.Page==2);
                Assert(PadEdit.Lighting(device,editor.Pad).OnlyLed==i,"Tek renk farkı");
                delta.Restore();
                Assert(editor.Pad.Serialize()==json,"Tek LED farkından geri dönme");
            }
            editor.Go(0);editor.SelectKey(i);Layout();
            Assert(editor.selected!=i && !editor.AssignQuick(i,replacement),"RGB sonrası atama kilidi");
            var locked=Find<Button>(editor).Single(b=>b.ToolTip is string text && text.StartsWith(Catalog.Position(i)+" ·"));
            Assert(!locked.Focusable && !locked.AllowDrop,"Atama ekranında kilitli");
        }
        editor.LoadDevice(device);
        editor.SelectKey(17); editor.Pad.Keys[17]=new Binding(32,1,4,0);editor.Edited();Capture("DugmeYaz");
        editor.LoadDevice(device);
        editor.SelectKey(testKey);Capture("Klavye",960,560);
        var modeBefore=editor.Pad.Mode;
        editor.Pad.Mode=6;editor.Go(2);Capture("ListeDisi");
        Assert(!Find<Button>(editor).Any(b=>b.IsVisible && b.IsEnabled && Equals(b.Content,"RGB’yi cihaza yaz")),"06 salt okuma");
        editor.Pad.Mode=modeBefore;
        editor.Go(2);Capture("Aydinlatma");
        editor.Go(1);Capture("Makrolar");
        if(!Local.Reserved(editor.macro) && editor.Pad.Steps<=1006) {
            int len=editor.Pad.Steps;
            Click("Adım ekle");
            Capture("MakroYaz");
            var beforeMove=editor.Pad.Macros[editor.macro].ToArray();
            void MoveFirst(string title) {
                Find<Button>(editor).First(b=>b.IsEnabled && Equals(b.ToolTip,title)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
            }
            MoveFirst("Adımı aşağı taşı");
            Assert(editor.Pad.Macros[editor.macro][1]==beforeMove[0],"Adım sırası");
            MoveFirst("Adımı yukarı taşı");
            Assert(editor.Pad.Macros[editor.macro].SequenceEqual(beforeMove),"Adım sırasını geri alma");
            Assert(editor.Pad.Steps==len+2,"Makro ekleme");
        }
        editor.LoadDevice(device);
        editor.Go(2);Layout();
        if(editor.Pad.Mode==6) {editor.SelectEffect(1);Layout();}
        void Effect(string mode) {
            Layout();
            Find<Button>(editor).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==mode)
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Layout();
        }
        var beforeStripe=editor.Pad.Serialize();
        var wasDirty=editor.dirty;
        Effect("Şeritler");Capture("Seritler");Capture("SeritlerDar",960,560);
        Assert(editor.ShowStripes && !Find<Button>(editor).Any(b=>Equals(b.Content,"RGB’yi cihaza yaz")),"Önizleme yalıtımı");
        Assert(Enumerable.Range(0,12).Where(i=>StripeTone(i,null)!=Colors.Black).SequenceEqual([1,3,5,7,9,11])
            && StripeTone(1,null)==StripeTone(9,null) && StripeTone(1,null)!=StripeTone(3,null),"Şeritler ilk kare");
        Click("Önizlemeyi kapat");
        Assert(!editor.ShowStripes && editor.Pad.Serialize()==beforeStripe && editor.dirty==wasDirty,"Şeritler taslağı değiştirdi");
        if(PadEdit.StripeRecord(editor.StripePreset)) {
            Effect("Şeritler");Click("06 önayarını taslağa al");Capture("SeritlerTaslak");
            Assert(editor.Pad.Mode==6 && !Device.Writable && editor.Pad.Hsv.All(b=>b==255),"06 taslağı");
        }
        Effect("Kapalı");Assert(editor.Pad.Mode==0,"Kapalı");
        Effect("Nefes");Click("Hızlı");
        Assert(PreviewTone(editor.Pad,1,0,0,null)!=PreviewTone(editor.Pad,1,0,1,null),"Nefes önizlemesi");
        Effect("Tepki");
        Assert(PreviewTone(editor.Pad,0,0,0,null)!=PreviewTone(editor.Pad,11,0,0,null),"Tepki önizlemesi");
        Effect("Dalga");
        if(device.Presets.TryGetValue(4,out var wave))
            Assert(editor.Pad.Speed==wave[4] && editor.Pad.Brightness==wave[3],"Efekt önayarı");
        Click("4");Capture("Dalga");
        Effect("Sabit");Click("Tek renk"); Layout();
        var picker=editor.hexBox!;
        var save=Find<Button>(editor).Single(b=>Equals(b.Content,"RGB’yi cihaza yaz"));
        picker.Text="F";
        Assert(editor.colorPending && !save.IsEnabled,"Eksik renk");
        picker.Text=FromHsv(editor.Pad.Hsv)=="00FF00"?"1144AA":"00FF00";
        Assert(editor.colorPending && !save.IsEnabled,"Önizleme cihaza gönderilemez");
        picker.Text="00FF00"; Click("Efekte uygula");
        Assert(!editor.colorPending,"Renk taslağa işlendi");
        Assert(FromHsv(editor.Pad.Hsv)=="00FF00","HSV yeşil");
        Capture("Sabit");
        editor.LoadDevice(device);
        editor.Go(1);Layout();
        var events=Find<ComboBox>(editor).Single(x=>x.Items.Contains("Sol tık"));
        events.SelectedItem="Sol tık"; Click("Adım ekle");
        Assert(editor.Pad.Macros[editor.macro].Last().Type==3,"Fare düğmesi");
        editor.SelectKey(16);
        editor.Go(0);Capture("Dar",1150,720);
        editor.SelectKey(16); Layout();
        var wheel=new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,-120){
            RoutedEvent=UIElement.PreviewMouseWheelEvent};
        Find<Button>(editor).First(b=>b.ToolTip is string label && label.StartsWith(Catalog.Position(16)+" ·")).RaiseEvent(wheel);
        Assert(editor.selected==18 && wheel.Handled,"Tekerlekle yön seçimi");
        editor.CheckDials();
        editor.SelectKey(16);
        Click("↶  Sol");Assert(editor.selected==18,"Ters yön sol");
        Click("Sağ  ↷");Assert(editor.selected==17,"Ters yön sağ");
        Layout();
        var reversedWheel=new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,120){
            RoutedEvent=UIElement.PreviewMouseWheelEvent};
        Find<Button>(editor).First(b=>b.ToolTip is string label && label.StartsWith(Catalog.Position(16)+" ·")).RaiseEvent(reversedWheel);
        Assert(editor.selected==17 && reversedWheel.Handled,"Ters yön tekerlek");
        editor.directions=new DialChoice?[3];
        editor.LoadDevice(device);
        editor.Go(6); Capture("Modeller");
        var filter=Find<TextBox>(editor).Single();
        filter.Text="0816:2476";
        Assert(editor.modelChoice=="0816:2476","Model araması");
        Click("Yeni taslak oluştur");Capture("K16");
        Assert(editor.live==null && !editor.MatchesProfile,"Başka model USB yazımına kapalı");
        editor.SelectKey(15);Click("Klavye");Click("F7");Click("Klavyeyi kapat");
        Assert(editor.Pad.Keys[15].B==64,"Büyük düzen tuşu");
        editor.SelectKey(27);Layout();Assert(editor.selected==27,"Dördüncü düğme");
        editor.Go(2);Layout();
        Assert(editor.leds.Count==16,"Büyük düzen renkleri");
        editor.Go(6);Layout();Click("Diğer kayıtlar   ·   "+PadModel.Other.Length);Capture("Katalog",960,560);
        ModelChecks.Run();
        foreach(var spec in PadModel.All) {
            editor.LoadProfile(spec.Empty(),"Deneme");
            editor.Render();Layout(960,560);
            Assert(!editor.MatchesProfile && Find<Button>(editor).Count(b=>b.ToolTip is string label &&
                label.StartsWith("Tuş "))==spec.Keys,"Model görünümü "+spec.Id);
            editor.Go(2);Layout(960,560);
            Assert(editor.leds.Count==Enumerable.Range(0,spec.Keys).Count(i=>!LocalSettings.For(spec).LedLocked(i)),"Model renkleri "+spec.Id);
        }
        editor.LoadDevice(device);
        editor.Go(3);Click("Yerel profiller");Capture("Yerel");
        try {
            for(int i=0;i<6;i++) {
                editor.StoreLocal(folder,i,false);
                var localDraft=editor.ReadLocal(folder,i);
                Assert(localDraft.Active==i && localDraft.Count==6 && localDraft.Keys.SequenceEqual(device.Profile.Keys) &&
                    localDraft.Colors.SequenceEqual(device.Profile.Colors) && editor.Pad.Serialize()==json,"Profil kopyası");
                Local.CheckDraft(localDraft,device.Profile);
            }
            try {editor.StoreLocal(folder,0,false);throw new Exception("Yerel profil onaysız ezildi.");}
            catch(IOException) {}
            editor.StoreLocal(folder,0,true);
            Reject(()=>editor.StoreLocal(folder,6,false));
            var keyEditor=new Editor();
            keyEditor.LoadDevice(device);
            var originalUsb=device.Profile.Serialize();
            Assert(keyEditor.OpenShortcut(System.Windows.Input.Key.D6,folder) && keyEditor.Pad.Active==5,"Ctrl 6");
            Assert(keyEditor.OpenShortcut(System.Windows.Input.Key.PageDown,folder) && keyEditor.Pad.Active==0,"Sonraki kayıt");
            Assert(keyEditor.OpenShortcut(System.Windows.Input.Key.PageUp,folder) && keyEditor.Pad.Active==5,"Önceki kayıt");
            Assert(!keyEditor.OpenShortcut(System.Windows.Input.Key.D7,folder),"Kısayol aralığı");
            keyEditor.colorPending=true;
            Assert(!keyEditor.OpenShortcut(System.Windows.Input.Key.D2,folder),"Renk düzenlenirken profil kısayolu");
            keyEditor.colorPending=false;
            keyEditor.Go(9);
            Assert(!keyEditor.OpenShortcut(System.Windows.Input.Key.D2,folder),"Tuş yakalamayı koru");
            keyEditor.Go(0);
            File.Delete(LocalFile(folder,0));
            Assert(keyEditor.OpenShortcut(System.Windows.Input.Key.PageDown,folder) && keyEditor.Pad.Active==1,"Boş kaydı atla");
            Assert(keyEditor.OpenShortcut(System.Windows.Input.Key.D1,folder) && keyEditor.Pad.Active==1,"Boş kaydı açma");
            Assert(!Device.Writable && device.Profile.Serialize()==originalUsb && ReferenceEquals(keyEditor.live,device),"Yerel geçiş USB’yi etkiledi");
            File.WriteAllText(LocalFile(folder,1),editor.CopyToProfile(0).Serialize());
            Reject(()=>editor.ReadLocal(folder,1));
        } finally {
            for(int i=0;i<6;i++) File.Delete(LocalFile(folder,i));
            DeleteEmptyTestFolder(folder);
        }
        File.WriteAllText("komutlar.json",System.Text.Json.JsonSerializer.Serialize(Commands(Local)
            .Select(row=>new int[]{row.Item.Type,row.Item.A,row.Item.B,row.Item.C})));
        var library=editor.Library;
        editor.Go(4);Click("SDTech sürümünü denetle");Capture("Paket");
        Assert(device.Status.Length==4,"Cihaz bağlantı bilgisi");
        Assert(SdLibrary.Inspect("bulunmayan.asar").Error!="","Eksik paket");
        Reject(()=>SdLibrary.DecodeLayouts(new byte[32768]));
        if(library.Digest==SdLibrary.KnownFirmware && library.Version=="1.0.3") {
            Assert(library.Languages.Count==10 && library.Templates.Length==6,"Dil ve başlangıç tabloları "+library.Languages.Count);
            Click("Başlangıç düzenlerini gör");Capture("Duzen");
            for(int i=0;i<6;i++) {
                editor.templateIndex=i;editor.templateDials=i%2==1;
                editor.UseTemplate();Local.CheckDraft(editor.Pad,device.Profile);
                Assert(editor.Pad.Keys[testKey]==library.Templates[i][testKey] && !Device.Writable,"Başlangıç düzeni");
                Assert(editor.Pad.Keys[16]==(editor.templateDials?library.Templates[i][16]:device.Profile.Keys[16]),"Düğme kapsamı");
                editor.UndoTemplate();
                Assert(editor.Pad.Serialize()==json,"Düzen geri alma");
            }
        }
        editor.LoadDevice(device);editor.SelectKey(testKey);
        Click("Hızlı atama ve kısayol yakalama");Capture("Hizli");
        Assert(Commands(Local).All(c=>SingleKey.Assignable(c.Item)) && Commands(Local).Count(c=>c.Item.Type==96)==16-Local.ReservedMacros.Length,"Gösterilen komutlar");
        Assert(Chord(6,3)==new Binding(32,3,6,0) && Chord(229,1)==new Binding(32,33,0,0) &&
               Chord(104,0)==null && Chord(0,0)==null,"Kısayol yakalama");
        var query=Find<TextBox>(editor).Single(box=>!box.IsReadOnly);
        if(library.Languages.ContainsKey("English")) {
            Find<ComboBox>(editor).Single().SelectedItem="English";query.Text="Volume";Layout();
            Capture("Komutlar");
        }
        Assert(editor.AssignQuick(17,Chord(6,3)!) && editor.Pad.Keys[17].Label.Contains("Shift"),"Hızlı atama");
        foreach(var i in Local.LockedKeys) Assert(!editor.AssignQuick(i-1,replacement),"Hızlı tuş kilidi");
        foreach(int m in Local.ReservedMacros) Assert(!editor.AssignQuick(testKey,new Binding(96,(byte)m,1,0)),"Hızlı makro kilidi");
        editor.LoadDevice(device);editor.SelectKey(testKey);editor.Go(2);editor.SelectEffect(5);Layout();
        editor.hexBox!.Text="BADA55";Click("Fırçayı aç");
        foreach(int i in Enumerable.Range(0,12)) editor.PaintKey(i);
        Assert(editor.Pad.Colors.Take(12).Select((c,i)=>c==(Local.LedLocked(i)?device.Profile.Colors[i]:"BADA55")).All(ok=>ok),"Fırça");
        Local.CheckDraft(editor.Pad,device.Profile);
        Capture("Firca");Click("Fırçayı kapat");
        var openSlot=Enumerable.Range(0,16).First(i=>!Local.Reserved(i));
        editor.Pad.Macros[openSlot]=[new(4,false,1,65)];
        var emptySlots=Enumerable.Range(0,16).Select(_=>new List<Step>()).ToArray();
        editor.MergeSlots(emptySlots,false);
        Assert(editor.Pad.Macros[openSlot].Count==1,"Makro içe alma birleştirme");
        editor.MergeSlots(emptySlots,true);
        Assert(editor.Pad.Macros[openSlot].Count==0,"Makro içe alma değiştirme");
        Local.CheckDraft(editor.Pad,device.Profile);
        editor.LoadDevice(device);
        editor.SelectKey(testKey);editor.Go(2);Click("Renk düzenleri");
        var original=editor.LayoutFromPad();
        var lightFile=System.Text.Json.JsonSerializer.Serialize(original);
        var copy=System.Text.Json.JsonSerializer.Deserialize<LightLayout>(lightFile)!;
        Assert(Local.LockedKeys.All(i=>(copy.Colors[i-1]==null)==Local.LedLocked(i-1)) && !lightFile.Contains("Macros"),"RGB dosyası sınırı");
        Reject(()=>editor.UseLayout(copy with { Mode=8 }));
        Reject(()=>editor.UseLayout(copy with { Model="?" }));
        Reject(()=>editor.UseLayout(copy with { Colors=["AABBCC"] }));
        Reject(()=>editor.UseLayout(copy with { Colors=Enumerable.Repeat<string?>("#FFFFF",12).ToArray() }));
        Assert(editor.Pad.Serialize()==json,"Hatalı ışık düzeni taslağı değiştirdi");
        foreach(var ramp in Ramps) {
            editor.UseRamp(ramp.Stops);
            Local.CheckDraft(editor.Pad,device.Profile);
            Assert(editor.Pad.Mode==5 && editor.Pad.Colors.Take(12).Distinct().Count()>1,"Renk geçişi");
        }
        editor.UseRamp(Ramps[0].Stops);Capture("Renkler");
        editor.UseLayout(copy);
        Assert(editor.Pad.Serialize()==json,"RGB dosyası geri yükleme");
        var slotId=Enumerable.Range(0,16).First(i=>!Local.Reserved(i));
        editor.Pad.Keys[testKey]=new Binding(96,(byte)slotId,3,0);
        editor.Pad.Macros[slotId]=[new(2,true,6,60),new(2,false,6,15)];
        editor.Pad.Keys[17]=new Binding(32,1,4,0);
        editor.Pad.Colors[testKey]=copy.Colors[testKey]=="0055FF"?"FF5511":"0055FF";
        editor.Pad.Mode=copy.Mode==5?3:5;
        var secondSlot=Enumerable.Range(0,16).FirstOrDefault(i=>i!=slotId && !Local.Reserved(i),-1);
        if(secondSlot>=0) editor.Pad.Macros[secondSlot]=[new(4,false,255,0)];
        editor.Go(7);Capture("Farklar");
        var beforeReview=editor.Pad.Serialize();
        Click("Taslağı denetle");Capture("Denetim");Click("Farklara dön");
        Assert(editor.tab==7 && editor.Pad.Serialize()==beforeReview,"Denetim salt okunur");
        Assert(!Device.Writable && !Find<Button>(editor).Any(btn=>Equals(btn.Content,"Değişen makroları yaz")),"Salt okumada toplu yazma");
        var changes=editor.Differences();
        Assert(changes.Any(c=>c.Page==0) && changes.Any(c=>c.Page==2) && changes.Any(c=>c.Page==1),"Fark türleri");
        editor.Go(0);Click("Dene");Click("Sonraki adım");Capture("Dene");Click("Önceki adım");
        editor.SelectKey(17);Layout();Assert(editor.tab==8 && editor.selected==17,"Düğme denemesi");
        foreach(var n in Local.LockedKeys) {editor.SelectKey(n-1);Assert(editor.selected==17,"Kilitli deneme");}
        foreach(var change in changes) change.Restore();
        Assert(editor.Differences().Count==0 && editor.Pad.Serialize()==json,"Tek tek taslak geri alma");
        Assert(ChoosePad([],null)==null && ChoosePad(["1234:5678"],null)==null,"Bilinmeyen USB");
        var a=PadModel.All[0];var b=PadModel.All[1];
        Assert(ChoosePad([a.Id,b.Id],null)==null && ChoosePad([a.Id,b.Id],b)==b &&
            ChoosePad([a.Id],null)==a && ChoosePad([a.Id,a.Id],a)==null &&
            ChoosePad([a.Id,PadModel.MainId],null)==PadModel.Primary,"Model tespiti");
        var pc=UsbTree.Computer();
        Assert(pc.Ports.Count(row=>row.Id==PadModel.MainId)==1 && pc.Ports.Select(x=>x.Port).Distinct().Count()==pc.Ports.Length,
            "PC USB taraması");
        editor.Remember(pc);editor.allDevices=true;editor.tab=5;editor.Render();Capture("TumUSB",1150,720);
        var usbFind=Find<TextBox>(editor).Single();
        usbFind.Text="0819D18A";
        Assert(editor.usbSelection==pc.Ports.Single(r=>r.Id==PadModel.MainId).Port,"USB kimliğiyle arama");
        usbFind.Text="bulunmayan aygıt";Layout(960,560);
        usbFind.Clear();
        editor.allDevices=false;
        editor.UpdateReference(device,true);
        Assert(editor.Pad.Serialize()==json && editor.MatchesProfile,"Yeniden bağlanma");
        editor.Pad.Keys[testKey]=replacement;
        editor.UpdateReference(device,true);
        Assert(editor.Pad.Keys[testKey]==replacement,"Otomatik okuma taslağı korur");
        editor.UpdateReference(device,false);
        Assert(editor.Pad.Serialize()==json,"Otomatik profil okuma");
        editor.LoadDevice(device);
        editor.usbReport=UsbTree.Scan(PadModel.MainId);
        var report=editor.usbReport;
        var pad=report.Ports.Single(x=>x.Id==PadModel.MainId);
        Assert(Changes(report,report).StartsWith("Önceki"),"Aynı USB görünümü");
        Assert(Changes(report,report with {Ports=[]}).Contains(pad.Port),"USB farkı");
        File.WriteAllText("usb.json",report.Format());
        editor.usbChanges=Changes(null,report);editor.usbSelection=pad.Port;
        editor.tab=5;editor.Render();Capture("Usb");Capture("UsbDar",960,560);
        if(report.Ports.Any(x=>x.Port=="Hub")) {
            editor.usbSelection="Hub";editor.Render();Capture("Hub");
        }
        editor.Remember(report);
        var receiver=report.Ports.FirstOrDefault(x=>x.Functions?.Contains("Oyun kolu alıcısı")==true);
        if(receiver!=null) {
            editor.usbSelection=receiver.Port;editor.Render();Capture("Alici");
            Assert(receiver.Usage?.Contains("FF00:0001")==true,"Alıcı işlevi");
        }
        var fake=(receiver??pad) with { Id="0000:1111",Product="Deneme" };
        editor.Remember(report with {Ports=[]});
        editor.Remember(report with {Ports=[fake]});
        Assert(editor.portHistory.TryGetValue(report.Path+"/"+fake.Port,out var history) && history.Contains("Deneme"),"Port geçmişi");
        editor.DetachPad();
        Assert(!Device.Writable && editor.live==null && editor.Pad.Serialize()==json,"Bağlantı kesildiğinde taslak");
        var afterRead=Device.ReadImage();
        Assert(device.Same(afterRead),"Cihaz verisi değişti");
        Assert(device.Presets.Count==afterRead.Presets.Count && device.Presets.All(row=>
            afterRead.Presets.TryGetValue(row.Key,out var raw) && raw.SequenceEqual(row.Value)),"Önayarlar farklı");
        var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(device.Raw));
        File.WriteAllText("check.txt",$"OK · atama ve LED kilitleri ayrı, K12HUBN3 fiziksel yön sırası, 06 taslağı, sanal geçiş, doğrulanmış tam yedek, Şeritler önizlemesi, yerel profil kısayolları, V101 komutları, yönler, sanal medya raporları, yerel eşleme · Yerel paket {library.Version}, {library.Templates.Length} düzen, {library.Languages.Count} ek etiket dili, kısayol yakalama kodları, fırça, makro birleştirme ve toplu yazma simülasyonu · Salt okuma, WPF açılışında otomatik okuma, otomatik seçim, profil ve efekt izleme, {pc.Ports.Length} USB aygıtı, port geçmişi, {Ramps.Length} renk düzeni, RGB dosyası, farklar, çevrimdışı adımlar · {PadModel.All.Length} pad düzeni, {PadModel.Other.Length} katalog kaydı, model ayrımı, USB ağacı ve port farkları · 3 aynı okuma · {Catalog.Visible.Length} kontrol · {Local.LockedKeys.Length} kilitli tuş · {Local.ReservedMacros.Length} kilitli makro · genel sürüm 12/16 açık · {device.Presets.Count} cihaz önayarı · üç pencere boyutunda 12 kare tuş · fare tekerleği, adım sırası, sanal USB, profil seçimi, klavye, fare, pad işlevleri, 4 tekrar biçimi, iki kayıt zamanlaması, 9 düğme hareketi, 6 menü seçeneği ve mod 6, önayar ve renk doğrulama, makro, kesinti, geri alma, şablon, geri yükleme, rapor, dosya ve atama sınamaları geçti. Kilitli yuvalar boş.\nSHA256 {hash}");
    }
}

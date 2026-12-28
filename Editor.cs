using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor : ContentControl
{
    private readonly string[] tabs = ["Atamalar", "Makrolar", "Aydınlatma", "Profiller", "Cihaz", "USB ağacı", "Modeller", "Farklar"];
    private Profile? current;
    private Profile Pad => current!;
    private LocalSettings Local => LocalSettings.For(current?.Spec??PadModel.Primary);
    private int tab, selected, macro;
    private bool busy, dirty;
    private string source = "Cihaz bekleniyor", status = "";
    private Window? Owner => Window.GetWindow(this);
    private string Display(Binding value) => value.Type==31 && !Pad.Spec.Main
        ? Catalog.OtherPadKeys.GetValueOrDefault(value.A,$"Cihaz {value.A}") : value.Label;
    public Editor()
    {
        FontFamily = Body;
        Foreground = Paint(Ink);
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        Background = Paint(Paper);
        Theme(this);
        animation.Tick+=(_,_)=>{
            phase+=animation.Interval.TotalSeconds;
            UpdatePreview();
            if(Pad.Mode==3 && phase>6) animation.Stop();
        };
        Loaded+=(_,_)=>ResumePreview();
        Unloaded+=(_,_)=>{measuring?.Cancel();animation.Stop();};
    }
    private bool ConfirmDiscard() => !dirty && pendingInput==null || MessageBox.Show(Owner!,
        "Kaydedilmemiş değişiklikleri bırakmak istiyor musun?", "Starlit Pad", MessageBoxButton.YesNo,
        MessageBoxImage.Question, MessageBoxResult.No)==MessageBoxResult.Yes;
    public bool CanClose() => !busy && ConfirmDiscard();
    public async Task RefreshDevice(PadModel? chosen=null)
    {
        if (busy || !ConfirmDiscard()) return;
        Device.LockWrites();
        var target=chosen??current?.Spec??PadModel.Primary;
        busy=true;
        status="Cihaz okunuyor…";
        Render();
        try {
            if(target.Main) LoadDevice(await Task.Run(Device.ReadImage));
            else {
                var read=await Task.Run(()=>Device.ReadOther(target));
                LocalSettings.For(target).CheckDraft(read,null);
                DetachPad();
                LoadProfile(read,$"{target.Name} okundu  ·  {DateTime.Now:HH:mm:ss}");
            }
            attachedId=target.Id;reconnect=false;
        }
        catch(Exception e) { DetachPad(); status=e is InvalidOperationException or InvalidDataException ? e.Message :
            "Okuma başarısız. SDTech açıksa kapatıp yeniden dene. Mevcut taslak korundu."; }
        finally { busy=false; Render(); }
    }
    private void LoadDevice(PadImage image)
    {
        Device.LockWrites();
        LocalSettings.For(image.Profile.Spec).CheckDraft(image.Profile,null);
        undo=null;undoEdit=null;lastBatch=null;
        if(monitorFailures>=3) monitorSettings=true;
        monitorFailures=0;
        live=image;attachedId=image.Profile.Spec.Id;
        LoadProfile(Profile.Parse(image.Profile.Serialize()), $"USB’den okundu  ·  {DateTime.Now:HH:mm:ss}");
    }
    internal void LoadProfile(Profile profile, string origin)
    {
        StopReplug();
        priorDraft=preparedDraft=null;maintenanceNote="";
        if(live?.Profile.Model!=profile.Model) DetachPad();
        if(current?.Model!=profile.Model) {usbReport=null;usbSelection=null;allDevices=false;reconnect=false;}
        beforeTemplate=afterTemplate=null;quickQuery="";paintInk=null;
        effects.Clear();stripePreview=false;phase=0;paused=false;palettes=false;preserveOnReturn=false;reconnect=false;
        current=profile; source=origin; tab=0;
        selected=MatchesProfile
            ? VisibleDifference(profile)
            : Pad.EmptyRefs.FirstOrDefault();
        if(Local.Locked(selected) || !Pad.Spec.Targets.Contains(selected)) selected=Pad.Spec.Targets.FirstOrDefault(i=>!Local.Locked(i),Pad.Spec.Targets[0]);
        int firstUsed=Enumerable.Range(0,16).FirstOrDefault(i=>!Local.Reserved(i) && Pad.Macros[i].Count>0,-1);
        macro=firstUsed>=0 ? firstUsed : Enumerable.Range(0,16).FirstOrDefault(i=>!Local.Reserved(i));
        dirty=false; status=profile.Spec.Main && Catalog.Visible.Any(i=>profile.Keys[i] is {Type:31,A:1 or 2 or 3 or 5 or 6})
            ?"V101 kodları güncellendi. Eski taslaklardaki efekt, hız ve parlaklık atamalarını kontrol et.":"";
    }
    private int VisibleDifference(Profile profile) => Catalog.Visible
        .FirstOrDefault(i=>profile.Keys[i]!=live!.Profile.Keys[i],profile.EmptyRefs.FirstOrDefault());
    private static string DraftFolder()=>Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    private void OpenDraft()
    {
        if(!ConfirmDiscard()) return;
        var dlg=new OpenFileDialog { Filter="Starlit Pad taslağı|StarlitPad*.json|Tüm JSON dosyaları|*.json",
            InitialDirectory=DraftFolder() };
        if(dlg.ShowDialog(Owner)!=true) return;
        try {
            if(new FileInfo(dlg.FileName).Length>512*1024) throw new InvalidDataException();
            var contents=File.ReadAllText(dlg.FileName);
            var draft=Profile.Parse(contents);
            var rules=LocalSettings.For(draft.Spec);
            if(live?.Profile.Model==draft.Model && draft.Spec.Main && draft.Keys.Length==live.Profile.Keys.Length) {
                foreach(int key in rules.LockedKeys) {
                    int i=key-1;
                    if(draft.Keys[i].Type!=0) continue;
                    draft.Keys[i]=live.Profile.Keys[i];
                    if(rules.LedLocked(i)) draft.Colors[i]=live.Profile.Colors[i];
                }
            }
            rules.CheckDraft(draft,live?.Profile.Model==draft.Model?live.Profile:null);
            Device.LockWrites();
            LoadProfile(draft,"Dosyadan açıldı");
            TrackJson(dlg.FileName,contents);
        }
        catch(InvalidDataException ex) {status=ex.Message;}
        catch(Exception) { status="Dosya okunamadı. Geçerli bir Starlit Pad taslağı seç."; }
        Render();
    }
    private void SaveDraft()
    {
        if(!FinishInput()) return;
        var dlg=new SaveFileDialog{ Filter="Starlit Pad taslağı|*.json", FileName=$"StarlitPad-P{Pad.Active+1}-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            InitialDirectory=DraftFolder() };
        if(dlg.ShowDialog(Owner)!=true) return;
        try {
            if(ProtectedFile(dlg.FileName)) {
                SaveStatus("Bu dosya bir yedeğin parçası. Başka bir JSON adı seç.");
                return;
            }
            Local.CheckDraft(Pad,live?.Profile);
            StoreProfile(dlg.FileName,Pad,true);
            dirty=false; status="Taslak bilgisayara kaydedildi.";
            TrackJson(dlg.FileName,Pad.Serialize());
        }
        catch(Exception) { status="Taslak kaydedilemedi. Dosya konumunu ve profil adını kontrol et."; }
        Render();
    }
    private void Edited() { dirty=true; status=""; Render(); }
    private void Go(int next) {
        palettes=false;paintInk=null;
        if(current!=null && next==2 && (selected>=Pad.Spec.Keys || Local.LedLocked(selected)))
            selected=Enumerable.Range(0,Pad.Spec.Keys).FirstOrDefault(i=>!Local.LedLocked(i),0);
        if(next==5) {_=ReadPorts();return;}
        if(next==6) RefreshModels();
        tab=next; status=""; phase=0; Render();
    }
    internal void Render()
    {
        if(tab!=2 && current!=null && Local.Locked(selected))
            selected=Pad.Spec.Targets.FirstOrDefault(i=>!Local.Locked(i),Pad.Spec.Targets[0]);
        measuring?.Cancel();
        pendingInput=null;
        ConfigurePreview();
        refreshSteps=null;
        footerStatus=Text(status!=""?status:dirty?"Kaydedilmemiş değişiklikler var.":source,12,Muted);
        var foot=ArrangeParts(Text(FooterLabel(),12,Blue,true),Dock.Right,footerStatus);
        var footer=new Border{Background=Paint(Rail),BorderBrush=Paint(Line),BorderThickness=new(0,1,0,0),Padding=new(20,9,20,10),Child=foot};
        UIElement main;

        if(tab==7 && current!=null) main=Review();
        else if(tab==14 && current!=null) main=DraftReview();
        else if(tab==15 && current?.Spec.Main==true) main=HardwareTests();
        else if(tab==16 && current?.Spec.Main==true) main=Maintenance();
        else if(tab is 5 or 6) main=tab==5?UsbPage():ModelsPage();
        else if(current==null) {
            var blank=Stack(Title("SIDE-KEYBOARD"),Space(),Hint(status),Space(20),
                Row(Primary("Cihazdan oku",async()=>await RefreshDevice()), Space(), ActionButton("Taslak aç",OpenDraft),Space(),ActionButton("Modeller",()=>Go(6))));
            blank.MaxWidth=500;
            blank.HorizontalAlignment=HorizontalAlignment.Center;
            blank.VerticalAlignment=VerticalAlignment.Center;
            main=blank;
        } else {
            var inspector=tab switch { 1=>MacroEditor(), 2=>Lights(), 3=>Profiles(), 4=>Hardware(), 8=>TrialPanel(), 9=>QuickPanel(), 10=>PackagePanel(), 11=>TemplatesPanel(), 12=>LocalProfiles(), 13=>DialsPanel(), _=>Assignments() };
            var tag=tab switch {0=>"Atama düzenleyici",1=>"Makro düzenleyici",2=>"RGB ayarları",3=>"Profil yönetimi",_=>"Donanım"};
            var heading=Row(StrokeIcon(Paths[tab>=8?0:tab],17,Blue),Space(10),Text(tag,14,Ink,true));
            var inset=tab==0?5:12;
            var scroll=new ScrollViewer { Margin=new(0,inset,1,inset), Content=new Border { Padding=new(23,tab==0?11:8,23,6), Child=inspector },
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
            var right=new Border {Width=366,Background=Paint(Panel),BorderBrush=Paint(Line),BorderThickness=new(1,0,0,0),
                Child=tab is 0 or 3 or 4 or >=8?scroll:ArrangeParts(new Border {Child=heading,Padding=new(23,20,23,18),BorderBrush=Paint(Line),BorderThickness=new(0,0,0,1)},Dock.Top,scroll)};
            main=ArrangeParts(right,Dock.Right,Stage());
        }
        var shell=new Border { Background=Paint(Paper), IsEnabled=!busy,
            Child=ArrangeParts(Sidebar(),Dock.Left,main) };
        Content=ArrangeParts(TitleBar(),Dock.Top,ArrangeParts(footer,Dock.Bottom,shell));
        ResumePreview();
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    // Coalesce notifications so a composite device is scanned once.
    internal void WatchUsb(Window window)
    {
        if(HwndSource.FromHwnd(new WindowInteropHelper(window).Handle) is not HwndSource source) return;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
        timer.Tick+=async(_,_)=>{
            if(busy || detecting) return;
            timer.Stop();
            if(IsLoaded) await DetectUsb();
        };
        IntPtr Change(IntPtr handle,int message,IntPtr kind,IntPtr data,ref bool handled)
        {
            if(message==0x219 && (kind==7 || kind==0x8000 || kind==0x8004)) {
                timer.Stop();timer.Start();
            }
            return IntPtr.Zero;
        }
        // Some hubs miss a broadcast during resume. Only enumerate PnP IDs when idle.
        var poll=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
        bool polling=false;
        poll.Tick+=async(_,_)=>{
            if(polling || timer.IsEnabled || busy || detecting || !IsLoaded) return;
            polling=true;
            try {
                var ids=await Task.Run(UsbTree.Connected);
                if(!ids.Order().SequenceEqual(connected.Order()) || reconnect && current?.Spec.Main==true &&
                    ids.Count(x=>x==PadModel.MainId)==1) {
                    if(IsLoaded && !busy && !detecting) await DetectUsb();
                } else await ObserveSettings();
            } catch(IOException) { /* retry on the next tick */ }
            finally {polling=false;}
        };
        source.AddHook(Change);poll.Start();
        window.Closed+=(_,_)=>{timer.Stop();poll.Stop();if(!source.IsDisposed) source.RemoveHook(Change);};
    }
    private UsbReport? usbReport;
    private string? usbSelection;
    private string usbChanges="",usbFilter="";
    private static ScrollViewer Scroll(UIElement element)=>new() {
        Content=element,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
    };
    private static UIElement SplitView(UIElement main,UIElement side) =>
        ArrangeParts(new Border{Width=348,Child=Scroll(side),Padding=new(21,21,16,14),
            BorderBrush=Paint(Line),BorderThickness=new(1,0,0,0),Background=Paint(Panel)},Dock.Right,
            new Border{Child=main,Padding=new(25,19,24,15),Background=Paint("#13161A")});

    private async Task ReadPorts()
    {
        if(busy) return;
        if(current==null) allDevices=true;
        tab=5;busy=true;status="Windows USB bağlantıları okunuyor…";Render();
        try {
            string? id=current?.Spec.Id;
            var next=await Task.Run(()=>allDevices?UsbTree.Computer():UsbTree.Scan(id!));
            Remember(next);
            status="USB bağlantıları okundu  ·  "+next.Captured.ToString("HH:mm:ss");
        }
        catch(Exception e) {
            usbReport=null;usbSelection=null;usbChanges="";
            status=e is IOException?e.Message:"USB bağlantıları okunamadı.";
        }
        finally {busy=false;Render();}
    }
    internal static string Changes(UsbReport? last,UsbReport next)
    {
        if(last==null) return "Bir aygıt taktığında bu ekran değişen portu gösterir.";
        if(last.Path!=next.Path) return "Pad’in bilgisayardaki bağlantı yolu değişti.";
        var ports=last.Ports.Select(p=>p.Port).Union(next.Ports.Select(p=>p.Port));
        static (string?,string?,string?,string?) Value(UsbReport report,string port) {
            var p=report.Ports.FirstOrDefault(x=>x.Port==port);return (p?.Id,p?.Media,p?.Product,p==null?null:string.Join(",",p.Usage??[]));
        }
        var changed=ports.Where(port=>Value(last,port)!=Value(next,port)).ToArray();
        return changed.Length>0?"Değişen portlar  ·  "+string.Join(", ",changed):"Önceki taramaya göre bir değişiklik yok.";
    }
    private void ExportUsb()
    {
        if(usbReport==null) return;
        var dlg=new SaveFileDialog{FileName="Starlit-USB-"+usbReport.Captured.ToString("yyyyMMdd-HHmmss")+".json",
            Filter="USB bağlantı raporu|*.json"};
        if(dlg.ShowDialog(Owner)!=true) return;
        try {
            string content=usbReport.Format();
            File.WriteAllText(dlg.FileName,content);
            if(File.ReadAllText(dlg.FileName)!=content) throw new IOException();
            status="USB raporu kaydedildi.";
        } catch {status="USB raporu kaydedilemedi.";}
        Render();
    }
    private static string PortTitle(UsbBranch p) => p.Id switch {
        _ when PadModel.All.FirstOrDefault(m=>m.Id==p.Id) is PadModel model=>model.Name,
        _ when p.Functions?.Contains("Oyun kolu alıcısı")==true=>"Oyun kolu alıcısı",
        "14CD:1212"=>"Kart okuyucu",
        _ when p.PortCount!=null=>$"USB hub  ·  {p.PortCount} port",
        _=>p.Product
    };
    private UIElement UsbPage()
    {
        var scan=ActionButton("Yeniden tara",async()=>await ReadPorts(),White,Blue);
        var scope=ActionButton(allDevices?"Pad’e dön":"Tüm USB",async()=>{
            allDevices=!allDevices;usbFilter="";usbReport=null;usbSelection=null;await ReadPorts();
        });
        scope.IsEnabled=current!=null;
        var tools=Row(scope,Space(5),scan);
        scope.Padding=scan.Padding=new(8,9,8,9);
        var title=ArrangeParts(tools,Dock.Right,Text("USB",23,Ink,true));
        if(usbReport==null) return Stack(title,Space(24),Hint(status));
        var report=usbReport;
        if(report.Ports.Length==0) return Stack(title,Space(18),Hint("USB aygıtı görünmüyor."));
        var export=ActionButton("Raporu kaydet",ExportUsb);export.Padding=scan.Padding;
        tools.Children.Add(Space(5));tools.Children.Add(export);
        var list=Stack();
        var details=new ContentControl();
        var buttons=new List<(Button Button,UsbBranch Device)>();
        void Select(UsbBranch row)
        {
            usbSelection=row.Port;
            foreach(var (b,item) in buttons) {
                bool active=item==row;
                b.Background=Paint(active?"#263021":item.State==null?"#1B1F24":"#15181C");
                b.BorderBrush=Paint(active?"#78984A":"#30353D");
            }
            details.Content=UsbDetails(report,row);
        }
        var items=new List<(UsbBranch Row,UIElement View)>();
        foreach(var row in report.Ports) {
            int depth=allDevices || row.Port=="Hub"?0:1+row.Port.Count(c=>c=='.');
            var number=Centered(row.Port,12.5,row.State==null?Blue:Muted,true,true);
            number.Width=allDevices?74:37;
            var icon=StrokeIcon(Paths[row.PortCount!=null?5:row.Id==current?.Spec.Id?0:4],17,row.State==null?Ink:Muted);
            var line=ArrangeParts(Row(number,Space(10),icon,Space(13)),Dock.Left,
                ArrangeParts(Text(allDevices?row.Id:row.Rate,12,Muted,true,true),Dock.Right,
                Stack(Text(PortTitle(row),14,row.State==null?Ink:Muted,row.State==null),
                    row.Functions is {Length:>0} && (allDevices || row.Id==current?.Spec.Id || row.Functions.Contains("Oyun kolu alıcısı"))?
                    Text(row.Functions.Contains("Oyun kolu alıcısı")?row.Product:string.Join("  ·  ",row.Functions),11,Muted):Space(0))));
            var b=ActionButton(line,()=>Select(row));
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            b.Padding=new(10,8,13,8);b.MinHeight=42;b.ToolTip=row.Id==""?row.Product:row.Id+"  ·  "+row.Product;
            System.Windows.Automation.AutomationProperties.SetName(b,"Port "+row.Port+" "+PortTitle(row));
            buttons.Add((b,row));
            var left=new Border{Width=1,Background=Paint("#465246"),Margin=new(16,0,0,0)};
            var inner=ArrangeParts(left,Dock.Left,new Border{Height=1,Width=15,Background=Paint("#465246")});
            var element=new Border{Margin=new(0,3,1,3),Child=b};
            UIElement view=depth==0?element:new Border{Margin=new(20*(depth-1),0,0,0),Child=ArrangeParts(inner,Dock.Left,element)};
            list.Children.Add(view);items.Add((row,view));
        }
        var selectedRow=report.Ports.FirstOrDefault(p=>p.Port==usbSelection)??report.Ports[0];
        Select(selectedRow);
        var caption=Text((allDevices?"Bilgisayar   /   ":"Üst bağlantı   /   ")+report.Parent+"   ·   "+report.Captured.ToString("HH:mm:ss"),13,Muted);
        var header=Stack(title,Space(14),caption,Space(12));
        if(allDevices) {
            var search=new TextBox{Text=usbFilter,MaxLength=64,Padding=new(7,5,7,5),FontSize=13,
                ToolTip="Ad, işlev, sürücü veya USB kimliğiyle ara"};
            var empty=Hint("Bu aramayla eşleşen USB aygıtı yok.");
            list.Children.Add(empty);
            void Filter() {
                usbFilter=search.Text;
                string term=usbFilter.Trim();
                bool Match(string text)=>text.Contains(term,StringComparison.OrdinalIgnoreCase)
                    || text.Contains(term,StringComparison.CurrentCultureIgnoreCase);
                UsbBranch? first=null;
                foreach(var (row,view) in items) {
                    bool show=Match(row.Product) || Match(PortTitle(row)) || Match(row.Id) || Match(row.Id.Replace(":","")) ||
                        Match(row.Service) || Match(row.Driver) || Match(row.Port) || (row.Functions??[]).Any(Match) ||
                        (row.Usage??[]).Any(Match);
                    view.Visibility=show?Visibility.Visible:Visibility.Collapsed;
                    if(show && (first==null || row.Port==usbSelection)) first=row;
                }
                empty.Visibility=first==null?Visibility.Visible:Visibility.Collapsed;
                if(first!=null) Select(first);else details.Content=null;
            }
            search.TextChanged+=(_,_)=>Filter();
            Filter();
            header.Children.Add(Stack(ArrangeParts(Row(Caption("Aygıt ara"),Space(11)),Dock.Left,search),Space(9)));
        }
        var bottom=Stack(Space(12),Text(usbChanges,13,Blue),Space(6),
            Hint("Numaralar Windows’un bağlantı ağacına aittir. Kasa üzerindeki soket sırası değişebilir."));
        foreach(var warning in report.Warnings) bottom.Children.Add(Hint(warning));
        return SplitView(ArrangeParts(header,Dock.Top,ArrangeParts(bottom,Dock.Bottom,Scroll(list))),details);
    }
    private StackPanel UsbDetails(UsbReport report,UsbBranch row)
    {
        var panel=Stack(Text("PORT  /  "+row.Port,11.5,Blue,true,true),Space(5),Text(PortTitle(row),22,Ink,true));
        if(portHistory.TryGetValue(report.Path+"/"+row.Port,out var history))
            panel.Children.Add(Stack(Space(8),Caption("Bu portta son değişiklik"),Space(4),Text(history,12,Blue)));
        if(row.State!=null) {
            panel.Children.Add(Stack(Space(14),Hint("Bu portta Windows’a kayıtlı bir aygıt görünmüyor. Aygıt bağlandığında liste yenilenir.")));
            return panel;
        }
        void Pair(string name,string value) {
            if(value.Length==0) return;
            var left=Text(name,13,Muted);left.Width=104;
            panel.Children.Add(Stack(Space(7),ArrangeParts(left,Dock.Left,Text(value,13,Ink,true))));
        }
        Pair("USB kimliği",row.Id);Pair("Aygıt adı",row.Product);Pair("Revizyon",row.Revision);
        if(row.Media!=null) Pair("Kart durumu",row.Media);
        Pair("USB sürümü",row.Usb);Pair("Hat hızı",row.Rate);
        Pair("Beyan edilen",row.MaxMilliamp is int amp?$"{amp} mA azami":"");
        if(row.MaxMilliamp!=null) panel.Children.Add(Stack(Space(5),Hint("Anlık akım ölçümü değildir.")));
        Pair("Hizmet",row.Service);Pair("Sürücü",row.Driver);
        if(row.Functions is {Length:>0}) Pair("İşlev",string.Join(", ",row.Functions));
        if(row.Usage is {Length:>0}) Pair("HID kullanımı",string.Join(", ",row.Usage));
        if(row.Functions?.Contains("Oyun kolu alıcısı")==true) {
            var candidate=UsbTree.ReceiverCandidate(row);
            panel.Children.Add(Stack(Rule(),Text("Kablosuz alıcı",15,Ink,true),Space(7),
                Hint("USB kimliği birden fazla 2,4 GHz oyun kolunda kullanılıyor. Görünen ad güncelleme gerektirdiğini göstermez.")));
            if(candidate!=null) panel.Children.Add(Stack(Space(10),Text("Olası eşleşme  ·  "+candidate,14,Blue,true),Space(6),
                Hint("Windows’ta bu kolun kaydı var. Alıcıyla eşleşmesi henüz doğrulanmadı.")));
            panel.Children.Add(Stack(Space(6),Hint("Kolu açtığında aynı porttaki kimlik değişirse burada görebilirsin.")));
        }
        if(row.Id==current?.Spec.Id) {
            panel.Children.Add(Rule());
            panel.Children.Add(Text("Denetleyici",15,Ink,true));
            if(row.ConfigurationSha256==UsbTree.PadConfiguration || MatchesProfile)
                Pair("Üretici","SDINNOVATION");
            if(MatchesProfile) {
                Pair("Firmware",BitConverter.ToUInt16(live!.Raw,4286).ToString());
                Pair("Protokol","SDCX  ·  "+BitConverter.ToUInt16(live.Raw,4282));
                Pair("Profil",$"{live.Profile.Active+1} / {live.Profile.Count}   ·   {live.Raw[^2]} katman");
                Pair("Bellek","4.096 B makro alanı");
            }
            if(row.ConfigurationSha256==UsbTree.PadConfiguration)
                panel.Children.Add(Stack(Space(7),Text("USB yapılandırması V101 ile eşleşiyor.",13,Blue,true)));
            panel.Children.Add(Stack(Space(8),Hint("Paket içindeki firmware’de ZXWMicroChip adı var. Ana çipin parça numarası USB’den doğrulanamıyor.")));
        }
        if(row.Id=="214B:7250") panel.Children.Add(Stack(Rule(),Text("Olası hub çipi",15,Ink,true),Space(6),
            Hint("USB kimliği HS8836A ile ilişkilendirilmiş. Kesin model için çip üzerindeki baskı gerekir.")));
        if(row.Id=="14CD:1212") panel.Children.Add(Stack(Rule(),Hint("Kimlik microSD okuyucularla eşleşiyor. Durum sorgusu karttaki dosyaları açmaz.")));
        if(row.Details.Length>0) {
            panel.Children.Add(Rule());panel.Children.Add(Text("Arayüzler ve uç noktalar",15,Ink,true));
            foreach(string detail in row.Details) panel.Children.Add(Stack(Space(8),Text(detail.Replace("   ","\n"),12.3,Muted,false,true)));
        }
        if(!allDevices) panel.Children.Add(Stack(Rule(),Caption("Pad bağlantı yolu"),Space(6),Text(report.Path.Replace("#","#\u200B"),12,Muted,false,true),
            Space(),Hint("Rapor aygıt adlarını ve USB kimliklerini içerir. Seri numarası ve makro içerikleri alınmaz.")));
        return panel;
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using static StarlitPad.Ui;

namespace StarlitPad;

// MI_00 COL03, rapor 3. Yalnız tek bir merkeze ait basma ve onu izleyen boş rapor sayılır.
internal sealed class PressRun
{
    private readonly Dictionary<int,int> centers=[];
    internal int? Down {get;private set;}
    internal HashSet<int> Completed {get;}=[];
    internal bool Supports(int id)=>centers.ContainsValue(id);
    internal int Total=>centers.Count;
    internal bool Finished=>Total>0 && Completed.Count==Total;
    internal PressRun(Profile profile)
    {
        foreach(int id in new[]{16,19,22}) {
            if(!DialProbe.CanPress(profile,id)) continue;
            var key=profile.Keys[id];
            centers.Add(key.A+(key.B<<8),id);
        }
    }
    internal void Accept(ReadOnlySpan<byte> report)
    {
        if(report.Length!=3 || report[0]!=3) throw new InvalidDataException("Medya raporu eşleşmedi.");
        int code=report[1]+256*report[2];
        if(code==0) {
            if(Down is int id) Completed.Add(id);
            Down=null;
        } else if(centers.TryGetValue(code,out int current) && (Down==null || Down==current)) {
            Down=current;
        } else {
            Down=null;
            throw new InvalidDataException("Farklı hareket geldi. Düğmeleri çevirmeden tek tek dene.");
        }
    }
}

internal partial class Editor
{
    private sealed class PressPanel
    {
        internal readonly Button Action=ActionButton("Testi başlat",null,Blue,Paper);
        internal readonly TextBlock Message=Text("Hazır olduğunda başlat.",15,Ink,true);
        internal readonly TextBlock Counter=Text("",14,Muted,true,true);
        internal readonly Border View;
        private readonly Dictionary<int,TextBlock> states=[];
        private readonly PressRun run;

        internal PressPanel(Profile profile,PressRun run,Button close)
        {
            this.run=run;
            var rows=Stack(ArrangeParts(Counter,Dock.Right,Title("Düğmeye basma")),Space(9),
                Hint("Düğmelere sırayla birer kez basıp bırak. Çevirme. Windows mevcut komutları çalıştırır. Oynatma veya ses değişebilir, bir pencere açılabilir."),Rule());
            foreach(int id in new[]{16,19,22}) {
                var number=Text($"0{(id-16)/3+1}",15,Muted,true,true);number.Width=37;
                var state=states[id]=Text("",13,Muted,true);
                rows.Children.Add(Stack(Space(4),ArrangeParts(state,Dock.Right,ArrangeParts(number,Dock.Left,
                    Text(profile.Keys[id].Label,15,Ink,true))),Space(4),Rule()));
            }
            rows.Children.Add(Stack(Message,Space(7),
                Hint("Yalnızca pad’in medya girişini en fazla 60 saniye okur. Başka bir pencere açılırsa test sürer. Kapatınca okuma durur."),
                Space(17),ArrangeParts(Row(close,Space(10)),Dock.Left,Action)));
            View=Box(rows,Panel,0,24);View.Width=466;
            Update();
        }
        internal void Start()
        {
            Action.Content="Kalan süre   60 sn";
            Action.IsEnabled=false;
            Message.Text="Şimdi uygun düğmelere birer kez basıp bırak.";
        }
        internal void Update()
        {
            Counter.Text=$"{run.Completed.Count} / {run.Total}";
            foreach(var (id,item) in states) {
                item.Text=!run.Supports(id)?"Uygun değil":run.Down==id?"Basıldı":run.Completed.Contains(id)?"Bırakıldı  ✓":"Bekliyor";
                item.Foreground=Paint(run.Down==id || run.Completed.Contains(id)?Blue:Muted);
            }
        }
    }
    private async Task TestPresses()
    {
        if(Owner==null || busy || !MatchesProfile || Device.Writable || replug!=null) return;
        var image=live!;
        var run=new PressRun(image.Profile);
        if(run.Total==0) return;
        var dialog=new Window {Owner=Owner,Title="Starlit Pad   ·   Basma testi",Icon=Logo(),
            Background=Paint(Panel),FontFamily=Body,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,MaxHeight=SystemParameters.WorkArea.Height};
        var close=ActionButton("Kapat",()=>dialog.Close());close.IsCancel=true;
        var panel=new PressPanel(image.Profile,run,close);
        dialog.Content=Scroll(panel.View);
        using var cancel=new CancellationTokenSource();
        dialog.Closing+=(_,_)=>cancel.Cancel();
        var clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
        long until=0;
        clock.Tick+=(_,_)=>panel.Action.Content=$"Kalan süre   {Math.Max(0,(until-Environment.TickCount64+999)/1000)} sn";
        async Task Collect()
        {
            panel.Action.IsEnabled=false;
            panel.Message.Text="Profil kontrol ediliyor. Henüz basma.";
            try {
                await DialProbe.CheckProfile(image,cancel.Token);
                using(var input=DialProbe.OpenRead()) {
                    cancel.Token.ThrowIfCancellationRequested();
                    cancel.CancelAfter(TimeSpan.FromSeconds(60));
                    until=Environment.TickCount64+60000;
                    panel.Start();clock.Start();
                    byte[] report=new byte[3];
                    while(!run.Finished) {
                        int n=await input.ReadAsync(report.AsMemory(),cancel.Token);
                        cancel.Token.ThrowIfCancellationRequested();
                        run.Accept(report.AsSpan(0,n));
                        panel.Update();
                    }
                }
                panel.Message.Text="Sonuç kontrol ediliyor…";
                await DialProbe.CheckProfile(image,cancel.Token);
                if(!ReferenceEquals(live,image)) throw new InvalidDataException("Cihaz değişti.");
                Results(image).Presses.UnionWith(run.Completed);
                panel.Message.Text="Basma ve bırakma doğrulandı. Okuma kapandı.";
                status="Düğme testi bitti. USB ayarları aynı.";
            } catch(Exception e) {
                status=e is OperationCanceledException?"Test kapandı veya süresi doldu.":e is InvalidDataException?
                    e.Message:"Pad’in medya bağlantısı okunamadı. Yeniden bağlayıp dene.";
                panel.Message.Text=status+" Bu deneme sayaca eklenmedi.";
            } finally {
                clock.Stop();
                panel.Action.Content="Okuma kapalı";
            }
        }
        Task? task=null;
        panel.Action.Click+=(_,_)=>task??=Collect();
        busy=true;
        try {
            dialog.ShowDialog();
            if(task!=null) await task;
        } finally {busy=false;Render();}
    }
}

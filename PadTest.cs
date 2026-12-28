using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using static StarlitPad.Ui;

namespace StarlitPad;

internal sealed class PadTest : Window
{
    private readonly Dictionary<int,int> keys;
    private readonly Dictionary<int,(Border Cell,TextBlock Label)> cells=[];
    private readonly int[] counts=new int[25];
    private readonly TextBlock progress=Text("",15,Blue,true);
    private readonly TextBlock last=Text("Giriş bekleniyor",16,Ink,true);
    private readonly DispatcherTimer clock=new(){Interval=TimeSpan.FromMinutes(2)};
    private readonly Action<string>? report;
    private PadInput? input;
    private int recent=-1;
    internal string Result=>$"{counts.Count(c=>c>0)} / {keys.Count} tuş   ·   {counts.Sum()} basış";
    internal IEnumerable<int> Tested=>keys.Values.Where(i=>counts[i]>0);

    internal PadTest(PadImage image,Action<string>? report=null)
    {
        if(Device.Writable) throw new InvalidOperationException("Önce salt okumaya dön.");
        LocalSettings.Current.CheckDraft(image.Profile,null);
        keys=PadInput.KeyMap(image.Profile);
        this.report=report;
        Title="Starlit Pad   ·   Fiziksel test";Icon=Editor.Logo();
        FontFamily=Body;Background=Paint(Paper);ResizeMode=ResizeMode.CanMinimize;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        SizeToContent=SizeToContent.WidthAndHeight;
        var grid=new UniformGrid{Columns=4,Rows=3};
        for(int i=0;i<12;i++) {
            bool active=keys.ContainsValue(i);
            var count=Text(active?"—":"Kilitli",13,Muted,true);
            var cell=Box(Stack(Text($"{i+1:00}",21,active?Ink:Muted,true,true),Space(6),count),
                active?White:"#181B20",10,12);
            cell.Width=cell.Height=90;cell.Margin=new(4);
            grid.Children.Add(cell);
            if(active) cells.Add(i,(cell,count));
        }
        var finish=Primary("Testi bitir",Close);finish.Focusable=false;
        var panel=Stack(ArrangeParts(progress,Dock.Right,Text("Tuş testi",22,Ink,true)),Space(6),
            Hint("Yalnızca kare tuşlara bas. Düğmelere dokunma."),Space(15),
            grid,Space(14),last,Space(7),Hint("Bu pencere öndeyken çalışır. Süre 2 dakika."),Space(14),finish);
        Content=new Viewbox {Child=Box(panel,Paper,0,23),MaxHeight=SystemParameters.WorkArea.Height-56};
        Activated+=(_,_)=>{
            if(input!=null) return;
            try {
                input=new PadInput((HwndSource)PresentationSource.FromVisual(this),keys,Hit);
                clock.Start();Update("Hazır");
            } catch(Exception e) {last.Text=e.Message;report?.Invoke(e.Message);}
        };
        Deactivated+=(_,_)=>Stop();
        Closing+=(_,_)=>{clock.Stop();Stop();};
        clock.Tick+=(_,_)=>Close();
    }
    private void Stop()
    {
        if(input==null) return;
        input.Dispose();input=null;Update("Durdu");
    }
    private void Hit(int id)
    {
        if(!IsActive || input==null || !cells.TryGetValue(id,out var cell)) return;
        if(recent>=0) cells[recent].Cell.Background=Paint("#293B28");
        recent=id;counts[id]++;
        cell.Cell.Background=Paint("#435B29");
        cell.Label.Foreground=Paint(Blue);
        cell.Label.Text=$"{counts[id]} kez";
        last.Text=$"Son hareket    ·    {Catalog.Position(id)}";
        Update("Hazır");
    }
    private void Update(string state)
    {
        progress.Text=$"{counts.Count(c=>c>0)} / {keys.Count}   ·   {state}";
        report?.Invoke($"{progress.Text} · {last.Text}\n"+string.Join("  ",
            keys.Values.Where(i=>counts[i]>0).Select(i=>$"{i+1:00}×{counts[i]}")));
    }
}

internal partial class Editor
{
    private async Task OpenPadTest()
    {
        if(busy || !MatchesProfile || Device.Writable || replug!=null) return;
        busy=true;
        try {
            var image=await Task.Run(Device.ReadStable);
            if(!MatchesProfile || !image.Same(live!)) throw new InvalidDataException("Profil değişmiş. Cihazı yeniden oku.");
            var test=new PadTest(image){Owner=Owner};
            test.ShowDialog();
            if(!image.Same(await Task.Run(Device.ReadImage))) throw new InvalidDataException("Test sırasında profil değişti. Yeniden oku.");
            Results(image).Keys.UnionWith(test.Tested);
            status="Ön plan testi kapandı. Cihaza ayar yazılmadı.";
        }
        catch(Exception e) {status=e.Message;}
        finally {busy=false;Render();}
    }
}

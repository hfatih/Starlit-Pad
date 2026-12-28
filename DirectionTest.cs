using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private sealed class DirectionRun
    {
        private int right;
        public int Step {get;private set;}
        public int Start=>16+Step/2*3;
        public DialChoice?[] Result {get;}=new DialChoice?[3];
        public void Record(int id)
        {
            if(Step>=6 || id<Start+1 || id>Start+2) throw new InvalidDataException("Başka bir düğme algılandı.");
            if(Step%2==0) right=id;
            else Result[Step/2]=DialProbe.Resolve(Start,right,id);
            Step++;
        }
    }
    private async Task MeasureAll()
    {
        if(Owner==null || busy || !MatchesProfile || Device.Writable || replug!=null) return;
        var image=live!;
        if(!Enumerable.Range(0,3).All(i=>DialProbe.Eligible(image.Profile,16+3*i))) return;
        var run=new DirectionRun();
        var window=new Window {Owner=Owner,Title="Starlit Pad   ·   Yön ölçümü",Icon=Logo(),
            Background=Paint(Panel),FontFamily=Body,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,MaxHeight=SystemParameters.WorkArea.Height};
        var header=Text("Düğme 1 / 3",20,Ink,true);
        var instruction=Text("Hazır olduğunda başlat.",17,Blue,true);
        var results=Stack();
        var cancel=ActionButton("Vazgeç",()=>window.DialogResult=false);cancel.IsCancel=true;
        var action=ActionButton("Ölçümü başlat",null,Blue,Paper);
        var group=Stack(header,Space(7),Hint("Test boyunca pencereyi önde tut. Düğmelere basma. Mevcut komutlar çalışır. Ses, parça ve ekran parlaklığı değişebilir."),
            Rule(),instruction,Space(12),results,Rule(),ArrangeParts(Row(cancel,Space(7)),Dock.Left,action));
        var frame=Box(group,Panel,0,23);frame.Width=444;window.Content=Scroll(frame);
        using var stop=new CancellationTokenSource();
        Task? pending=null;
        window.Closing+=(_,_)=>stop.Cancel();
        window.Deactivated+=(_,_)=>{if(pending is {IsCompleted:false}) stop.Cancel();};
        async Task Collect()
        {
            action.IsEnabled=false;
            try {
                while(run.Step<6) {
                    header.Text=$"Düğme {run.Step/2+1} / 3    ·    {run.Step+1}. hareket";
                    instruction.Text="Profil kontrol ediliyor. Henüz çevirme.";
                    using var step=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    step.CancelAfter(TimeSpan.FromSeconds(25));
                    var id=await DialProbe.Measure(image,run.Start,()=>{
                        if(!window.IsActive) throw new OperationCanceledException();
                        instruction.Text=run.Step%2==0?"Şimdi sağa bir tık çevir  ↷":"Şimdi sola bir tık çevir  ↶";
                    },step.Token);
                    step.Token.ThrowIfCancellationRequested();
                    string label=$"{run.Step/2+1}   ·   "+(run.Step%2==0?"Sağ":"Sol");
                    run.Record(id);
                    if(run.Step%2==0) RememberDirections(image,run.Step/2-1,run.Result[run.Step/2-1]!);
                    results.Children.Add(Stack(ArrangeParts(Text(image.Profile.Keys[id].Label,14,Ink,true),
                        Dock.Right,Caption(label)),Space(5)));
                }
                header.Text="Altı hareket ölçüldü";
                instruction.Text="Kapatırsan sonuç yalnız bu oturumda görünür. Kaydet seçeneği bu bilgisayardaki yönleri günceller.";
                cancel.Content="Kaydetmeden kapat";
                action.Content="Yönleri kaydet";action.IsEnabled=true;
            } catch(Exception e) {
                instruction.Text=e is OperationCanceledException?"Ölçüm durdu veya süre doldu. Kayıt değişmedi.":e.Message;
                cancel.Content="Kapat";
            }
        }
        action.Click+=(_,_)=>{
            if(run.Step==6) window.DialogResult=true;
            else if(pending==null) pending=Collect();
        };
        busy=true;
        try {
            bool save=window.ShowDialog()==true;
            if(pending!=null) await pending;
            if(!save || run.Step!=6) {status="Ölçüm kaydedilmedi.";return;}
            if(Device.Writable || !ReferenceEquals(image,live) || !image.Same(await Task.Run(Device.ReadImage)))
                throw new InvalidDataException("Cihaz değişti. Önceki yönler korundu.");
            DialChoice.Save(run.Result);directions=run.Result;
            status="Üç düğmenin yönleri bu bilgisayara kaydedildi.";
        } catch(Exception e) {status=e.Message;}
        finally {busy=false;Render();}
    }
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private sealed class ReplugTest(PadImage start)
    {
        public PadImage Start {get;}=start;
        public bool Removed {get;set;}

        public string Compare(PadImage now)
        {
            if(!Removed) return "USB ayrılması algılanmadı.";
            if(Start.Profile.Model!=now.Profile.Model || Start.Profile.Active!=now.Profile.Active ||
               !Start.Raw.AsSpan(4282,10).SequenceEqual(now.Raw.AsSpan(4282,10)))
                return "Profil veya cihaz bilgisi değişti. Sonuç karşılaştırılamadı.";
            var changes=new List<string>();
            foreach(var (label,offset,length) in new[]{("atama",0,100),("tuş rengi",100,75),
                ("ışık efekti",175,11),("makro alanı",186,4096)})
                if(!Start.Raw.AsSpan(offset,length).SequenceEqual(now.Raw.AsSpan(offset,length))) changes.Add(label);
            var missing=new List<int>();
            foreach(int n in Enumerable.Range(1,6)) {
                if(!Start.Presets.TryGetValue(n,out var first) || !now.Presets.TryGetValue(n,out var next))
                    missing.Add(n);
                else if(!first.SequenceEqual(next)) changes.Add($"önayar {n}");
            }
            var title=changes.Count==0?"4.292 bayt aynı.":"Fark var · "+string.Join(", ",changes)+".";
            return title+(missing.Count==0?(changes.Count==0?" Altı önayar da aynı.":""):
                " Karşılaştırılamayan önayarlar · "+string.Join(", ",missing));
        }
    }

    private ReplugTest? replug;
    private sealed class TestResults
    {
        public HashSet<int> Keys {get;}=[];
        public HashSet<int> Presses {get;}=[];
        public DialChoice?[] Measured {get;}=new DialChoice?[3];
        public int Turns=>2*Measured.Count(m=>m!=null);
        public int Count=>Keys.Count+Presses.Count+Turns;
    }
    private TestResults? testResults;
    private TestResults Results(PadImage image)
    {
        if(live==null || !live.Same(image) || Device.Writable)
            throw new InvalidDataException("Cihaz durumu değişti. Testi yeniden başlat.");
        return testResults??=new();
    }
    private void RememberDirections(PadImage image,int dial,DialChoice choice)=>
        Results(image).Measured[dial]=choice;
    private string reconnectSummary="Henüz karşılaştırılmadı.";
    private void StopReplug()
    {
        if(replug==null) return;
        replug=null;reconnectSummary="Karşılaştırma iptal edildi.";
    }
    private void FinishReplug(PadImage now)
    {
        reconnectSummary=replug!.Compare(now);
        replug=null;
    }
    private async Task BeginReplug()
    {
        if(busy || Device.Writable || live==null || replug!=null || Owner==null) return;
        var expected=live;
        busy=true;status="En son kaydedilen cihaz ayarları iki kez okunuyor…";Render();
        try {
            var image=await Task.Run(Device.ReadStable);
            if(!expected.Same(image) || !ReferenceEquals(expected,live))
                throw new InvalidDataException("Cihaz değişmiş. Önce taslağı koruyarak yeniden oku.");
            Local.CheckDraft(image.Profile,null);
            replug=new(image);
            status="Test hazır. Aşağıdaki USB uyarısını kontrol et.";
        } catch(Exception e) {status=e.Message;}
        finally {busy=false;Render();}
    }

    private UIElement DialGrid(Profile view,TestResults results)
    {
        var grid=Stack();
        UIElement Label(string caption) {
            var t=Text(caption,13,Muted,true);
            t.HorizontalAlignment=HorizontalAlignment.Center;
            return t;
        }
        var spacer=Space(36);spacer.Height=1;
        grid.Children.Add(ArrangeParts(spacer,Dock.Left,EqualRow(Label("↶  Sola"),Label("Bas"),Label("Sağa  ↷"))));
        for(int n=0;n<3;n++) {
            int start=16+3*n;
            bool measured=results.Measured[n] is { } value && value.Reversed==DialChoice.Swap(directions[n]);
            Button Cell(int offset) {
                int id=DialIndex(start+offset);
                bool hit=offset==0?results.Presses.Contains(id):measured;
                var name=Text(Display(view.Keys[id]),13,hit?Blue:Ink,true);
                name.TextAlignment=TextAlignment.Center;
                var button=ActionButton(name,()=>SelectKey(id),hit?"#293526":White,Ink,hit?"#608339":Line);
                button.Padding=new(4,8,4,8);
                button.ToolTip=Position(id)+"   ·   "+(hit?"Test edildi":"Atamayı aç")+"   ·   #"+id;
                System.Windows.Automation.AutomationProperties.SetName(button,Position(id)+" · "+name.Text);
                return button;
            }
            var number=Text($"0{n+1}",13,Muted,true,true);number.Width=36;
            grid.Children.Add(ArrangeParts(number,Dock.Left,EqualRow(Cell(1),Cell(0),Cell(2))));
        }
        return grid;
    }

    private UIElement HardwareTests()
    {
        var image=live;
        bool ready=image!=null && !Device.Writable && replug==null;
        var view=image?.Profile??Pad;
        var results=testResults??new TestResults();
        int keys=Enumerable.Range(0,12).Count(i=>!Local.Locked(i));
        int eligible=new PressRun(view).Total;
        bool turnReady=Enumerable.Range(0,3).All(i=>DialProbe.Eligible(view,16+3*i));
        bool mismatch=Enumerable.Range(0,3).Any(i=>results.Measured[i] is { } m && m.Reversed!=DialChoice.Swap(directions[i]));
        Button Run(string name,Action click,bool enabled) {
            var b=ActionButton(name,click,White,Blue);
            b.IsEnabled=enabled;b.Padding=new(12,8,12,8);
            return b;
        }
        UIElement Test(string title,string description,string result,Button button)=>Stack(
            ArrangeParts(Row(Space(8),button),Dock.Right,Text(title,16,Ink,true)),Space(4),
            Hint(description),Space(6),Text(result,13,Blue,true),Rule());
        string Summary(int count,int total)=>count==0?"Henüz denenmedi":$"{count} / {total} doğrulandı";
        var summary=replug==null?reconnectSummary:replug.Removed?"Pad ayrıldı. Aynı pad’i yeniden bağla.":
            $"Profil {replug.Start.Profile.Active+1} okundu. Pad’in ayrılması bekleniyor.";
        var list=Stack(
            DialGrid(view,results),Space(8),
            mismatch?Notice("Ölçülen yönlerle ekrandaki oklar farklı. Kaydetmeden önce Düğme yönleri ekranını kontrol et."):
                Hint(image==null?"Çevrimdışı taslak. Bir hareketi seçerek düzenle.":"Cihazdaki atamalar gösteriliyor. Bir hareketi seçerek taslakta düzenle."),Rule(),
            Test("Düğmeye basma",eligible==0?"Her merkez için diğer atamalardan farklı bir medya komutu gerekiyor.":
                eligible<3?$"{eligible} düğme uygun. Yalnız benzersiz medya komutları ayırt edilebilir.":
                "Düğmeyi çevirmeden basıp bırak. Oynatma, dosya penceresi ve ses etkilenebilir.",
                Summary(results.Presses.Count,3),Run("Basma testi",async()=>await TestPresses(),ready && MatchesProfile && eligible>0)),
            Test("Çevirme yönleri",turnReady?"Önce sağa, sonra sola birer tık çevir. Parça, parlaklık ve ses değişebilir.":
                "Altı farklı medya komutu gerekiyor. Uygun düğmeleri tek tek ölçebilirsin.",
                Summary(results.Turns,6),Run("Sırayla ölç",async()=>await MeasureAll(),ready && MatchesProfile && turnReady)),
            Test("Kare tuşlar","Sayısal tuşları istediğin sırada dene. Test penceresi önde olmalı.",
                Summary(results.Keys.Count,keys),Run("Tuş testi",async()=>await OpenPadTest(),ready && MatchesProfile && keys>0)),
            Test("Yeniden bağlantı","Pad’i ayırmadan önce hub’a bağlı diskleri güvenle çıkar. Ayrılma algılandıktan sonra aynı pad’i bağla.",
                summary,replug==null?Run("Karşılaştır",async()=>await BeginReplug(),ready):
                    Run("Testi durdur",()=>{StopReplug();Render();},true)),
            Test("Şeritler   ·   06","Aydınlatma ekranından ilk kareye bak. Önizleme ayar yazmaz.",
                image?.Profile.Mode==6?"Cihaz 06 modunda.":PadEdit.StripeRecord(StripePreset)?"06 kaydı okundu.":"Standart kayıt yok.",
                Run("Önizle",()=>{stripePreview=true;Go(2);},replug==null)));
        UIElement Track(string label,int count,int total) {
            var cells=Enumerable.Range(0,total).Select(i=>{
                var bar=Box(null,i<count?Blue:Line,2);bar.Height=5;return bar;
            }).ToArray();
            return Stack(ArrangeParts(Text($"{count} / {total}",13,count==total?Blue:Muted,true,true),Dock.Right,
                Text(label,14,Ink,true)),Space(5),EqualRow(cells),Space(14));
        }
        var side=Stack(Text("K12HUBN3",20,Ink,true),Space(5),
            Text(image==null?"USB bekleniyor":$"0819:D18A   ·   Profil {image.Profile.Active+1}",13,Blue,true,true),Rule(),
            Caption("Bu oturumda doğrulanan"),Space(3),Text($"{results.Count} / {keys+9} hareket",23,Ink,true),Space(18),
            Track("Basma",results.Presses.Count,3),Track("Çevirme",results.Turns,6),Track("Tuşlar",results.Keys.Count,keys),
            Hint(Device.Writable?"Önce Cihaz ekranında salt okumaya dön.":!MatchesProfile?"Test için etkin profili aç.":
                "Testler ayar yazmaz. Bağlantı kesilince veya etkin ayarlar değişince sayaçlar sıfırlanır."),
            Space(8),ActionButton("Atamalara dön",()=>Go(0),White,Blue),
            Rule(),ActionButton("Düğme yönleri",()=>OpenDials(0)),Space(8),ActionButton("Cihaza dön",()=>Go(4)),
            Rule(),Caption("Yeniden bağlantı"),Space(6),
            Hint("Yalnız etkin profil ve okunabilen önayarlar karşılaştırılır. Güç kesintisi ve aynı modelden iki cihaz ayırt edilemez."));
        return SplitView(ArrangeParts(Stack(Title("Donanım testleri"),Space(4),
            Hint("Yeşil hücreler bu oturumdaki doğrulanmış hareketleri gösterir."),Rule()),Dock.Top,Scroll(list)),side);
    }
}

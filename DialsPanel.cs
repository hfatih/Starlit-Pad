using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private DialChoice?[] directions=DialChoice.Load();
    private CancellationTokenSource? measuring;
    private int DialIndex(int id)=>Pad.Spec.Main?DialChoice.Map(id,directions):id;
    private string Position(int id)=>Catalog.Position(DialIndex(id));
    private void OpenDials(int dial)
    {
        selected=16+3*dial;
        Go(13);
    }
    private void StoreDirection(int dial,DialChoice? choice)
    {
        var updated=directions.ToArray();
        updated[dial]=choice;
        try {
            DialChoice.Save(updated);
            directions=updated;
            selected=16+3*dial;
            status=choice==null?"Modelin varsayılan yönleri geri geldi.":"Yönler bu bilgisayara kaydedildi. USB ayarları aynı.";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {
            status="Yön kaydedilemedi. Önceki seçim korundu.";
        }
        Render();
    }
    private StackPanel DialsPanel()
    {
        int dial=(selected-16)/3,start=16+dial*3;
        var choice=directions[dial];
        Button PickDial(int i) => ActionButton($"Düğme {i+1}",()=>OpenDials(i),
            dial==i?"#334127":White,dial==i?Blue:Ink,dial==i?"#779640":Line);
        var view=MatchesProfile?live!.Profile:Pad;
        var panel=Stack(Title("Düğme yönleri"),Space(12),EqualRow(PickDial(0),PickDial(1),PickDial(2)),Space(18),
            Caption(MatchesProfile?"Cihazdaki atamalar":"Taslak atamaları"),Space(9));
        foreach(var (offset,label) in new[]{(1,"↶  Sol"),(0,"Bas"),(2,"Sağ  ↷")}) {
            int raw=DialIndex(start+offset);
            var name=Text(label,14,selected==raw?Blue:Muted,true);name.Width=62;
            var addr=Text($"#{raw}",12,Muted,false,true);
            var row=ArrangeParts(addr,Dock.Right,ArrangeParts(name,Dock.Left,Text(view.Keys[raw].Label,13,Ink,true)));
            panel.Children.Add(Box(row,selected==raw?"#293325":White,6,10));
            panel.Children.Add(Space(4));
        }
        panel.Children.Add(Space(6));
        panel.Children.Add(Text((choice==null?"K12HUBN3   ·   Model varsayılanı":choice.Measured?"İki yön ölçüldü":"Elle ayarlandı")+
            (!DialChoice.Swap(choice)?"   ·   SDTech sırası":""),13,Blue,true));
        panel.Children.Add(Rule());
        panel.Children.Add(Text("Fiziksel yön testi",16,Ink,true));
        panel.Children.Add(Space(7));
        if(!MatchesProfile || Device.Writable || replug!=null)
            panel.Children.Add(Hint("Test için pad’i bağla, etkin profili oku ve salt okumayı aç."));
        else if(!DialProbe.Eligible(view,start))
            panel.Children.Add(Hint("Bu düğmenin iki yönü de kendine özgü bir medya komutu göndermeli. Eşleşme belirsiz, yönleri elle seçebilirsin."));
        else panel.Children.Add(ProbeControls(live!,dial));
        panel.Children.Add(Rule());
        panel.Children.Add(EqualRow(ActionButton("Yönleri değiştir",()=>StoreDirection(dial,new(!DialChoice.Swap(choice),false))),
            ActionButton("Sıfırla",()=>StoreDirection(dial,null))));
        panel.Children.Add(Space(8));
        panel.Children.Add(Hint("Bu bilgisayardaki K12HUBN3 görünümüne uygulanır. Ham tuş numaraları ve cihaz ayarları değişmez."));
        return panel;
    }

    private StackPanel ProbeControls(PadImage expected,int dial)
    {
        int start=16+dial*3;
        var note=Hint("Önce sağa, sonra sola birer tık çevir. Mevcut komutlar çalışır. Parça, parlaklık veya ses değişebilir.");
        var action=ActionButton("Sağ yönü ölç",null,Blue,Paper);
        var cancel=ActionButton("İptal",()=>measuring?.Cancel());
        cancel.Visibility=Visibility.Collapsed;
        var panel=Stack(note,Space(10),action,cancel);
        int right=0;
        DialChoice? result=null;
        action.Click+=async (_,_)=>{
            if(result!=null) {StoreDirection(dial,result);return;}
            if(measuring!=null || !ReferenceEquals(expected,live) || Device.Writable) return;
            bool first=right==0;
            using var attempt=new CancellationTokenSource(TimeSpan.FromSeconds(18));
            measuring=attempt;
            void Stop(object? sender,EventArgs args)=>attempt.Cancel();
            var window=Owner;
            if(window!=null) window.Deactivated+=Stop;
            note.Text="Etkin profil kontrol ediliyor. Henüz çevirme.";
            action.Visibility=Visibility.Collapsed;cancel.Visibility=Visibility.Visible;
            try {
                int raw=await DialProbe.Measure(expected,start,()=>{
                    note.Text=$"Düğme {dial+1}   ·   Şimdi {(first?"sağa  ↷":"sola  ↶")} bir tık çevir. Basma.";
                    note.Foreground=Paint(Blue);
                },attempt.Token);
                attempt.Token.ThrowIfCancellationRequested();
                if(!ReferenceEquals(expected,live) || Device.Writable) return;
                if(first) {
                    right=raw;
                    note.Text=$"Sağ   ·   #{raw}   {expected.Profile.Keys[raw].Label}\nŞimdi sol yönü ölç.";
                    action.Content="Sol yönü ölç";
                } else {
                    result=DialProbe.Resolve(start,right,raw);
                    RememberDirections(expected,dial,result);
                    note.Text=$"Sağ   ·   #{right}   {expected.Profile.Keys[right].Label}\nSol     ·   #{raw}   {expected.Profile.Keys[raw].Label}";
                    action.Content="Ölçümü bu bilgisayara kaydet";
                }
            }
            catch(Exception ex) {
                right=0;
                action.Content="Sağ yönü yeniden ölç";
                note.Text=ex switch {
                    OperationCanceledException=>"Test durdu veya süre doldu. Yönler korunuyor.",
                    InvalidDataException=>ex.Message,
                    _=>"Medya bağlantısı okunamadı. Pad’i yeniden bağlayıp dene."
                };
                note.Foreground=Paint(Muted);
            }
            finally {
                if(window!=null) window.Deactivated-=Stop;
                measuring=null;
                action.Visibility=Visibility.Visible;cancel.Visibility=Visibility.Collapsed;
            }
        };
        return panel;
    }
}

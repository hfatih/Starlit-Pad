using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Catalog;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private static string EffectHint(byte code,int mode) => code switch {
        19=>"V101 bu atamayı işlemeden dönüyor. Starlit Pad’de Ctrl + Page Down ile sonraki yerel profili açabilirsin.",
        0=>mode==0?"Işık yeniden açılır.":"Işık kapanır.",
        _ when mode==0=>"Işık kapalıyken önce RGB aç / kapat komutunu kullan.",
        1 when mode<5=>$"{Modes[mode]} → {Modes[mode+1]}",
        1 when mode==5=>"Tuşa özel → Şeritler (06). Aydınlatma ekranında ilk kareyi inceleyebilirsin.",
        1=>"Şeritler (06) → Sabit",
        2 or 3 when mode is not (2 or 3 or 4)=>"Bu efekt hız ayarını desteklemiyor. Nefes, Tepki veya Dalga seç.",
        2 or 3=>"Hız bir kademe değişir. Üç hız seviyesi var.",
        4 when mode==4=>"Dalga modunda renk kısayolu devre dışı görünüyor.",
        4=>"Kayıtlı renkler arasında ilerler.",
        5 or 6=>"Parlaklık bir kademe değişir. Beş parlaklık seviyesi var.",
        _=>"Bu kodun işlevi bilinmiyor."
    };
    private StackPanel TrialPanel()
    {
        var key=Pad.Keys[selected];
        if(Local.Locked(selected) || key.Type==96 && Local.Reserved(key.A))
            return Stack(Hint("Bu kontrol yerel ayarlarda kilitli."));
        var panel=Stack(SelectionHeader(key),Rule(),Caption("Taslak önizlemesi"),Space(8),
            Hint("Yalnız ekranda gösterilir. Bilgisayara tuş veya fare komutu gönderilmez."),Space(14));
        if(key.Type!=96) {
            string kind=key.Type switch {32=>"Klavye",48=>"Medya",16=>"Fare",31=>"Pad işlevi",
                64=>"Sistem",0=>"Atama yok",_=>"Tanımlanmayan işlev"};
            panel.Children.Add(Stack(Text(kind,13,Muted),Space(3),Text(Display(key),22,Blue,true)));
            if(key.Type==31 && Pad.Spec.Main) {
                panel.Children.Add(Stack(Space(12),Text($"1F {key.A:X2} {key.B:X2} {key.C:X2}",14,Ink,true,true),
                    Space(12),Caption("V101   ·   Taslaktaki efekt"),Space(4),Hint(EffectHint(key.A,Pad.Mode)),
                    Space(6),Hint("Paket incelemesine dayalı tahmin. Cihazda denenmedi.")));
            }
            if(key.Type!=0) {
                var shared=Pad.Spec.Targets.Where(i=>!Local.Locked(i) && i!=selected && Pad.Keys[i]==key).Select(Position);
                if(shared.Any()) panel.Children.Add(Stack(Space(18),Caption("Aynı atama"),Space(6),Hint(string.Join(", ",shared))));
            }
            if(selected>=16) {
                panel.Children.Add(Rule());
                int first=selected-(selected-16)%3;
                foreach(var (offset,label) in new[]{(1,"Sol"),(0,"Bas"),(2,"Sağ")}) {
                    int i=DialIndex(first+offset);
                    panel.Children.Add(Stack(ArrangeParts(Text(label+"     ",13,Muted),
                        Dock.Left,Text(Display(Pad.Keys[i]),14,i==selected?Blue:Ink,true)),Space(9)));
                }
            }
            panel.Children.Add(Stack(Space(18),ActionButton("Atamayı düzenle",()=>Go(0))));
            return panel;
        }
        var steps=Pad.Macros[key.A];
        long ms=steps.Sum(s=>(long)s.Delay);
        string total=key.C==0 && key.B>1?$"   ·   {ms*key.B:N0} ms toplam":"";
        panel.Children.Add(Stack(Text($"{steps.Count} adım   ·   {ms:N0} ms / tur",17,Ink,true),
            Space(4),Text(Display(key)+total,13,Blue,true),Space(12),
            ActionButton("Makroyu düzenle",()=>{macro=key.A;Go(1);}),Rule()));
        if(steps.Count==0) {panel.Children.Add(Hint("Bu yuvada adım yok."));return panel;}
        var offsets=new long[steps.Count];
        for(int i=1;i<steps.Count;i++) offsets[i]=offsets[i-1]+steps[i-1].Delay;
        var detail=new Border();
        int step=0;
        var prev=ActionButton("Önceki adım",null);
        var next=ActionButton("Sonraki adım",null);
        void Show(int index) {
            step=Math.Clamp(index,0,steps.Count-1);
            prev.IsEnabled=step>0;next.IsEnabled=step<steps.Count-1;
            var s=steps[step];
            string action=s.Type==4?"Kaydır":s.Down?"Bas":"Bırak";
            detail.Child=Stack(Text($"{step+1} / {steps.Count}     +{offsets[step]:N0} ms",13,Muted,true,true),Space(7),
                Text(s.Label+"   ·   "+action,19,Blue,true),Space(6),Hint($"Sonrasında {s.Delay:N0} ms bekle."));
        }
        prev.Click+=(_,_)=>Show(step-1);next.Click+=(_,_)=>Show(step+1);
        Show(0);
        panel.Children.Add(Stack(detail,Space(13),EqualRow(prev,next)));
        return panel;
    }
}

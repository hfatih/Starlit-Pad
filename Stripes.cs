using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    // Önizleme ayrıdır. Yalnız doğrulanan cihaz önayarı açık seçimle aktarılabilir.
    private bool stripePreview;
    private bool ShowStripes=>tab==2 && (stripePreview || Pad.Mode==6);
    private byte[]? StripePreset=>MatchesProfile?live!.Presets.GetValueOrDefault(6):null;

    // Paket V101 0x2A10–0x2AD6, ilk kare. Cihaz 32 sanal konumdan ilk 12'sini gösteriyor.
    // 0x117A'daki seviye tablosu, 0x2A4C'deki otomatik renk adımı.
    private static Color StripeTone(int index,byte[]? preset)
    {
        if(index is <0 or >=12 || index%2==0) return Colors.Black;
        ReadOnlySpan<byte> levels=[47,79,127,175,255];
        bool valid=preset is [1,0,6,<=4,<=2,<=1,<=1,_,_,_,_];
        bool auto=!valid || preset![7]==7;
        byte hue=auto?(byte)(3*(index%8)):preset![8];
        byte sat=auto?(byte)255:preset![9];
        byte value=levels[valid?preset![3]:4];
        // Renk dönüşümü yaklaşık. Firmware'deki 0–6 paletinde hazır renk numaraları kullanılır.
        if(valid && preset![7]<7) {
            ReadOnlySpan<byte> palette=[0,42,84,94,170,212,0];
            hue=palette[preset[7]];
            sat=preset[7]==6?(byte)0:(byte)255;
        }
        if(valid && preset![7]>7) value=preset[10];
        var rgb=Convert.FromHexString(FromHsv([hue,sat,value]));
        return Color.FromRgb(rgb[0],rgb[1],rgb[2]);
    }
    private UIElement StripeSelector()
    {
        bool open=ShowStripes;
        var badge=Text(Pad.Mode==6?"Taslakta":open?"Önizleme açık":"Önizle",12,open?Blue:Muted,true);
        var emblem=Row();
        for(int i=0;i<4;i++) {
            var color=i%2==0?"#525A63":i==1?"#FF623F":"#FF994A";
            var stripe=Box(null,color,1.5);stripe.Width=4;stripe.Height=17;
            emblem.Children.Add(stripe);emblem.Children.Add(Space(3));
        }
        var heading=Row(emblem,Space(9),Text("Şeritler",14,Ink,true),Space(9),Text("06",12,Muted,false,true));
        var btn=ActionButton(ArrangeParts(badge,Dock.Right,heading),()=>{
            if(colorPending) {
                MessageBox.Show(Owner!,"Önce düzenlediğin rengi uygula veya geri al.","Starlit Pad");
                return;
            }
            if(Pad.Mode==6) return;
            stripePreview=!stripePreview;
            Render();
        },open?"#293526":White,Ink,open?"#68873B":Line);
        btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        btn.Margin=new(3,4,3,1);btn.Padding=new(12,9,12,9);
        btn.ToolTip=Pad.Mode==6?"Taslakta seçili efekt":"Taslaktaki ışığı değiştirmeden ilk kareyi göster.";
        System.Windows.Automation.AutomationProperties.SetName(btn,"Şeritler");
        return btn;
    }
    private StackPanel StripePanel()
    {
        var raw=StripePreset;
        var panel=Stack(Space(15),Text("İlk kare",17,Ink,true),Space(6),
            Hint("Desen ikinci ve dördüncü sütunu aydınlatıyor. Renkler yaklaşık gösterilir."),Rule());
        if(raw!=null) {
            panel.Children.Add(Stack(
                ArrangeParts(Text("USB   ·   06",12,Blue,true,true),Dock.Right,Caption("Cihazdan okundu")),Space(11),
                ArrangeParts(Text($"{raw[3]} / 4",13,Ink,true,true),Dock.Right,Hint("Parlaklık")),Space(7),
                ArrangeParts(Text(raw[7]==7?"Otomatik":raw[7]<7?$"Palet {raw[7]+1}":"Özel",13,Ink,true),
                    Dock.Right,Hint("Renk")),Space(7),
                ArrangeParts(Text(raw[4].ToString(),13,Ink,true,true),Dock.Right,Hint("Hız alanı")),Space(13),
                Text(string.Join(" ",raw.Select(b=>b.ToString("X2"))),12,Muted,false,true)));
        } else panel.Children.Add(Hint("Önayar okunamadı. Örnek renklerle gösteriliyor."));
        panel.Children.Add(Stack(Rule(),Hint("Bu önayar SDTech menüsünde yok. Şeritler adını ilk kareye göre verdik. Fiziksel görünümü henüz doğrulanmadı.")));
        if(PadEdit.StripeRecord(raw)) {
            if(Pad.Mode!=6 || Pad.Hsv.Any(b=>b!=255) || Pad.Brightness!=raw![3] ||
                Pad.Speed!=raw[4] || Pad.SingleColor!=false) {
                panel.Children.Add(Stack(Space(12),Primary("06 önayarını taslağa al",()=>{
                    stripePreview=false;
                    SelectEffect(6,true);
                })));
            } else {
                panel.Children.Add(Stack(Space(8),Hint("Yalnızca cihazın kendi otomatik paleti kullanılır. USB yazımı deneysel."),SaveControls(null)));
            }
        } else panel.Children.Add(Stack(Space(8),Hint("Standart 06 kaydı doğrulanamadı. Yalnızca önizleme kullanılır.")));
        if(Pad.Mode!=6) panel.Children.Add(Stack(Space(8),ActionButton("Önizlemeyi kapat",()=>{stripePreview=false;Render();},White,Blue)));
        return panel;
    }
}

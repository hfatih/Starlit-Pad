using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Catalog;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private static byte[] ToHsv(string hex)
    {
        var rgb=Convert.FromHexString(hex);
        double r=rgb[0],g=rgb[1],b=rgb[2],max=rgb.Max(),d=max-rgb.Min();
        double h=d==0?0:max==r?(g-b)/d:max==g?2+(b-r)/d:4+(r-g)/d;
        return [(byte)Math.Round(((h+6)%6)*255/6),(byte)(max==0?0:Math.Round(255*d/max)),(byte)max];
    }
    private static string FromHsv(byte[] hsv)
    {
        double h=hsv[0]*6.0/255, s=hsv[1]/255.0, v=hsv[2];
        byte Channel(int offset) {
            double k=(h+offset)%6;
            return (byte)Math.Round(v*(1-s*Math.Clamp(Math.Min(k,4-k),0,1)));
        }
        return Convert.ToHexString(new byte[]{Channel(5),Channel(3),Channel(1)});
    }
    private StackPanel Profiles()
    {
        var name=new TextBox { Text=Pad.Name, MaxLength=42, Padding=new(8),FontSize=15 };
        var msg=Text("",13,"#FFC39B");
        var pane=Stack(Title("Profiller"),Space(9),
            Caption("Taslak düzenleri"),Space(6),
            EqualRow(ActionButton("Sayısal",()=>Preset(false)),ActionButton("Kodlama",()=>Preset(true))),
            Space(6),Hint("Taslaktaki açık tuşları düzenler. Düğmeler ve ışıklar korunur."),
            Space(4));
        if(Pad.Spec.Main) pane.Children.Add(Stack(Space(4),
            ActionButton("SDTech başlangıç düzenleri",()=>Go(11),White,Blue),Space(6),
            ActionButton("Yerel profiller",()=>Go(12),White,Blue),Space(7),
            Hint("Ctrl + 1–6 ile kaydını aç. Ctrl + Page Up / Down ile önceki veya sonraki kayda git. Cihaz profili aynı kalır.")));
        pane.Children.Add(Stack(Rule(),Caption("Cihaz profilleri"),Space(6)));
        for(int i=0;i<Pad.Count;i++)
        {
            int number=i;
            bool active=i==live?.Profile.Active;
            var label=active?"Etkin":live==null?"Çevrimdışı":!Device.Writable?"Salt oku":"Etkinleştir";
            var value=Text(label,12,active?Blue:Muted,true); value.TextAlignment=TextAlignment.Right;
            var item=ActionButton(ArrangeParts(Text($"Profil {i+1}",14,Ink,true),Dock.Left,value),
                active || live==null || !Device.Writable?null:async()=>await Activate(number),active?"#283221":White,Ink,active?"#607742":Line);
            item.HorizontalContentAlignment=HorizontalAlignment.Stretch;item.Margin=new(0,2,0,2);
            item.Cursor=active || live==null || !Device.Writable?System.Windows.Input.Cursors.Arrow:System.Windows.Input.Cursors.Hand;
            item.Padding=new(12,8,12,8);
            System.Windows.Automation.AutomationProperties.SetName(item,$"Profil {i+1} · {label}");
            pane.Children.Add(item);
        }
        pane.Children.Add(Stack(Space(6),Hint(Pad.Spec.Main?!Device.Writable?"Salt okuma sırasında yalnız etkin profil okunabilir.":"Etkinleştir, cihaz profilini değiştirir. Taslak düzenleri fiziksel profili değiştirmez.":"Diğer modeller için yalnızca bilgisayara taslak kaydedilir."),
            Rule(),Caption("Bilgisayardaki taslağın adı"),Space(6),name,msg,Space(8),
            ActionButton("Adı değiştir",()=>{
                if(string.IsNullOrWhiteSpace(name.Text)) {msg.Text="Bir ad gir.";return;}
                Pad.Name=name.Text.Trim(); Edited();
            }),Space(10),Hint("Her profil için ayrı bir taslak kaydedebilirsin."),
            Rule(),Text(Pad.Spec.Id+"   /   FW 101",13,Muted,true,true),Space(6),
            Hint($"{Pad.Spec.Keys} tuş, {Pad.Spec.Knobs} düğme, {Pad.Macros.Length} makro yuvası. Toplam {Pad.Steps} kayıtlı adım.")));
        return pane;
    }
    private void Preset(bool developer)
    {
        if(dirty && MessageBox.Show(Owner!,"Taslakta açık tuşların atamaları değişecek. Devam edilsin mi?",
            "Düzen seç",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        SetLayout(developer);
        Edited();
    }
    private void SetLayout(bool developer)
    {
        static Binding Key(byte code,byte modifiers=0)=>new(32,modifiers,code,0);
        Binding[] layout=developer
            ? [Key(22,1),Key(9,1),Key(9,3),Key(19,1),
               Key(29,1),Key(27,1),Key(6,1),Key(25,1),
               Key(29,3),Key(19,3),Key(59),Key(69)]
            : [Key(86),Key(95),Key(96),Key(97),
               Key(87),Key(92),Key(93),Key(94),
               Key(98),Key(89),Key(90),Key(91)];
        for(int i=0;i<Math.Min(Pad.Spec.Keys,layout.Length);i++) if(!Local.Locked(i)) Pad.Keys[i]=layout[i];
        Pad.Name=developer?"Kodlama":"Sayısal";
        selected=Pad.Spec.Targets.FirstOrDefault(i=>!Local.Locked(i),0);
        tab=0;
    }
}

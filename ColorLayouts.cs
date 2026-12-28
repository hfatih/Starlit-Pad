using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private bool palettes;
    private static readonly (string Name,string[] Stops)[] Ramps=[
        ("Kutup",["1452FF","26D8DA","88FFB2"]),("Gün batımı",["933CF6","FF4158","FFB23B"]),
        ("Nar",["AD093B","FA3152","FF8374"]),("Okyanus",["191CA9","165AFF","43CBFF"]),
        ("Limon",["00B78A","A9ED3A","FFE882"]),("Leylak",["6756EC","C289FF","FFB3D1"])
    ];
    private record LightLayout(string Model,int Mode,int Brightness,int Speed,bool? SingleColor,byte[] Hsv,string?[] Colors);

    private LightLayout LayoutFromPad()=>new(Pad.Model,Pad.Mode,Pad.Brightness,Pad.Speed,Pad.SingleColor,
        [..Pad.Hsv],Enumerable.Range(0,Pad.Spec.Keys).Select(i=>Local.LedLocked(i)?null:Pad.Colors[i]).ToArray());

    private void UseLayout(LightLayout layout)
    {
        if(layout.Model!=Pad.Model || layout.Mode<0 || layout.Mode>(Pad.Spec.Main?6:5) || layout.Brightness is <0 or >4 ||
            layout.Speed is <0 or >2 || layout.Hsv is not {Length:3} || layout.Colors?.Length!=Pad.Spec.Keys ||
            layout.Colors.Any(c=>c!=null && (c.Length!=6 || !c.All(Uri.IsHexDigit))))
            throw new InvalidDataException("Işık dosyası geçersiz veya başka bir modele ait.");
        effects.Clear();phase=0;
        Pad.Mode=layout.Mode;Pad.Brightness=layout.Brightness;Pad.Speed=layout.Speed;
        Pad.SingleColor=layout.SingleColor;layout.Hsv.CopyTo(Pad.Hsv,0);
        for(int i=0;i<Pad.Spec.Keys;i++)
            if(!Local.LedLocked(i) && layout.Colors[i] is string color) Pad.Colors[i]=color.ToUpperInvariant();
    }
    private static string Blend(string[] stops,double at)
    {
        double x=Math.Clamp(at,0,1)*(stops.Length-1);
        int i=Math.Min((int)x,stops.Length-2);
        var a=Convert.FromHexString(stops[i]);var b=Convert.FromHexString(stops[i+1]);
        for(int j=0;j<3;j++) a[j]=(byte)Math.Round(a[j]+(b[j]-a[j])*(x-i));
        return Convert.ToHexString(a);
    }
    private void UseRamp(string[] stops)
    {
        var spec=Pad.Spec;
        var layout=LayoutFromPad();
        double width=spec.Columns-1+.55*(spec.Keys/spec.Columns-1);
        for(int i=0;i<spec.Keys;i++) {
            if(!Local.LedLocked(i)) layout.Colors[i]=Blend(stops,(i%spec.Columns+.55*(i/spec.Columns))/Math.Max(1,width));
        }
        UseLayout(layout with {Mode=5,Brightness=Pad.Brightness==0?4:Pad.Brightness});
        Edited();
    }
    private void LayoutFile(bool save)
    {
        FileDialog dialog=save?new SaveFileDialog{FileName=$"RGB-{Pad.Spec.Name}.json"}:new OpenFileDialog();
        dialog.Filter="Starlit Pad ışık düzeni|*.json";dialog.InitialDirectory=DraftFolder();
        if(dialog.ShowDialog(Owner)!=true) return;
        try {
            if(save) {
                string data=JsonSerializer.Serialize(LayoutFromPad(),new JsonSerializerOptions{WriteIndented=true});
                File.WriteAllText(dialog.FileName,data);
                if(File.ReadAllText(dialog.FileName)!=data) throw new IOException();
                status="Işık düzeni bilgisayara kaydedildi.";
            } else {
                if(new FileInfo(dialog.FileName).Length>8192) throw new InvalidDataException("Işık dosyası çok büyük.");
                var options=new JsonSerializerOptions{RespectRequiredConstructorParameters=true};
                UseLayout(JsonSerializer.Deserialize<LightLayout>(File.ReadAllText(dialog.FileName),options)
                    ??throw new InvalidDataException("Işık dosyası boş."));
                dirty=true;status="Işık ayarları taslağa alındı.";
            }
        } catch(InvalidDataException e) { status=e.Message; }
        catch(Exception) {status=save?"Işık düzeni kaydedilemedi.":"Işık dosyası okunamadı.";}
        Render();
    }
    private StackPanel PalettePanel()
    {
        var grid=new UniformGrid{Columns=2};
        foreach(var (name,stops) in Ramps) {
            var stripe=new UniformGrid{Rows=1,Height=24,Width=115};
            for(int i=0;i<7;i++) {
                var swatch=Box(null,"#"+Blend(stops,i/6.0),3);
                swatch.Margin=new(1);stripe.Children.Add(swatch);
            }
            var b=ActionButton(Stack(stripe,Space(6),Centered(name,13,Ink,true)),()=>UseRamp(stops));
            System.Windows.Automation.AutomationProperties.SetName(b,name);
            b.Margin=new(4);b.Height=76;b.Padding=new(1);
            grid.Children.Add(b);
        }
        return Stack(ActionButton("Efektlere dön",()=>{palettes=false;Render();},White,Blue),
            Space(19),Caption("Tuş renkleri"),Space(6),grid,Space(9),
            Hint("Bir palet seçtiğinde taslak Tuşa özel moduna geçer. Tuş atamaları korunur."),
            Rule(),Caption("Işık dosyası"),Space(9),
            EqualRow(ActionButton("Düzeni aç",()=>LayoutFile(false)),ActionButton("Düzeni kaydet",()=>LayoutFile(true))),
            Space(9),Hint("Yalnızca ışık ayarları ve tuş renkleri kaydedilir. Aynı modelin başka bir profilinde de açabilirsin."));
    }
}

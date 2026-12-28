using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private static Color PreviewTone(Profile pad,int index,int trigger,double time,string? color)
    {
        if(pad.Mode is 0 or 6 || pad.Brightness==0) return Colors.Black;
        double t=time*(pad.Speed switch {0=>.33,1=>.62,_=>1.0});
        int cols=pad.Spec.Columns;
        double x=index%cols,y=index/cols;
        double distance=Math.Sqrt(Math.Pow(x-trigger%cols,2)+Math.Pow(y-trigger/cols,2));
        double intensity=pad.Brightness/4.0;
        if(pad.Mode==2) intensity*=.1+.9*(1+Math.Cos(t*Math.PI))/2;
        if(pad.Mode==3) intensity*=Math.Clamp(1-Math.Abs(t*3-distance)/1.35,0,1);
        Color tone;
        if(pad.Mode==5 || pad.SingleColor==true) {
            var hex=pad.Mode==5?(trigger==index?color:null)??pad.Colors[index]:color??FromHsv(pad.Hsv);
            var rgb=Convert.FromHexString(hex);
            tone=Color.FromRgb(rgb[0],rgb[1],rgb[2]);
            if(pad.Mode==4) intensity*=.2+.8*(.5+.5*Math.Cos(t*4-1.2*x-.55*y));
        } else {
            double cycle=pad.Mode==4?t*.24-.095*x-.04*y:pad.Mode==1?0:t*.092;
            double h=(pad.Hsv[0]/255.0+cycle+2)%1;
            var rgb=Convert.FromHexString(FromHsv([(byte)(255*h),224,255]));
            tone=Color.FromRgb(rgb[0],rgb[1],rgb[2]);
        }
        return Color.FromRgb((byte)(tone.R*intensity),(byte)(tone.G*intensity),(byte)(tone.B*intensity));
    }
    private void UpdatePreview()
    {
        if(tab!=2 || current==null) return;
        var stripes=ShowStripes;
        var preset=stripes?StripePreset:null;
        foreach(var (i,(led,halo)) in leds) {
            var tone=stripes?StripeTone(i,preset):PreviewTone(Pad,i,selected,phase,brushColor);
            var brush=new SolidColorBrush(tone);
            led.Background=brush;
            led.Opacity=1;
            halo.BorderBrush=brush;
            halo.Opacity=.85;
            if(halo.Effect is System.Windows.Media.Effects.DropShadowEffect shadow)
                shadow.Color=tone;
        }
    }
    private void ConfigurePreview()
    {
        animation.Stop();
        if(tab!=2) stripePreview=false;
        leds.Clear();
        brushColor=null;hexBox=null;
        colorPending=false;refreshLights=null;
    }
    private void ResumePreview()
    {
        if(tab!=2 || current==null) return;
        UpdatePreview();
        if(IsLoaded && !paused && !ShowStripes && Pad.Mode is 2 or 3 or 4) animation.Start();
    }
    private UIElement PreviewBar()
    {
        if(ShowStripes) {
            var note=Centered("Efekt 06   ·   Sabit görünüm   ·   "+(Pad.Mode==6?"Deneysel önayar":"Önizleme"),12.5,Muted);
            note.Margin=new(2,6,2,14);return note;
        }
        var caption=Text(Pad.Mode switch {
            3=>"Yayılmayı denemek için bir tuşa tıkla.",
            5 when paintInk!=null=>"Fırça açık   ·   Sol tıkla boya, sağ tıkla rengi al.",
            5 when palettes=>"Renk düzenini pad üzerinde önizliyorsun.",
            5=>"Sağ tıkla rengi al. Sol tıkla tuş seç.",
            _=>"Ekran önizlemesi · Cihaz değişmez."
        },12,Muted);
        var box=Row(caption);
        box.HorizontalAlignment=HorizontalAlignment.Center;
        if(Pad.Mode is 2 or 3 or 4) {
            var toggle=ActionButton("",null);
            toggle.Padding=new(9,4,9,4);toggle.FontSize=12;
            void Label()=>toggle.Content=paused?"Oynat":"Duraklat";
            Label();
            toggle.Click+=(_,_)=>{
                paused=!paused;
                if(paused) animation.Stop();
                else {if(Pad.Mode==3) phase=0; ResumePreview();}
                Label();
            };
            box.Children.Add(Space(9));box.Children.Add(toggle);
        }
        box.Margin=new(2,6,2,14);
        return box;
    }
}

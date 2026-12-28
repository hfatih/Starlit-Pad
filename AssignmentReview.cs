using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    // Tek işlem boyunca düzenleyici meşgul. Hata durumunda da salt okumaya dön.
    private static PadImage WriteConfirmed(bool oneShot,Func<PadImage> write)
    {
        if(oneShot) Device.EnableWrites();
        try {Device.RequireWrites();return write();}
        finally {if(oneShot) Device.LockWrites();}
    }

    private bool ConfirmAssignment(int id,Binding before,Binding after,bool reverse,bool oneShot)
    {
        var dialog=new Window {
            Owner=Owner,Title=reverse?"Atamayı geri yükle":"Atamayı incele",Icon=Logo(),
            Background=Paint(Panel),FontFamily=Body,ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,
            SizeToContent=SizeToContent.WidthAndHeight,MaxHeight=SystemParameters.WorkArea.Height
        };
        var cancel=ActionButton("Vazgeç",()=>dialog.DialogResult=false);
        cancel.IsCancel=true;
        dialog.Content=Scroll(AssignmentPreview(id,before,after,reverse,oneShot,cancel,()=>dialog.DialogResult=true));
        dialog.ContentRendered+=(_,_)=>cancel.Focus();
        return dialog.ShowDialog()==true;
    }

    private Border AssignmentPreview(int id,Binding before,Binding after,bool reverse,bool oneShot,Button cancel,Action accept)
    {
        var header=ArrangeParts(Text($"P{Pad.Active+1} / {Pad.Count}",14,Muted,true,true),Dock.Right,
            Text(Pad.Spec.Name,14,Muted,true));
        var content=Stack(header,Space(8),Text(Position(id),24,Ink,true),Rule(),
            Caption("Cihazda"),Space(4),Text(before.Label,17,Ink,true),Space(16),
            Caption(reverse?"Geri yüklenecek":"Yeni atama"),Space(4),Text(after.Label,19,Blue,true),Space(12));
        void Warn(string text)=>content.Children.Add(Stack(Notice(text),Space(9)));
        if(id>=16) {
            string motion=((DialIndex(id)-16)%3) switch {
                1=>"Saat yönünün tersine çevirme",2=>"Saat yönünde çevirme",_=>"Düğmeye basma"};
            Warn($"{motion}   ·   USB #{id}\nDüğme yazımı deneysel. Hedefi kontrol et.");
        }
        if(after is {Type:32,A:1,B:75 or 78}) Warn("Bu kısayolu öndeki uygulama alır. Starlit Pad açık ve öndeyken yerel profil değişir.");
        if(after.Type==64) Warn("Bu atama bilgisayarı kapatabilir veya uykuya alabilir.");
        if(after.Type==96 && after.C>0) Warn("Makro, durdurma koşulu gerçekleşene kadar tekrarlanır.");
        if(after.Type==31) Warn($"V101 pad komutu 1F {after.A:X2} 00 00. Fiziksel etkisi doğrulanmadı.");
        content.Children.Add(Stack(
            Hint("Önce etkin profil yedeklenir. Diğer atamalar, makro adımları ve ışıklar değişmez. İşlem bitene kadar USB’yi çıkarma."),
            Space(10),Text(oneShot?"Tek seferlik izin   ·   Sonra salt okumaya dönülür.":"Bu bağlantıda yazma izni açık.",13,Blue,true),
            Rule(),ArrangeParts(Row(cancel,Space(9)),Dock.Left,
                Primary(reverse?"Yalnız bu atamayı geri yükle":"Yalnız bu atamayı yaz",accept))));
        var box=Box(content,Panel,0,24);box.Width=444;
        return box;
    }
}

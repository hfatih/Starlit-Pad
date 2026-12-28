using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using static StarlitPad.Ui;

namespace StarlitPad;

// Yalnız odaklanmış kayıt alanının WPF olayları alınır. Sistem kancası veya arka plan dinleyicisi yok.
internal sealed class StepRecorder(int room,int? fixedDelay)
{
    private long previous;
    private readonly HashSet<(byte,byte)> held=[];
    internal List<Step> Steps {get;}=[];
    internal bool Complete=>Steps.Count>0 && held.Count==0;
    internal bool Append(byte type,byte code,bool down,long time)
    {
        if(Steps.Count>=room || type is <2 or >4 || code==0) return false;
        if(type!=4) {
            if(down && Steps.Count+held.Count+2>room) return false;
            if(!(down?held.Add((type,code)):held.Remove((type,code)))) return false;
        } else if(Steps.Count+held.Count>=room) return false;
        if(Steps.Count>0)
            Steps[^1]=Steps[^1] with {Delay=fixedDelay??(int)Math.Clamp(time-previous,0,65535)};
        Steps.Add(new Step(type,down,code,0));
        previous=time;
        return true;
    }
    internal static byte KeyCode(Key key)
    {
        if(key>=Key.A && key<=Key.Z) return (byte)(4+(int)key-(int)Key.A);
        if(key>=Key.D1 && key<=Key.D9) return (byte)(30+(int)key-(int)Key.D1);
        if(key>=Key.F1 && key<=Key.F12) return (byte)(58+(int)key-(int)Key.F1);
        if(key>=Key.NumPad1 && key<=Key.NumPad9) return (byte)(89+(int)key-(int)Key.NumPad1);
        return key switch {
            Key.D0=>39, Key.Return=>40, Key.Escape=>41, Key.Back=>42, Key.Tab=>43, Key.Space=>44,
            Key.OemMinus=>45,Key.OemPlus=>46,Key.OemOpenBrackets=>47,Key.OemCloseBrackets=>48,
            Key.OemPipe=>49,Key.OemSemicolon=>51,Key.OemQuotes=>52,Key.OemTilde=>53,Key.OemComma=>54,
            Key.OemPeriod=>55,Key.OemQuestion=>56,Key.CapsLock=>57,Key.PrintScreen=>70,Key.Scroll=>71,
            Key.Pause=>72,Key.Insert=>73,Key.Home=>74,Key.PageUp=>75,Key.Delete=>76,Key.End=>77,
            Key.PageDown=>78,Key.Right=>79,Key.Left=>80,Key.Down=>81,Key.Up=>82,Key.NumLock=>83,
            Key.Divide=>84,Key.Multiply=>85,Key.Subtract=>86,Key.Add=>87,Key.NumPad0=>98,Key.Decimal=>99,
            Key.Oem102=>100,Key.Apps=>101,Key.LeftCtrl=>224,Key.LeftShift=>225,Key.LeftAlt=>226,
            Key.LWin=>227,Key.RightCtrl=>228,Key.RightShift=>229,Key.RightAlt=>230,Key.RWin=>231,_=>0
        };
    }
}

internal partial class Editor
{
    private void RecordSteps()
    {
        if(busy || Local.Reserved(macro) || Pad.Steps-Pad.Macros[macro].Count>=1008) return;
        var dialog=new Window {Owner=Owner,Title=$"M{macro} · Makro kaydı",Width=534,Height=475,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=Paint(Panel),Foreground=Paint(Ink),FontFamily=Body,Icon=Logo(),ShowInTaskbar=false};
        Theme(dialog);
        var mode=Pick(["Adımlara ekle","Yuvadaki adımları değiştir"],Pad.Steps>=1008?1:0);
        var timing=Pick(["Gerçek zaman","Sabit aralık"],0);
        var delay=new TextBox{Text="80",Width=65,Padding=new(7),MaxLength=5,IsEnabled=false};
        timing.SelectionChanged+=(_,_)=>delay.IsEnabled=timing.SelectedIndex==1;
        var hint=Text("Kaydı başlatıp bu alanda kısayolunu gir.",14,Muted,true);
        hint.TextAlignment=TextAlignment.Center;
        var target=Box(hint,Paper,10,10);
        target.Height=105;target.Focusable=true;target.BorderBrush=Paint(Line);target.BorderThickness=new(1);
        var stats=Text("Kayıt bekleniyor",13,Muted);
        var start=ActionButton("Kaydı başlat",null);
        var cancel=ActionButton("İptal",()=>dialog.DialogResult=false);
        var accept=Primary("Taslağa ekle",()=>dialog.DialogResult=true);
        accept.IsEnabled=false;
        var timer=new Stopwatch();
        StepRecorder? recording=null;
        mode.SelectionChanged+=(_,_)=>{accept.IsEnabled=false;recording=null;stats.Text="Yeni kayıt bekleniyor";};
        void Stop() {
            if(!timer.IsRunning) return;
            timer.Stop();target.BorderBrush=Paint(Line);
            start.Content="Yeniden kaydet";mode.IsEnabled=timing.IsEnabled=true;delay.IsEnabled=timing.SelectedIndex==1;
            accept.IsEnabled=recording?.Complete==true;
            hint.Text=accept.IsEnabled?"Kayıt durdu. Adımlar taslağa eklenebilir.":
                "Kayıt boş veya bir tuş basılı kaldı. Yeniden kaydet.";
        }
        start.Click+=(_,_)=>{
            if(timer.IsRunning){Stop();return;}
            if(timing.SelectedIndex==1 && !ushort.TryParse(delay.Text,out _)) {stats.Text="0–65.535 ms arasında bir değer gir.";return;}
            recording=new StepRecorder(1008-Pad.Steps+(mode.SelectedIndex==1?Pad.Macros[macro].Count:0),timing.SelectedIndex==1?ushort.Parse(delay.Text):null);
            mode.IsEnabled=timing.IsEnabled=delay.IsEnabled=accept.IsEnabled=false;
            hint.Text="Kayıt açık · Burada tuşa bas veya fareyi kullan.";
            target.BorderBrush=Paint(Blue);start.Content="Kaydı durdur";
            stats.Text="0 adım";target.Focus();
            if(target.IsKeyboardFocused) timer.Restart();
            else {timer.Restart();Stop();}
        };
        void Record(byte type,byte code,bool down) {
            if(!timer.IsRunning || !target.IsKeyboardFocused || recording==null) return;
            if(!recording.Append(type,code,down,timer.ElapsedMilliseconds)) {
                stats.Text="Bu adım desteklenmiyor veya alan yetersiz.";return;
            }
            var steps=recording.Steps;
            hint.Text=string.Join("   ",steps.TakeLast(5).Select(s=>s.Label+(s.Type==4?"":s.Down?" ↓":" ↑")));
            stats.Text=$"{steps.Count} adım   ·   {steps.Sum(s=>s.Delay):N0} ms";
        }
        void KeyEvent(object sender,KeyEventArgs e) {
            if(!timer.IsRunning) return;
            e.Handled=true;
            if(!e.IsRepeat) Record(2,StepRecorder.KeyCode(e.Key==Key.System?e.SystemKey:e.Key),e.IsDown);
        }
        void Pointer(object sender,MouseButtonEventArgs e) {
            if(!timer.IsRunning) return;
            byte code=e.ChangedButton switch {MouseButton.Left=>1,MouseButton.Middle=>4,MouseButton.Right=>2,
                MouseButton.XButton1=>16,MouseButton.XButton2=>8,_=>0};
            e.Handled=true;
            Record(3,code,e.ButtonState==MouseButtonState.Pressed);
        }
        target.PreviewKeyDown+=KeyEvent;target.PreviewKeyUp+=KeyEvent;
        target.PreviewMouseDown+=Pointer;target.PreviewMouseUp+=Pointer;
        target.PreviewMouseWheel+=(_,e)=>{Record(4,e.Delta>0?(byte)255:(byte)1,false);e.Handled=true;};
        // Durdur düğmesine basarken normal odak geçişi yeni kayıt başlatmasın.
        start.Focusable=false;
        target.LostKeyboardFocus+=(_,_)=>Stop();
        dialog.Deactivated+=(_,_)=>Stop();
        dialog.Content=new Border{Padding=new(24),Child=Stack(Title($"M{macro} için kayıt"),Space(7),
            Hint("Yalnızca bu alandaki girişler kaydedilir. Pencere odağı kaybederse kayıt durur."),
            Space(10),mode,Space(10),Row(timing,Space(),delay,Space(5),Hint("ms")),Space(12),target,Space(8),stats,Space(13),
            EqualRow(start,cancel,accept))};
        if(dialog.ShowDialog()!=true || recording?.Complete!=true || Local.Reserved(macro)) return;
        if(mode.SelectedIndex==1 && Pad.Macros[macro].Count>0) {
            if(MessageBox.Show(Owner!,"Yuvadaki mevcut adımlar yeni kayıtla değiştirilsin mi?","Kayıt",
                MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            Pad.Macros[macro].Clear();
        }
        Pad.Macros[macro].AddRange(recording.Steps);
        Edited();
    }
}

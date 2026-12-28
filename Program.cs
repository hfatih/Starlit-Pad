using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.IO;

namespace StarlitPad;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app=new Application();
        try { LocalSettings.Initialize(); }
        catch {
            if(args.Length==0) MessageBox.Show("Yerel ayarlar okunamadı. Yazma güvenliği için uygulama kapatıldı.","Starlit Pad");
            return 2;
        }
        if(args.Length==1 && args[0]=="--pad-test") {
            void Status(string text) {
                try {File.WriteAllText("pad-test.txt",text);}
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {}
            }
            try {
                var image=Device.ReadStable();
                Status("Test penceresine tıkla.");
                return app.Run(new PadTest(image,Status));
            } catch(Exception e) {Status(e.Message);return 1;}
        }
        if(args.Length==1 && args[0]=="--backup-active") {
            try {
                var image=Device.ReadStable();
                LocalSettings.Current.CheckDraft(image.Profile,null);
                SingleKey.Backup(image,Directory.GetCurrentDirectory());
                return 0;
            } catch(Exception e) {File.WriteAllText("backup-error.txt",e.Message);return 1;}
        }
        if(args.Length==1 && args[0]=="--check-offline") {
            RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
            try { Editor.CheckOffline(); return 0; }
            catch(Exception e) { File.WriteAllText("offline-check.txt",e.ToString()); return 1; }
        }
        if(args.Length==1 && args[0]=="--check-models") {
            try {ModelChecks.Run(); return 0;}
            catch(Exception e){File.WriteAllText("model-error.txt",e.ToString());return 1;}
        }
        if(args.Length==1 && args[0]=="--usb-info") {
            try {File.WriteAllText("usb.json",UsbTree.Scan("0819:D18A").Format());return 0;}
            catch(Exception ex){File.WriteAllText("usb-error.txt",ex.ToString());return 1;}
        }
        if(args.Length==1 && args[0]=="--check")
        {
            RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
            try { Editor.Check(); return 0; }
            catch(Exception e) { File.WriteAllText("check.txt",e.ToString()); return 1; }
        }
        var editor=new Editor();
        var window=new Window{Content=editor, Title=$"Starlit Pad   ·   {Version}", Width=1320, Height=864,
            MinWidth=960,MinHeight=560,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            MaxHeight=SystemParameters.WorkArea.Height, MaxWidth=SystemParameters.WorkArea.Width,
            UseLayoutRounding=true,SnapsToDevicePixels=true};
        window.PreviewKeyDown+=editor.ProfileShortcut;
        window.Icon=Editor.Logo();
        window.Background=Ui.Paint(Ui.Paper);
        System.Windows.Shell.WindowChrome.SetWindowChrome(window,new System.Windows.Shell.WindowChrome{
            CaptionHeight=57,ResizeBorderThickness=new Thickness(5),CornerRadius=new CornerRadius(0),
            GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        window.SourceInitialized+=(_,_)=>editor.WatchUsb(window);
        window.Loaded+=async (_,_)=>await editor.DetectUsb(true);
        window.Closing+=(_,e)=>e.Cancel=!editor.CanClose();
        return app.Run(window);
    }
    internal static string Version=>typeof(Program).Assembly.GetName().Version!.ToString(3);
}

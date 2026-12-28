using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;

namespace StarlitPad;

internal static class ProfileSwitch
{
    internal static byte[] Packet(int profile)
    {
        if(profile is <0 or >=6) throw new InvalidDataException("Profil numarası geçersiz.");
        var frame=new byte[65];
        frame[1]=6;frame[2]=251;frame[3]=(byte)profile;
        return frame;
    }
    private static bool Compatible(PadImage image,int profile,LocalSettings rules)
    {
        return image.Profile.Count==6 && image.Profile.Active==profile && image.Raw[^2]==1 &&
            rules.ReservedMacros.All(m=>image.Profile.Macros[m].Count==0) &&
            Catalog.Visible.All(i=> {
                var key=image.Profile.Keys[i];
                bool reserved=key.Type==96 && rules.Reserved(key.A);
                if(!rules.Locked(i)) return !reserved;
                return key.Type==0 || key is {Type:32,A:0,B:0} || reserved;
            });
    }
    internal static PadImage Change(PadImage before,int profile,Func<PadImage> read,Action<byte[]> send)
    {
        if(!before.Profile.Spec.Main || profile<0 || profile>=before.Profile.Count || profile==before.Profile.Active ||
            before.Profile.Count!=6 || before.Raw[^2]!=1 || !before.Same(read()))
            throw new InvalidDataException("Etkin profil değişti veya seçilemedi. Cihazı yeniden oku.");
        try {
            send(Packet(profile));
            var current=read();
            if(!Compatible(current,profile,LocalSettings.Current) || !Compatible(current,profile,LocalSettings.Read()))
                throw new InvalidDataException("Hedef profil doğrulanamadı veya yerel kilitlerle uyumsuz.");
            if(!current.Same(read())) throw new IOException("Hedef profilin iki okuması farklı.");
            return current with {Presets=before.Presets};
        } catch(Exception error) {
            try {
                var current=read();
                if(current.Profile.Active==profile && current.Raw.AsSpan(4282,6).SequenceEqual(before.Raw.AsSpan(4282,6)))
                    send(Packet(before.Profile.Active));
                if(!before.Same(read())) throw new IOException();
            } catch {
                throw new IOException("Profil durumu doğrulanamadı. Cihazı yeniden oku.",error);
            }
            throw new IOException("Önceki profil doğrulandı. "+error.Message,error);
        }
    }
    internal static PadImage Apply(PadImage expected,int target,string directory)
    {
        Device.RequireWrites();
        using var mutex=new Mutex(false,@"Local\StarlitPad-0819-D18A");
        try { if(!mutex.WaitOne(0)) throw new IOException("Bir USB işlemi sürüyor."); }
        catch(AbandonedMutexException) {mutex.ReleaseMutex();throw new IOException("Önce cihazı yeniden oku.");}
        try {
            if(Process.GetProcessesByName("SDTech Options").Length!=0)
                throw new IOException("Önce SDTech Options’ı kapat.");
            using var usb=Device.Open();
            if(!expected.Same(Device.Capture(usb))) throw new IOException("Ayarlar değişti. Cihazı yeniden oku.");
            SingleKey.Backup(expected,directory);
            var image=Change(expected,target,()=>Device.Capture(usb),frame=>{
                usb.Write(frame,0,frame.Length);
                byte[] reply=new byte[65];
                if(usb.Read(reply,0,65)!=65 || reply[0]!=0 || reply[1]!=170)
                    throw new IOException("Profil yanıtı tanınamadı.");
                Thread.Sleep(200);
            });
            return image with {Presets=Device.ReadPresets(usb)};
        }
        finally{mutex.ReleaseMutex();}
    }
}
internal partial class Editor
{
    private async Task Activate(int target)
    {
        if(!Device.Writable || busy || live==null || target==live.Profile.Active || !ConfirmDiscard()) return;
        var expected=live;
        var text=$"Profil {expected.Profile.Active+1} → Profil {target+1}\n\n"+
            "Etkin profil yedeklenir. Hedef profil seçilince tüm atamalar, renkler ve makrolar yeniden okunur. "+
            "Tuşlar farklı çalışabilir. Doğrulama bitene kadar pad’e dokunma.\n\nDeneysel profil geçişi başlatılsın mı?";
        if(MessageBox.Show(Owner!,text,"Cihaz profilini değiştir",MessageBoxButton.YesNo,
            MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        busy=true;status="Profil okunuyor…";Render();
        try {
            var image=await Task.Run(()=>ProfileSwitch.Apply(expected,target,BackupDirectory));
            LoadDevice(image);
            tab=3;status=$"Profil {target+1} doğrulandı. Salt okuma açık.";
        } catch(Exception e) {
            DetachPad();status=e.Message;
        }
        finally {busy=false;Render();}
    }
}

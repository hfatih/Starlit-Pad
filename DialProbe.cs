using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using HidSharp;
using Microsoft.Win32.SafeHandles;

namespace StarlitPad;

// Yalnız gösterim. Profildeki dizilere ve gönderilen ham tuş adreslerine dokunmaz.
internal sealed record DialChoice(bool Reversed,bool Measured)
{
    private static string SettingsPath=>Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"StarlitPad","0819-D18A.dials.json");

    internal static DialChoice?[] Load()
    {
        try {
            var file=new FileInfo(SettingsPath);
            if(file.Exists && file.Length<=1024 &&
                JsonSerializer.Deserialize<DialChoice?[]>(File.ReadAllText(file.FullName)) is {Length:3} choices)
                return choices;
        }
        catch(Exception ex) when(ex is JsonException or IOException or UnauthorizedAccessException) { }
        return new DialChoice?[3];
    }
    internal static void Save(DialChoice?[] choices)
    {
        var path=SettingsPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllText(temp,JsonSerializer.Serialize(choices));
            File.Move(temp,path,true);
        } finally {if(File.Exists(temp)) File.Delete(temp);}
    }
    // K12HUBN3 V101 fiziksel sırası bas, sağ, sol. Eski tercihler ham adreslere göredir.
    internal static bool Swap(DialChoice? choice)=>choice?.Reversed??true;
    internal static int Map(int id,DialChoice?[] choices)
    {
        if(id is <16 or >24 || !Swap(choices[(id-16)/3])) return id;
        return ((id-16)%3) switch {1=>id+1,2=>id-1,_=>id};
    }
}

// Ölçüm yalnız kullanıcının seçtiği düğmenin iki ayrı medya komutunu kabul eder.
internal static class DialProbe
{
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    private static extern SafeFileHandle CreateFileW(string path,uint access,uint share,
        IntPtr security,uint mode,uint flags,IntPtr template);

    private static HidDevice MediaDevice()
    {
        var devices=DeviceList.Local.GetHidDevices(0x0819,0xD18A)
            .Where(d=>d.DevicePath.Contains("&mi_00&col03#",StringComparison.OrdinalIgnoreCase)).ToArray();
        if(devices.Length!=1) throw new InvalidDataException("Tek bir K12HUBN3 medya bağlantısı gerekiyor.");
        var pad=devices[0];
        var items=pad.GetReportDescriptor().DeviceItems.ToArray();
        if(pad.GetManufacturer()!="SDINNOVATION" || pad.GetProductName()!="SDStdKeyboard" ||
            pad.GetMaxInputReportLength()!=3 || items.Length!=1 ||
            !items[0].Usages.GetAllValues().SequenceEqual(new uint[]{0x000C0001}) ||
            items[0].InputReports.ToArray() is not [{ReportID:3,Length:3}])
            throw new InvalidDataException("Medya raporu bu modelle eşleşmedi.");
        return pad;
    }
    internal static FileStream OpenRead()
    {
        // GENERIC_READ + OPEN_EXISTING + FILE_FLAG_OVERLAPPED. Yazma yetkisi istenmez.
        var handle=CreateFileW(MediaDevice().DevicePath,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        try {
            if(handle.IsInvalid) throw new IOException("Medya bağlantısı açılamadı.");
            return new FileStream(handle,FileAccess.Read,3,true);
        }
        catch {handle.Dispose();throw;}
    }
    private static bool UniqueMedia(Profile profile,int index)
    {
        var key=profile.Keys[index];
        return key.Type==48 && SingleKey.Supported(key) && (key.A!=0 || key.B!=0) &&
            profile.Spec.Targets.Count(id=>profile.Keys[id] is {Type:48} other && other.A==key.A && other.B==key.B)==1;
    }
    internal static bool CanPress(Profile profile,int start)=>
        profile.Spec.Main && start is 16 or 19 or 22 && UniqueMedia(profile,start);
    internal static bool Eligible(Profile profile,int start)
    {
        if(!profile.Spec.Main || start is not (16 or 19 or 22)) return false;
        return UniqueMedia(profile,start+1) && UniqueMedia(profile,start+2);
    }
    internal static int Decode(Profile profile,int start,ReadOnlySpan<byte> packet)
    {
        if(packet.Length!=3 || packet[0]!=3 || !Eligible(profile,start))
            throw new InvalidDataException("Geçersiz medya raporu veya eşleşmeyen profil.");
        if(packet[1]==0 && packet[2]==0) return 0;
        var value=new Binding(48,packet[1],packet[2],0);
        if(profile.Keys[start+1]==value) return start+1;
        if(profile.Keys[start+2]==value) return start+2;
        throw new InvalidDataException("Başka bir hareket algılandı. Seçtiğin düğmeyle tekrar dene.");
    }
    internal static DialChoice Resolve(int start,int right,int left)
    {
        if(start is not (16 or 19 or 22) || right==left ||
            Math.Min(right,left)!=start+1 || Math.Max(right,left)!=start+2)
            throw new InvalidDataException("İki ayrı yön algılanmadı. Sağa ve sola birer tık çevir.");
        return new(right==start+1,true);
    }
    internal static async Task CheckProfile(PadImage expected,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(Device.Writable || !expected.Same(await Task.Run(Device.ReadImage,token)) || Device.Writable)
            throw new InvalidDataException("Cihaz ayarları değişmiş. Önce yeniden oku.");
        LocalSettings.Read().CheckDraft(expected.Profile,null);
        token.ThrowIfCancellationRequested();
    }
    internal static async Task<int> Measure(PadImage expected,int start,Action ready,CancellationToken token)
    {
        if(!Eligible(expected.Profile,start)) throw new InvalidDataException("İki farklı medya ataması gerekiyor.");
        await CheckProfile(expected,token);
        int id=0;
        using(var input=OpenRead()) {
            token.ThrowIfCancellationRequested();
            ready();
            byte[] bytes=new byte[3];
            while(id==0) {
                int count=await input.ReadAsync(bytes.AsMemory(),token);
                id=Decode(expected.Profile,start,bytes.AsSpan(0,count));
            }
        }
        await CheckProfile(expected,token);
        return id;
    }
}

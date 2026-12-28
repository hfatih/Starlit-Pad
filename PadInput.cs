using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace StarlitPad;

// Sadece etkin test penceresinin WM_INPUT iletileri. Aygıt kimliğini doğrulamadan
// klavye verisi istenmez. Metin, sanal tuş ve diğer klavyelerin girişi kullanılmaz.
internal sealed class PadInput : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Registration { public ushort Page,Usage; public uint Flags; public IntPtr Window; }
    [DllImport("user32.dll")]
    private static extern bool RegisterRawInputDevices(Registration[] devices,uint count,uint size);
    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr handle,uint command,[Out] byte[] data,ref uint size,uint header);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfoW(IntPtr handle,uint command,StringBuilder text,ref uint size);
    private readonly HwndSource source;
    private readonly Action<int> hit;
    private readonly Dictionary<int,int> keys;
    private readonly HashSet<int> held=[];
    private static bool Register(IntPtr target)=>RegisterRawInputDevices(
        [new(){Page=1,Usage=6,Flags=target==IntPtr.Zero?1u:0u,Window=target}],1,(uint)Marshal.SizeOf<Registration>());
    internal PadInput(HwndSource window,Dictionary<int,int> keys,Action<int> hit)
    {
        this.keys=keys;this.hit=hit;source=window;
        if(!Register(source.Handle)) throw new InvalidOperationException("Ön plan testi başlatılamadı.");
        source.AddHook(OnInput);
    }
    internal static bool IsPad(string path)=>path.StartsWith(
        @"\\?\HID#VID_0819&PID_D18A&MI_01#",StringComparison.OrdinalIgnoreCase);
    private IntPtr OnInput(IntPtr window,int msg,IntPtr param,IntPtr data,ref bool handled)
    {
        if(msg!=0xff || param!=IntPtr.Zero) return IntPtr.Zero;
        uint header=(uint)(8+IntPtr.Size*2),length=header;
        var packet=new byte[header+16];
        if(GetRawInputData(data,0x10000005,packet,ref length,header)!=header ||
            BitConverter.ToUInt32(packet)!=1) return IntPtr.Zero;
        IntPtr device=IntPtr.Size==8?(IntPtr)BitConverter.ToInt64(packet,8):(IntPtr)BitConverter.ToInt32(packet,8);
        uint size=512;
        var path=new StringBuilder((int)size);
        if(GetRawInputDeviceInfoW(device,0x20000007,path,ref size)==uint.MaxValue || !IsPad(path.ToString()))
            return IntPtr.Zero;
        length=(uint)packet.Length;
        if(GetRawInputData(data,0x10000003,packet,ref length,header)!=packet.Length) return IntPtr.Zero;
        int scan=BitConverter.ToUInt16(packet,(int)header);
        int flags=BitConverter.ToUInt16(packet,(int)header+2);
        if((flags&6)==0 && keys.TryGetValue(scan,out int id)) {
            if((flags&1)!=0) held.Remove(id);
            else if(held.Add(id)) hit(id);
        }
        return IntPtr.Zero;
    }
    public void Dispose()
    {
        source.RemoveHook(OnInput);
        Register(IntPtr.Zero);
        held.Clear();
    }

    // Num Lock açıkken ve kapalıyken fiziksel tarama kodları aynıdır.
    internal static Dictionary<int,int> KeyMap(Profile profile)
    {
        if(!profile.Spec.Main) throw new InvalidOperationException("Test yalnız K12HUBN3 için.");
        int[] num=[0x4a,0x4e,0,0x4f,0x50,0x51,0x4b,0x4c,0x4d,0x47,0x48,0x49,0x52,0x53];
        var map=new Dictionary<int,int>();
        foreach(int i in Enumerable.Range(0,12).Where(i=>!LocalSettings.Current.Locked(i))) {
            var key=profile.Keys[i];
            if(key is not {Type:32,A:0,B:>=86 and <=99,C:0} || num[key.B-86]==0 || !map.TryAdd(num[key.B-86],i))
                throw new InvalidOperationException("Test için açık tuşlarda farklı sayısal atamalar gerekiyor.");
        }
        return map;
    }
}

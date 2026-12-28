using Microsoft.Win32;
using System.Text;
using System.Text.RegularExpressions;

namespace StarlitPad;

internal static partial class UsbTree
{
    // Device interface and HID usage metadata only. No input events, keys or serial numbers.
    private static (string[] Functions,string[] Usage) Classify(uint node,string id)
    {
        var roles=new HashSet<string>();
        var usages=new HashSet<string>();
        void Part(uint n,int depth)
        {
            string service=StringAt(n,6).ToLowerInvariant();
            var kind=service switch {
                "kbdhid"=>"Klavye","mouhid"=>"Fare","usbstor" or "uaspstor"=>"Depolama",
                "usbaudio" or "usbaudio2"=>"Ses","usbvideo"=>"Kamera","bthusb"=>"Bluetooth",
                "usbprint"=>"Yazıcı","winusb"=>"WinUSB","usbser"=>"Seri bağlantı",
                "usbccgp" or "hidusb"=>"",
                _ when service.StartsWith("xusb") || service=="xboxgip"=>"Oyun kolu",
                _ when service.StartsWith("usbhub")=>"USB hub",_=>""
            };
            if(kind=="") {
                string compatible=Encoding.Unicode.GetString(Value(n,Basic,4));
                var cls=Regex.Match(compatible,@"USB\\Class_([0-9a-f]{2})",RegexOptions.IgnoreCase).Groups[1].Value.ToUpperInvariant();
                kind=cls switch {
                    "01"=>"Ses","02" or "0A"=>"İletişim","06"=>"Görüntü","07"=>"Yazıcı",
                    "08"=>"Depolama","09"=>"USB hub","0B"=>"Akıllı kart","0E"=>"Kamera",
                    "11"=>"Ses / görüntü","E0"=>"Kablosuz bağlantı",_=>""
                };
            }
            if(kind!="") roles.Add(kind);
            string ids=Encoding.Unicode.GetString(Value(n,Basic,3)).ToUpperInvariant();
            foreach(Match m in Regex.Matches(ids,@"UP:([A-F0-9]{4})_U:([A-F0-9]{4})")) {
                string code=m.Groups[1].Value+":"+m.Groups[2].Value;
                usages.Add(code);
                var category=code switch {
                    "0001:0002"=>"Fare","0001:0004" or "0001:0005"=>"Oyun kolu",
                    "0001:0006"=>"Klavye","0001:0080"=>"Sistem","000C:0001"=>"Medya",
                    _ when code.StartsWith("000D:")=>"Kalem / dokunmatik",_=>""
                };
                if(category!="") roles.Add(category);
            }
            if(depth>=3 || kind=="USB hub") return;
            foreach(uint child in Children(n))
                if(Hardware(Name(child))=="") Part(child,depth+1);
        }
        Part(node,0);
        if(id=="1A34:F517" && usages.Contains("FF00:0001")) roles.Add("Oyun kolu alıcısı");
        if(id=="14CD:1212") roles.Add("Kart okuyucu");
        if(PadModel.All.Any(m=>m.Id==id)) roles.Add("Makro pad");
        if(id=="045E:028E" && roles.Contains("Oyun kolu")) roles.Add("XInput");
        if(roles.Count==0 && usages.Count>0) roles.Add("HID");
        return (roles.Order().ToArray(),usages.Order().ToArray());
    }

    internal static string? ReceiverCandidate(UsbBranch device)
    {
        if(device.Id!="1A34:F517" || device.Usage?.Contains("FF00:0001")!=true) return null;
        try {
            using var key=Registry.CurrentUser.OpenSubKey(
                @"System\CurrentControlSet\Control\MediaProperties\PrivateProperties\Joystick\OEM\VID_0079&PID_181C");
            if(key?.GetValue("OEMName") is string name && name.Length is >0 and <56 && !name.Any(char.IsControl))
                return name.Trim();
        } catch(Exception e) when(e is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException) {}
        return null;
    }

    // Computer-wide overview uses the Windows PnP tree. Do not open unrelated device interfaces.
    private static readonly List<string> computerRoots=[];
    internal static UsbReport Computer()
    {
        var items=new List<UsbBranch>();
        var roots=computerRoots;
        foreach(string id in Present().Order()) {
            string key=Hardware(id);
            if(key=="" || CM_Locate_DevNodeW(out uint node,id,0)!=0) continue;
            string path=StringAt(node,37);
            var root=path.Split("#USB(")[0];
            int controller;
            lock(roots) {
                if(!roots.Contains(root)) roots.Add(root);
                controller=roots.IndexOf(root)+1;
            }
            var ports=Regex.Matches(path,@"#USB\((\d+)\)").Select(m=>m.Groups[1].Value);
            string number=controller+"."+string.Join(".",ports);
            if(number.EndsWith('.')) number="P"+(items.Count+1);
            var info=Classify(node,key);
            items.Add(new(number,key,Product(node),StringAt(node,6),StringAt(node,3,Driver),Revision(node),
                "","",null,[],Functions:info.Functions,Usage:info.Usage));
        }
        return new(DateTime.Now,"PC","Windows   ·   "+items.Count+" USB aygıtı",
            items.OrderBy(x=>x.Port).ToArray(),[]);
    }
}

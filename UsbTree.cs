using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;

namespace StarlitPad;

internal sealed record UsbBranch(string Port,string Id,string Product,string Service,string Driver,string Revision,
    string Usb,string Rate,int? MaxMilliamp,string[] Details,int? PortCount=null,string? State=null,string? ConfigurationSha256=null,string? Media=null,string[]? Functions=null,string[]? Usage=null);
internal sealed record UsbReport(DateTime Captured,string Path,string Parent,UsbBranch[] Ports,string[] Warnings)
{
    public string Format() => System.Text.Json.JsonSerializer.Serialize(this,new System.Text.Json.JsonSerializerOptions{
        WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
}

// Configuration Manager gives the physical parent. Only GET requests go to the Windows hub driver.
internal static partial class UsbTree
{
    internal const string PadConfiguration="151A403DB16BB537EC8E8BA5B4782F1CF4B4A3BAB7B042597811A0BD6E16B35E";
    private const string Cm="cfgmgr32.dll";
    [StructLayout(LayoutKind.Sequential)]
    private struct Property(Guid category,uint number) {public Guid Category=category;public uint Number=number;}
    [DllImport(Cm,CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_ID_List_SizeW(out int size,string filter,int flags);
    [DllImport(Cm,CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_ID_ListW(string filter,[Out] byte[] list,int size,int flags);
    [DllImport(Cm,CharSet=CharSet.Unicode)] private static extern int CM_Locate_DevNodeW(out uint node,string id,int flags);
    [DllImport(Cm)] private static extern int CM_Get_Parent(out uint parent,uint node,int flags);
    [DllImport(Cm)] private static extern int CM_Get_Child(out uint child,uint node,int flags);
    [DllImport(Cm)] private static extern int CM_Get_Sibling(out uint next,uint node,int flags);
    [DllImport(Cm,CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_IDW(uint node,StringBuilder id,int size,int flags);
    [DllImport(Cm)] private static extern int CM_Get_DevNode_PropertyW(uint node,ref Property key,out uint type,[Out] byte[] data,ref int size,int flags);
    [DllImport(Cm,CharSet=CharSet.Unicode)] private static extern int CM_Get_Device_Interface_ListW(ref Guid cls,string id,[Out] byte[] output,int size,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern SafeFileHandle CreateFileW(string path,uint access,int share,IntPtr security,int disposition,int flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    private static extern bool DeviceIoControl(SafeFileHandle handle,int code,[In] byte[] input,int inputSize,
        [Out] byte[] result,int cap,out int read,IntPtr overlap);
    private static readonly Guid Basic=new("a45c254e-df1c-4efd-8020-67d146a850e0");
    private static readonly Guid Bus=new("540b947e-8b40-45bc-a8a2-6a0b894cbda2");
    private static readonly Guid Driver=new("a8b865dd-2e3d-4094-ad97-e593a70c75d6");
    private static string Name(uint node)
    {
        var text=new StringBuilder(512);
        return CM_Get_Device_IDW(node,text,text.Capacity,0)==0?text.ToString():"";
    }
    private static string Hardware(string id)
    {
        var m=Regex.Match(id,@"^USB\\VID_([0-9a-fA-F]{4})&PID_([0-9a-fA-F]{4})\\",RegexOptions.IgnoreCase);
        return m.Success?(m.Groups[1].Value+":"+m.Groups[2].Value).ToUpperInvariant():"";
    }
    private static byte[] Value(uint node,Guid group,uint key)
    {
        var property=new Property(group,key);
        int len=4096;
        var data=new byte[len];
        return CM_Get_DevNode_PropertyW(node,ref property,out _,data,ref len,0)==0?data[..len]:[];
    }
    private static string StringAt(uint node,uint key,Guid? group=null) =>
        Encoding.Unicode.GetString(Value(node,group??Basic,key)).Split('\0')[0].Trim();
    private static int Port(uint n)
    {
        var bytes=Value(n,Basic,30);
        return bytes.Length==4?BitConverter.ToInt32(bytes):0;
    }
    private static string Product(uint n)
    {
        foreach(var value in new[]{StringAt(n,4,Bus),StringAt(n,14),StringAt(n,2)})
            if(value.Length>0) return value;
        return "USB aygıtı";
    }
    private static IEnumerable<uint> Children(uint parent)
    {
        if(CM_Get_Child(out uint current,parent,0)!=0) yield break;
        for(int i=0;i<128;i++) {
            yield return current;
            if(CM_Get_Sibling(out var other,current,0)!=0 || other==current) yield break;
            current=other;
        }
    }
    private static string[] Present()
    {
        for(int attempt=0;attempt<2;attempt++) {
            if(CM_Get_Device_ID_List_SizeW(out int n,"USB",257)!=0 || n is <1 or >1000000) break;
            byte[] buf=new byte[2*n];
            if(CM_Get_Device_ID_ListW("USB",buf,n,257)==0)
                return Encoding.Unicode.GetString(buf).Split('\0',StringSplitOptions.RemoveEmptyEntries);
        }
        throw new IOException("Windows USB aygıt listesini döndürmedi.");
    }
    internal static string[] Connected()=>Present().Select(Hardware).Where(x=>x!="").ToArray();
    private static SafeFileHandle Hub(uint node) => OpenInterface(node,new Guid("f18a0e88-c30c-11d0-8815-00a0c906bed8"),0);
    private static SafeFileHandle OpenInterface(uint node,Guid type,uint access)
    {
        var output=new byte[8192];
        if(CM_Get_Device_Interface_ListW(ref type,Name(node),output,output.Length/2,0)!=0) return new();
        string path=Encoding.Unicode.GetString(output).Split('\0')[0];
        if(!path.StartsWith(@"\\?\",StringComparison.Ordinal)) return new();
        return CreateFileW(path,access,3,IntPtr.Zero,3,0,IntPtr.Zero);
    }
    // IOCTL_STORAGE_CHECK_VERIFY2, only on the matching USB reader. Never open a volume or read sectors.
    private static string MediaStatus(uint node)
    {
        var disk=Children(node).FirstOrDefault(n=>StringAt(n,6).Equals("disk",StringComparison.OrdinalIgnoreCase));
        if(disk==0) return "Disk arayüzü yok";
        using var handle=OpenInterface(disk,new Guid("53f56307-b6bf-11d0-94f2-00a0c91efb8b"),128);
        if(handle.IsInvalid) return "Ortam bilgisi alınamadı";
        if(DeviceIoControl(handle,0x002D0800,[],0,new byte[4],4,out _,IntPtr.Zero)) return "Ortam hazır";
        return Marshal.GetLastWin32Error() switch {
            1112=>"Ortam yok",21=>"Ortam hazır değil",_=>"Ortam bilgisi alınamadı"
        };
    }
    private static byte[] Query(SafeFileHandle hub,int request,int port=0)
    {
        if(hub.IsInvalid || request is not (258 or 260 or 274)) return [];
        int length=request==260?4108:1024;
        var input=new byte[length];
        BitConverter.GetBytes(port).CopyTo(input,0);
        if(request==260) {
            // Standard GET_DESCRIPTOR for configuration zero, no strings or serial number.
            input[4]=128;input[5]=6;input[7]=2;input[11]=16;
        }
        var output=new byte[length];
        return DeviceIoControl(hub,(0x22<<16)|(request<<2),input,length,output,length,out int size,IntPtr.Zero)
            && size>=0 && size<=length? output[..size]:[];
    }
    private static string Version(byte[] raw,int i)=>$"{raw[i+1]:X}.{raw[i]:X2}";
    private static string Revision(uint node)
    {
        var m=Regex.Match(StringAt(node,3),@"REV_([a-fA-F0-9]{4})");
        return m.Success?m.Groups[1].Value:"";
    }
    private static string Id(byte[] reply)=>reply.Length<35 || reply[4]!=18 || reply[5]!=1 || BitConverter.ToInt32(reply,31)!=1?
        "":$"{BitConverter.ToUInt16(reply,12):X4}:{BitConverter.ToUInt16(reply,14):X4}";
    internal static (int? Max,string[] Description) Describe(byte[] raw)
    {
        if(raw.Length<21 || raw[12]!=9 || raw[13]!=2) return (null,[]);
        int end=12+BitConverter.ToUInt16(raw,14);
        if(end>raw.Length || end<21) return (null,[]);
        List<string> list=[];
        var ep=new List<string>();
        string current="";
        void Finish(){if(current!="") list.Add(current+"   "+string.Join("   ",ep));ep.Clear();}
        for(int j=12;j<end;) {
            if(j+2>end || raw[j]<2 || j+raw[j]>end) return (null,[]);
            byte len=raw[j],kind=raw[j+1];
            if(kind==4 && len>=9) {
                Finish();
                var label=raw[j+5] switch{3 when raw[j+7]==1=>"HID klavye",3 when raw[j+7]==2=>"HID fare",
                    3=>"HID",8=>"Depolama",9=>"Hub",1=>"Ses",14=>"Video",_=>$"Sınıf {raw[j+5]:X2}"};
                current=$"MI_{raw[j+2]:X2}  {label}  {raw[j+5]:X2}/{raw[j+6]:X2}/{raw[j+7]:X2}";
            } else if(kind==33 && len>=9 && raw[j+6]==34) {
                current+=$"   HID {Version(raw,j+2)} · Tanım {BitConverter.ToUInt16(raw,j+7)} B";
            } else if(kind==5 && len>=7) {
                string way=raw[j+2]>=128?"IN":"OUT";
                ep.Add($"{way} {raw[j+2]:X2} · {BitConverter.ToUInt16(raw,j+4)&2047} B · bInterval {raw[j+6]}");
            }
            j+=len;
        }
        Finish();
        return (raw[20]*2,list.ToArray());
    }
    private static UsbBranch Inspect(uint node,string port,SafeFileHandle parent)
    {
        int number=Port(node);
        string id=Hardware(Name(node));
        var reply=Query(parent,274,number);
        bool known=id!="" && Id(reply)==id && BitConverter.ToInt32(reply)==number;
        var configuration=known?Query(parent,260,number):[];
        var (max,detail)=Describe(configuration);
        string? digest=max==null?null:Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            configuration.AsSpan(12,BitConverter.ToUInt16(configuration,14))));
        if(digest==PadConfiguration &&
            PadModel.All.Any(m=>m.Id==id) && detail.Length==3) {
            detail[0]=detail[0].Replace("MI_00  HID ","MI_00  Çok işlevli ");
            detail[1]=detail[1].Replace("MI_01  HID klavye ","MI_01  Klavye ");
            detail[2]=detail[2].Replace("MI_02  HID ","MI_02  Ayarlar ");
        }
        if(detail.Length==0) detail=Children(node).Where(n=>Name(n).Contains("&MI_",StringComparison.OrdinalIgnoreCase))
            .Select(n=>Regex.Match(Name(n),@"MI_\w\w").Value+"  "+Product(n)+"  "+StringAt(n,6)).ToArray();
        if(StringAt(node,6)=="USBSTOR")
            detail=[..detail,..Children(node).Select(x=>Product(x)+"  "+StringAt(x,6))];
        string rate=known?reply[23] switch{0=>"1,5 Mb/sn",1=>"12 Mb/sn",2=>"480 Mb/sn",3=>"SuperSpeed",_=>""}:"";
        if(known && reply[23]>2) max=null;
        var roles=Classify(node,id);
        return new(port,id,Product(node),StringAt(node,6),StringAt(node,3,Driver),Revision(node),
            known?Version(reply,6):"",rate,max,detail,ConfigurationSha256:digest,Media:id=="14CD:1212"?MediaStatus(node):null,
            Functions:roles.Functions,Usage:roles.Usage);
    }
    internal static UsbReport Scan(string target)
    {
        var ids=Present().Where(x=>Hardware(x)==target).ToArray();
        if(ids.Length!=1 || CM_Locate_DevNodeW(out uint pad,ids[0],0)!=0 || CM_Get_Parent(out uint parent,pad,0)!=0)
            throw new IOException(ids.Length>1?"Aynı kimlikte birden fazla cihaz var.":"Aygıt bulunamadı. USB bağlantısını yenile.");
        var rows=new List<UsbBranch>();
        var warnings=new List<string>();
        var visited=new HashSet<uint>();
        void Branch(uint node,string port,SafeFileHandle owner,int depth)
        {
            if(!visited.Add(node) || rows.Count>=96) return;
            var item=Inspect(node,port,owner);
            if(!item.Service.StartsWith("USBHUB",StringComparison.OrdinalIgnoreCase) || depth>=5) {
                rows.Add(item);
                return;
            }
            using var hub=Hub(node);
            var info=Query(hub,258);
            int count=info.Length>=8 && info[6] is >0 and <=64?info[6]:0;
            if(count==0) warnings.Add("Port sayısı alınamadı. Yalnız algılanan aygıtlar gösteriliyor.");
            rows.Add(item with { PortCount=count==0?null:count });
            var kids=Children(node).Where(n=>Hardware(Name(n))!="").OrderBy(Port).ToList();
            foreach(int slot in kids.Select(Port).Union(Enumerable.Range(1,count)).Order()) {
                var found=kids.Where(n=>Port(n)==slot).ToArray();
                string path=depth==0?slot.ToString():port+"."+slot;
                if(found.Length>0) {
                    foreach(uint next in found) Branch(next,path,hub,depth+1);
                } else {
                    var response=Query(hub,274,slot);
                    var state=response.Length>=35 && (BitConverter.ToInt32(response)==slot || BitConverter.ToInt32(response)==0) && BitConverter.ToInt32(response,31)==0?
                        "Boş":"Durum belirsiz";
                    rows.Add(new(path,"",state,"","","","","",null,[],State:state));
                }
            }
        }
        string upstream=Hardware(Name(parent));
        // An unrelated PC root hub is not part of the pad.
        if(upstream=="214B:7250" && CM_Get_Parent(out uint above,parent,0)==0) {
            using var external=Hub(above);
            Branch(parent,"Hub",external,0);
            upstream=Hardware(Name(above))+"  "+Product(above);
        } else {
            using var owner=Hub(parent);
            Branch(pad,Port(pad).ToString(),owner,0);
            warnings.Add("Pad hub’ı doğrulanamadı. Yalnız seçili aygıt gösteriliyor.");
        }
        if(!rows.Any(r=>r.Id==target)) throw new IOException("Bağlantı tarama sırasında değişti. Yeniden tara.");
        if(rows.Any(r=>r.Id!="" && r.Usb=="")) warnings.Add("Bazı USB tanımlayıcıları okunamadı.");
        return new(DateTime.Now,StringAt(pad,37),upstream.Trim(),rows.ToArray(),warnings.Distinct().ToArray());
    }
}

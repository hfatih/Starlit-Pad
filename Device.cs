using System.IO;
using System.Buffers.Binary;
using HidSharp;

namespace StarlitPad;

// Bu modelin makro ve renk ayarları yalnızca etkin profilden okunur.
internal static class Device
{
    internal static bool Writable { get; private set; }
    internal static void LockWrites()=>Writable=false;
    internal static void EnableWrites()=>Writable=true;
    internal static void RequireWrites()
    {
        if(!Writable) throw new InvalidOperationException("Salt okuma açık. Cihaz ayarları değiştirilemez.");
    }

    private static int U16(byte[] data, int start) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(start));

    public static Profile Read() => ReadImage().Profile;

    internal static PadImage ReadStable()
    {
        var first=ReadImage();
        var second=ReadImage();
        if(!first.Same(second) || first.Presets.Count!=second.Presets.Count ||
            !first.Presets.All(p=>second.Presets.TryGetValue(p.Key,out var bytes) && p.Value.SequenceEqual(bytes)))
            throw new IOException("İki USB okuması eşleşmedi. Ayarları değiştirmeden tekrar dene.");
        return second;
    }

    internal static PadImage ReadImage()
    {
        using var guard=new System.Threading.Mutex(false,@"Local\StarlitPad-0819-D18A");
        try {if(!guard.WaitOne(3000)) throw new IOException("Başka bir USB işlemi sürüyor.");}
        catch(AbandonedMutexException) {guard.ReleaseMutex();throw new IOException("Önce cihazı yeniden oku.");}
        try {
            using var usb = Open();
            var data=Capture(usb);
            return data with { Presets=ReadPresets(usb) };
        } finally {guard.ReleaseMutex();}
    }

    // Other V1 boards can only return a profile, never a writable PadImage.
    internal static Profile ReadOther(PadModel model)
    {
        if(model.Main || !PadModel.All.Contains(model)) throw new InvalidDataException("Model desteklenmiyor.");
        using var usb=Open(model);
        PadImage ReadOnce()=>Snapshot((request,answer)=>{
            if(request[2] is not (5 or 8 or 10 or 12 or 19)) throw new InvalidDataException();
            usb.Write(request,0,request.Length);
            return usb.Read(answer,0,answer.Length);
        },model);
        var first=ReadOnce();
        if(!first.Same(ReadOnce())) throw new IOException("İki okuma uyuşmuyor. Cihazı tekrar oku.");
        return first.Profile;
    }

    // 0x16 yalnızca firmware’in seçilen efekt için sakladığı 11 baytı okur.
    // K12HUBN3 V101: 0x2518 işleyicisi 1–6'yı 0–5'e çevirir. 0 geçerli bir önayar değil.
    internal static Dictionary<int,byte[]> ReadPresets(HidStream usb)
    {
        var result=new Dictionary<int,byte[]>();
        for(byte mode=1;mode<=6;mode++) {
            byte[] query=new byte[65],reply=new byte[65];
            query[1]=6; query[2]=22; query[6]=1; query[8]=mode;
            try {
                usb.Write(query,0,65);
                if(usb.Read(reply,0,65)!=65 || !ValidPreset(reply,mode)) continue;
                result.Add(mode,reply[6..17]);
            } catch(Exception error) when(error is IOException or TimeoutException) {break;}
        }
        return result;
    }
    internal static bool ValidPreset(byte[] reply,int mode)
    {
        return mode is >=1 and <=6 && reply.Length==65 &&
            reply.AsSpan(0,8).SequenceEqual(new byte[]{0,170,22,11,0,0,1,0}) &&
            reply[8]==mode && reply[9]<=4 && reply[10]<=2 && reply[11]<=1 && reply[12]<=1;
    }

    internal static HidStream Open()=>Open(PadModel.Primary);
    private static HidStream Open(PadModel model)
    {
        int vid=Convert.ToInt32(model.Id[..4],16),pid=Convert.ToInt32(model.Id[5..],16);
        var matches = DeviceList.Local.GetHidDevices(vid,pid)
            .Where(d => d.DevicePath.Contains("mi_02", StringComparison.OrdinalIgnoreCase)
                && d.GetMaxInputReportLength() == 65 && d.GetMaxOutputReportLength() == 65
                && d.GetReportDescriptor().DeviceItems.Any(item => item.Usages.GetAllValues().Contains(0xFF000002u)))
            .ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException(matches.Length == 0
                ? "Pad bulunamadı. USB bağlantısını kontrol et veya bir taslak aç."
                : "Birden çok pad bağlı. Tek bir cihazla yeniden dene.");
        if (matches[0].GetManufacturer()!="SDINNOVATION" || matches[0].GetProductName()!="SIDE-KEYBOARD")
            throw new InvalidDataException("Aygıtın üreticisi veya ürün adı eşleşmedi.");
        var usb = matches[0].Open();
        usb.ReadTimeout = 1200;
        usb.WriteTimeout = 1200;
        return usb;
    }

    internal static PadImage Capture(HidStream usb) => Snapshot((request, answer) =>
    {
        usb.Write(request, 0, request.Length);
        return usb.Read(answer, 0, answer.Length);
    });

    internal static void CheckProfile(HidStream usb,byte[] expected)
    {
        byte[] request=new byte[65],reply=new byte[65];
        request[1]=6;request[2]=5;
        usb.Write(request,0,request.Length);
        if(usb.Read(reply,0,reply.Length)!=65 || reply[0]!=0 || reply[1]!=0xAA || reply[2]!=5 || reply[3]!=14 ||
            !reply.AsSpan(6,6).SequenceEqual(expected.AsSpan(4282,6)) ||
            !reply.AsSpan(16,4).SequenceEqual(expected.AsSpan(4288,4)))
            throw new InvalidDataException("Etkin profil değişti veya cihaz yanıtı eksik.");
    }

    private static byte[] ReadReply(Func<byte[],byte[],int> exchange,int command, int offset = 0)
    {
        int length = command switch
        {
            5 or 10 => 0,
            8 or 19 => 58,
            12 => Math.Min(56, 4096 - offset),
            _ => throw new InvalidOperationException("Yalnız okuma komutları destekleniyor.")
        };
        byte[] query = new byte[65], response = new byte[65];
        query[1] = 6;
        query[2] = (byte)command;
        query[3] = (byte)length;
        query[4] = (byte)offset;
        query[5] = (byte)(offset >> 8);
        var size = exchange(query, response);
        // K12HUBN3 v101, 08 tuş sorgusuna 07 koduyla yanıt veriyor.
        if (size != 65 || response[0] != 0 || response[1] != 0xaa
            || (response[2] != command && !(command == 8 && response[2] == 7))
            || response[3] != (command == 5 ? 14 : command == 10 ? 11 : length)
            || U16(response, 4) != offset)
            throw new InvalidDataException($"Cihaz yanıtı eşleşmedi ({command:X2}, {offset}). Tekrar oku.");
        return response;
    }

    internal static bool StatusChanged(PadImage old,Func<byte[],byte[],int> exchange)
    {
        var info=ReadReply(exchange,5);
        if(!info.AsSpan(6,6).SequenceEqual(old.Raw.AsSpan(4282,6)) ||
           !info.AsSpan(16,4).SequenceEqual(old.Raw.AsSpan(4288,4))) return true;
        return !ReadReply(exchange,10).AsSpan(6,11).SequenceEqual(old.Raw.AsSpan(175,11));
    }

    internal static PadImage? ReadIfChanged(PadImage old)
    {
        if(!old.Profile.Spec.Main || Writable) return null;
        var running=System.Diagnostics.Process.GetProcessesByName("SDTech Options");
        foreach(var process in running) process.Dispose();
        if(running.Length!=0) return null;
        using var guard=new System.Threading.Mutex(false,@"Local\StarlitPad-0819-D18A");
        try {if(!guard.WaitOne(0)) return null;}
        catch(AbandonedMutexException) {guard.ReleaseMutex();return null;}
        try {
            using var usb=Open();
            if(!StatusChanged(old,(q,r)=>{
                usb.Write(q,0,q.Length);
                return usb.Read(r,0,r.Length);
            })) return null;
            return Capture(usb) with {Presets=ReadPresets(usb)};
        } finally {guard.ReleaseMutex();}
    }

    internal static PadImage Snapshot(Func<byte[], byte[], int> exchange,PadModel? spec=null)
    {
        spec??=PadModel.Primary;
        byte[] Get(int command,int offset=0)=>ReadReply(exchange,command,offset);
        byte[] Block(int command, int size)
        {
            var data = new byte[size];
            for (int offset = 0; offset < data.Length; offset += 56)
                Array.Copy(Get(command, offset), 9, data, offset, Math.Min(56, size - offset));
            return data;
        }
        var info = Get(5);
        if (U16(info,8)!=Convert.ToInt32(spec.Id[5..],16) || U16(info,10)!=101 || info[18]!=1 || info[19]>1)
            throw new InvalidDataException("Aygıt kimliği, firmware 101 veya tek katmanlı düzen eşleşmedi.");
        var keys = Block(8,4*spec.Slots);
        var led = Get(10);
        var colors = Block(19,3*spec.Slots);
        var macros = Block(12, 4096);
        var final = Get(5);
        if (!info.AsSpan(6,6).SequenceEqual(final.AsSpan(6,6)) || !info.AsSpan(16, 4).SequenceEqual(final.AsSpan(16, 4)))
            throw new InvalidDataException("Okuma sırasında profil değişti. Yeniden oku.");
        return Decode(spec,keys,colors,led,macros,info);
    }

    internal static PadImage ReadBackup(byte[] raw)
    {
        if(raw.Length!=4292 || U16(raw,4284)!=0xd18a || U16(raw,4286)!=101 || raw[4288]!=6 ||
            raw[4290]!=1 || raw[4291]>1 || raw[175]!=1)
            throw new InvalidDataException("Yedek K12HUBN3 V101 ile uyumlu değil.");
        var info=new byte[20];var led=new byte[17];
        Array.Copy(raw,4282,info,6,6);
        Array.Copy(raw,4288,info,16,4);
        Array.Copy(raw,175,led,6,11);
        return Decode(PadModel.Primary,raw[..100],raw[100..175],led,raw[186..4282],info) with {Status=[]};
    }

    private static PadImage Decode(PadModel spec,byte[] keys,byte[] colors,byte[] led,byte[] macros,byte[] info)
    {
        var indices=Enumerable.Range(0,spec.Slots).Select(spec.RawIndex).ToArray();
        var p = new Profile {
            Model=spec.Format,
            Count = info[16], Active = info[17], Name = $"Profil {info[17] + 1}",
            Mode = led[8], Brightness = led[9], Speed = led[10],
            SingleColor = led[12]!=0, Hsv = led[14..17], Colors=indices.Select(i=>Convert.ToHexString(colors,3*i,3)).ToArray(),
            Keys=indices.Select(i=>new Binding(keys[4*i],keys[4*i+1],keys[4*i+2],keys[4*i+3])).ToArray(),
            Macros = DecodeMacros(macros)
        };
        p.Validate();
        return new PadImage(p, [..keys, ..colors, ..led[6..17], ..macros, ..info[6..12], ..info[16..20]]) {Status=info[12..16]};
    }

    internal static List<Step>[] DecodeMacros(byte[] data)
    {
        if (data.Length != 4096) throw new InvalidDataException("Makro belleği eksik.");
        var result = Enumerable.Range(0, 16).Select(_ => new List<Step>()).ToArray();
        for (int slot = 0; slot < result.Length; slot++)
        {
            int offset = U16(data, slot * 2);
            if (offset is 0 or 65535) continue;
            if (offset < 64 || offset % 4 != 0) throw new InvalidDataException("Makro adresi geçersiz.");
            for (; ; offset += 4)
            {
                if (offset > data.Length - 4) throw new InvalidDataException("Makro sonu bulunamadı.");
                byte flags = data[offset + 2];
                if (flags == 0) break;
                result[slot].Add(new Step((byte)(flags & 63), (flags & 64) != 0, data[offset + 3], U16(data, offset)));
                if ((flags & 128) != 0) break;
            }
        }
        return result;
    }
}

// Sırasıyla 100 tuş, 75 renk, 11 ışık, 4096 makro ve 10 kimlik/profil baytı.
internal sealed record PadImage(Profile Profile, byte[] Raw)
{
    public byte[] Status {get;init;}=[];
    public Dictionary<int,byte[]> Presets {get;init;} = new();
    public bool Same(PadImage other) => Profile.Model==other.Profile.Model && Raw.AsSpan().SequenceEqual(other.Raw);
    public bool HasChange(PadImage other, int index, Binding next)
    {
        var expected=Raw.ToArray();
        new byte[]{next.Type,next.A,next.B,next.C}.CopyTo(expected,index*4);
        return expected.AsSpan().SequenceEqual(other.Raw);
    }
}

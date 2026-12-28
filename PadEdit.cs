using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace StarlitPad;

// Bir işlem tek bir değişikliği veya onaylanan profil farklarını taşır.
// Ofsetler doğrulamada tam görüntüye, USB paketinde ilgili bölgeye göredir.
internal sealed partial class PadEdit
{
    private const int Colors=100, Light=175, Memory=186;
    private sealed record Part(int Address,int Length);
    private readonly List<Part> parts=[];
    private readonly byte[] original, target;
    public int? Slot=>Slots.Length==0?null:Slots[0];
    public readonly int[] Slots;
    public int Leds => parts.Count(p=>p.Address is >=Colors and <Light);
    public int? OnlyLed=>parts is [{Address:>=Colors and <Light,Length:3} part]?(part.Address-Colors)/3:null;
    public string? LedColor=>OnlyLed is int index?Convert.ToHexString(target,Colors+index*3,3):null;
    public bool Global => parts.Any(p=>p.Address==Light);
    public bool Changed => parts.Count>0;
    private PadEdit(PadImage source,params int[] slots)
    {
        if(!source.Profile.Spec.Main || source.Raw.Length!=4292 || source.Raw[^2]!=1 || source.Profile.Count!=6)
            throw new InvalidDataException("Profil yapısı desteklenmiyor.");
        original=source.Raw.ToArray();
        target=source.Raw.ToArray();
        Slots=slots;
    }
    private void Add(int address,byte[] bytes)
    {
        if(original.AsSpan(address,bytes.Length).SequenceEqual(bytes)) return;
        parts.Add(new(address,bytes.Length));
        bytes.CopyTo(target,address);
    }
    // Mod 06 için yalnız cihazın iki okumada bildirdiği otomatik paleti kullan.
    internal static bool StripeRecord(byte[]? value)=>value is [1,0,6,<=4,<=2,0,0,7,255,255,255];
    internal static PadEdit SingleLed(PadImage source,Profile draft,int index)
    {
        draft.Validate();
        if(!draft.Spec.Main || source.Profile.Active!=draft.Active || draft.Mode!=5 || source.Profile.Mode!=5 ||
            index is <0 or >=12 || LocalSettings.Current.LedLocked(index))
            throw new InvalidDataException("Tek LED için etkin profil ve taslak Tuşa özel modunda olmalı.");
        var edit=new PadEdit(source);
        edit.Add(Colors+index*3,Convert.FromHexString(draft.Colors[index]));
        return edit;
    }
    public static PadEdit Lighting(PadImage source,Profile draft)
    {
        draft.Validate();
        if(!draft.Spec.Main || source.Profile.Active!=draft.Active) throw new InvalidDataException("Profil farklı.");
        var edit=new PadEdit(source);
        if(source.Profile.Mode==6 && !StripeRecord(source.Raw[Light..Memory]))
            throw new InvalidDataException("Etkin Efekt 06 kaydı tanınmadı. Işık yazımı kapalı.");
        if(draft.Mode==6) {
            if(!source.Presets.TryGetValue(6,out var stripes) || !StripeRecord(stripes) ||
                draft.Brightness!=stripes[3] || draft.Speed!=stripes[4] || draft.SingleColor!=false ||
                !draft.Hsv.SequenceEqual(stripes[8..11]))
                throw new InvalidDataException("Efekt 06 için cihazdan doğrulanmış 06 önayarını taslağa al.");
            edit.Add(Light,stripes);
            return edit;
        }
        if(draft.Mode==5)
            for(int i=0;i<12;i++)
                if(!LocalSettings.Current.LedLocked(i)) edit.Add(Colors+i*3,Convert.FromHexString(draft.Colors[i]));
        var config=source.Raw[Light..Memory];
        if(config[0]!=1) throw new InvalidDataException("Işık kaydı tanınmadı.");
        if(source.Profile.Mode!=draft.Mode && source.Presets.TryGetValue(draft.Mode,out var preset))
            config=preset.ToArray();
        config[2]=(byte)draft.Mode;
        if(draft.Mode==0) config[6]=0;
        else {
            config[3]=(byte)draft.Brightness;
            config[4]=(byte)draft.Speed;
            if(draft.SingleColor is bool single) config[6]=(byte)(single?1:0);
            if(!draft.Hsv.SequenceEqual(config[8..11])) config[7]=0;
            draft.Hsv.CopyTo(config,8);
        }
        edit.Add(Light,config);
        return edit;
    }

    internal static byte[] Encode(List<Step> steps)
    {
        if(steps.Count>1008) throw new InvalidDataException("Makro çok uzun.");
        var held=new HashSet<(byte,byte)>();
        var data=new byte[4*steps.Count];
        for(int i=0;i<steps.Count;i++)
        {
            var s=steps[i];
            bool supported=s.Type switch {
                2=>Catalog.Keys.ContainsKey(s.Code) && s.Code is (>0 and <=101) or (>=224 and <=231),
                3=>s.Code is 1 or 2 or 4 or 8 or 16,
                4=>s.Code is 1 or 255 && !s.Down,
                _=>false
            };
            if(!supported || s.Delay is <0 or >65535)
                throw new InvalidDataException($"Adım {i+1} cihaz için uygun değil.");
            if(s.Type!=4 && !(s.Down?held.Add((s.Type,s.Code)):held.Remove((s.Type,s.Code))))
                throw new InvalidDataException($"Adım {i+1} için basma ve bırakma sırasını kontrol et.");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(i*4),(ushort)s.Delay);
            data[i*4+2]=(byte)(s.Type|(s.Down?64:0)|(i==steps.Count-1?128:0));
            data[i*4+3]=s.Code;
        }
        if(held.Count>0) {
            string keys=string.Join(", ",held.Select(k=>new Step(k.Item1,true,k.Item2,0).Label));
            throw new InvalidDataException($"{keys} için bırakma adımı eksik.");
        }
        return data;
    }
    private static int Address(byte[] raw,int slot) =>
        BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(Memory+2*slot,2));

    // Etkin kayıtların hiçbirini yerinde ezme. Eski adres ancak yeni veri doğrulanınca değişir.
    private static bool[] Occupied(PadImage image)
    {
        var used=new bool[4096];
        for(int i=0;i<16;i++)
        {
            int pos=Address(image.Raw,i);
            if(pos is 0 or 65535) continue;
            int size=image.Profile.Macros[i].Count*4;
            if(pos<64 || pos%4!=0 || size==0 || pos+size>4096 ||
                (image.Raw[Memory+pos+size-2]&128)==0 || used.AsSpan(pos,size).Contains(true))
                throw new InvalidDataException("Makro alanı güvenle ayrıştırılamadı. Yazma iptal edildi.");
            used.AsSpan(pos,size).Fill(true);
        }
        return used;
    }
    private static int Allocate(int length,bool[] used)
    {
        // SDTech'in okuyucusu düşük adres baytı sıfır olan başlangıçları boş sayıyor.
        for(int start=64;start<=4096-length;start+=4)
            if((start&255)!=0 && !used.AsSpan(start,length).Contains(true)) return start;
        throw new InvalidOperationException("Yeni kopya için bitişik boş alan yetersiz. Daha kısa bir makro seç.");
    }
    public static PadEdit Macro(PadImage source,int slot,List<Step> steps)
    {
        if(slot is <0 or >=16 || LocalSettings.Current.Reserved(slot))
            throw new InvalidOperationException("Makro yuvası kilitli.");
        return PlanMacros(source,[(slot,steps)]);
    }
    internal static PadEdit MacroSet(PadImage source,Profile draft)
    {
        draft.Validate();
        if(!draft.Spec.Main || draft.Active!=source.Profile.Active) throw new InvalidDataException("Profil farklı.");
        var local=LocalSettings.Current;
        local.CheckDraft(draft,source.Profile);
        var changes=Enumerable.Range(0,16).Where(i=>!local.Reserved(i) && !draft.Macros[i].SequenceEqual(source.Profile.Macros[i]))
            .Select(i=>(i,draft.Macros[i])).ToArray();
        return PlanMacros(source,changes);
    }
    private static PadEdit PlanMacros(PadImage source,(int Slot,List<Step> Steps)[] changes)
    {
        var edit=new PadEdit(source,changes.Select(x=>x.Slot).ToArray());
        if(changes.Length==0) return edit;
        edit.Guard(LocalSettings.Current);
        var used=Occupied(source);
        var pointers=new List<(int Offset,byte[] Address)>();
        foreach(var (slot,steps) in changes) {
            if(steps.SequenceEqual(source.Profile.Macros[slot])) continue;
            var data=Encode(steps);
            int address=Allocate(data.Length,used);
            if(data.Length==0) address=65535;
            else used.AsSpan(address,data.Length).Fill(true);
            for(int i=0;i<data.Length;i+=56)
                edit.Add(Memory+address+i,data[i..Math.Min(i+56,data.Length)]);
            pointers.Add((Memory+2*slot,[(byte)address,(byte)(address>>8)]));
        }
        // Stage all new data first, then commit individual, unlocked two-byte pointers.
        foreach(var item in pointers) edit.Add(item.Offset,item.Address);
        var decoded=Device.DecodeMacros(edit.target[Memory..(Memory+4096)]);
        if(changes.Any(x=>!decoded[x.Slot].SequenceEqual(x.Steps)))
            throw new InvalidDataException("Makro kodlaması doğrulanamadı.");
        return edit;
    }

    public PadEdit Reverse()
    {
        var reverse=new PadEdit(target,original,Slots){batch=this.batch};
        reverse.parts.AddRange(parts.AsEnumerable().Reverse());
        return reverse;
    }
    private PadEdit(byte[] from,byte[] to,int[] slots) { original=from;target=to;Slots=slots; }
    public bool Matches(PadImage current) => current.Raw.AsSpan().SequenceEqual(original);
    private void Guard(LocalSettings settings)
    {
        if(Slots.Length>0) {
            if(Slots.Any(settings.Reserved) || settings.ReservedMacros.Any(m=>Address(original,m) is not (0 or 65535))
                || settings.LockedKeys.Any(key=>original[(key-1)*4]==96 && Slots.Contains((int)original[(key-1)*4+1])))
                throw new InvalidOperationException("Kilitli makro veya kontrol korunuyor. Yazma iptal edildi.");
        }
        foreach(var part in parts) {
            int pos=part.Address;
            if(pos<Colors) {
                settings.Allow(pos/4,KeyAt(original,pos));
                settings.Allow(pos/4,KeyAt(target,pos));
            } else if(pos<Light) {
                int index=(pos-Colors)/3;
                if(settings.LedLocked(index) || batch && settings.Locked(index))
                    throw new InvalidOperationException("Bu tuşun rengi korumalı.");
            }
        }
    }
    private byte[] Frame(Part part,byte[] values)
    {
        Guard(LocalSettings.Current);
        Guard(LocalSettings.Read());
        int n=part.Length, pos=part.Address;
        byte[] packet=new byte[65];
        packet[1]=6;
        int offset;
        if(batch && pos<Colors && pos%4==0 && n==4) {
            return SingleKey.Report(pos/4,KeyAt(values,pos));
        } else if(pos>=Memory && Slots.Length>0) {
            offset=pos-Memory;
            if(!(Slots.Any(i=>offset==2*i) && n==2 || offset>=64 && offset%4==0 && n%4==0 && n<=56 && offset+n<=4096))
                throw new InvalidDataException("Makro alanı dışında yazma önlendi.");
            packet[2]=13;
        } else if(pos==Light && n==11) { packet[2]=11; offset=0; }
        else if(pos>=Colors && pos<Colors+36 && (pos-Colors)%3==0 && n==3) {
            packet[2]=20; offset=pos-Colors;
        } else throw new InvalidDataException("Işık kaydı hatalı.");
        packet[3]=(byte)n;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4),(ushort)offset);
        Array.Copy(values,pos,packet,packet[2]==20?9:6,n);
        return packet;
    }

    // Gerçek ve sanal aygıtlar aynı denetimlerden geçer.
    internal PadImage Execute(Func<PadImage> read,Action<byte[]> send)
    {
        if(!Changed || !Matches(read())) throw new InvalidDataException("Ayarlar değişti veya işlem boş. Cihazı yeniden oku.");
        var state=original.ToArray();
        var attempted=new Stack<Part>();
        try {
            foreach(var p in parts) {
                if((batch || Slot!=null && p.Address<Memory+64) && attempted.Count>0 &&
                    !read().Raw.AsSpan().SequenceEqual(state))
                    throw new IOException("Önceki paket doğrulanamadı. Sıradaki değişiklik gönderilmedi.");
                var packet=Frame(p,target);
                attempted.Push(p);
                Array.Copy(target,p.Address,state,p.Address,p.Length);
                send(packet);
            }
            var after=read();
            if(!after.Raw.AsSpan().SequenceEqual(target)) throw new IOException("Geri okunan değerler farklı.");
            return after;
        } catch(Exception error) {
            try {
                var actual=read().Raw;
                var known=original.ToArray();
                foreach(var p in attempted) {
                    var bytes=actual.AsSpan(p.Address,p.Length);
                    if(bytes.SequenceEqual(target.AsSpan(p.Address,p.Length)))
                        bytes.CopyTo(known.AsSpan(p.Address));
                }
                if(!known.AsSpan().SequenceEqual(actual))
                    throw new IOException("Beklenmeyen başka fark var.");
                foreach(var p in attempted) {
                    if(known.AsSpan(p.Address,p.Length).SequenceEqual(original.AsSpan(p.Address,p.Length))) continue;
                    if(!read().Raw.AsSpan().SequenceEqual(known)) throw new IOException("Geri alma sırasında ayarlar değişti.");
                    send(Frame(p,original));
                    Array.Copy(original,p.Address,known,p.Address,p.Length);
                }
                if(!Matches(read())) throw new IOException("Yedekle eşleşmedi.");
            } catch(Exception recovery) {
                throw new IOException("Geri yükleme doğrulanamadı. Cihazı yeniden oku. "+recovery.Message,error);
            }
            throw new IOException("Yazma tamamlanamadı. İlk durum doğrulandı. "+error.Message,error);
        }
    }
    internal PadImage Apply(string directory)
    {
        Device.RequireWrites();
        using var mutex=new Mutex(false,@"Local\StarlitPad-0819-D18A");
        try { if(!mutex.WaitOne(0)) throw new InvalidOperationException("Bir cihaz işlemi sürüyor."); }
        catch(AbandonedMutexException) {mutex.ReleaseMutex();throw new IOException("İşlem kesilmiş. Cihazı yeniden oku.");}
        try {
            if(Process.GetProcessesByName("SDTech Options").Length!=0)
                throw new InvalidOperationException("Önce SDTech Options’ı kapat.");
            using var usb=Device.Open();
            var before=Device.Capture(usb);
            if(!Matches(before)) throw new InvalidDataException("Ayarlar değişti. Cihazı tekrar oku.");
            Guard(LocalSettings.Read());
            SingleKey.Backup(before,directory);
            if(Global && target[Light+2]==6) {
                var presets=Device.ReadPresets(usb);
                if(!presets.TryGetValue(6,out var stripes) || !StripeRecord(stripes) ||
                    !target.AsSpan(Light,11).SequenceEqual(stripes))
                    throw new InvalidDataException("Efekt 06 önayarı değişti veya doğrulanamadı. Yeniden oku.");
            }
            var result=Execute(()=>Device.Capture(usb),packet=>{
                Device.CheckProfile(usb,original);
                usb.Write(packet,0,65);
                byte[] ack=new byte[65];
                if(usb.Read(ack,0,65)!=65 || ack[0]!=0 || ack[1]!=0xaa)
                    throw new IOException("Cihaz yanıtı tanınmadı.");
                Thread.Sleep(packet[2]==16?180:80);
            });
            return result with {Presets=Global?Device.ReadPresets(usb):before.Presets};
        }
        finally {mutex.ReleaseMutex();}
    }
}

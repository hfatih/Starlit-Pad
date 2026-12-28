using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using HidSharp;

namespace StarlitPad;

internal static class SingleKey
{
    internal static byte[] Report(int index, Binding value)
    {
        LocalSettings.Current.Allow(index,value);
        if(!Catalog.Visible.Contains(index)) throw new ArgumentOutOfRangeException(nameof(index));
        byte[] frame=new byte[65];
        frame[1]=6; frame[2]=16; frame[3]=7;
        frame[4]=(byte)(4*index);
        // Tek katmanlı modelde SDTech etkin katmanı sıfırla adresliyor.
        frame[9]=value.Type; frame[10]=value.A; frame[11]=value.B; frame[12]=value.C;
        return frame;
    }

    private static void Send(HidStream usb, int index, Binding value)
    {
        LocalSettings.Read().Allow(index,value);
        var frame=Report(index,value);
        usb.Write(frame,0,frame.Length);
        byte[] ack=new byte[65];
        int size=usb.Read(ack,0,ack.Length);
        if(size!=65 || ack[0]!=0 || ack[1]!=0xAA)
            throw new IOException("Tek tuş yanıtı tanınamadı.");
        // Asıl doğrulama yeniden okunan ayarların bayt bayt karşılaştırılmasıdır.
        Thread.Sleep(180);
    }

    internal static string Backup(PadImage before, string folder)
    {
        Directory.CreateDirectory(folder);
        var name=Path.Combine(folder,$"StarlitPad-P{before.Profile.Active+1}-{DateTime.Now:yyyyMMdd-HHmmss-fff}");
        using(var file=new FileStream(name+".bin",FileMode.CreateNew,FileAccess.Write)) {
            file.Write(before.Raw);
            file.Flush(true);
        }
        var serialized=before.Profile.Serialize();
        using(var file=new StreamWriter(new FileStream(name+".json",FileMode.CreateNew,FileAccess.Write)))
            file.Write(serialized);
        var digest=Convert.ToHexString(SHA256.HashData(before.Raw));
        using(var hash=new StreamWriter(new FileStream(name+".sha256",FileMode.CreateNew,FileAccess.Write)))
            hash.Write(digest);
        if(File.ReadAllText(name+".sha256")!=digest || digest!=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(name+".bin")))
            || Profile.Parse(File.ReadAllText(name+".json")).Serialize()!=serialized)
            throw new IOException("Yedek doğrulanamadı, işlem durdu.");
        return name;
    }

    internal static PadImage VerifiedBackup(string file)
    {
        if(new FileInfo(file).Length!=4292 || new FileInfo(Path.ChangeExtension(file,"sha256")).Length!=64)
            throw new InvalidDataException("Yedek eksik veya farklı bir uygulamaya ait.");
        var raw=File.ReadAllBytes(file);
        if(raw.Length!=4292 || Convert.ToHexString(SHA256.HashData(raw))!=File.ReadAllText(Path.ChangeExtension(file,"sha256")))
            throw new InvalidDataException("Yedek doğrulanamadı.");
        return Device.ReadBackup(raw);
    }

    // Tek tuş dışındaki ayarlar da eşleşmeden bir yedeği geri alma adayı olarak sunma.
    internal static (PadImage Before,int Key) Recovery(PadImage current,string file)
    {
        var raw=VerifiedBackup(file).Raw;
        int index=Catalog.Visible.FirstOrDefault(i=>!raw.AsSpan(4*i,4).SequenceEqual(current.Raw.AsSpan(4*i,4)),-1);
        if(index<0) throw new InvalidDataException("Yedekteki tuş ve düğme atamaları cihazla aynı.");
        var n=4*index;
        var key=new Binding(raw[n],raw[n+1],raw[n+2],raw[n+3]);
        LocalSettings.Current.Allow(index,key);
        if(!Assignable(key) && !(key.Type==96 && key.A<16 && key.C==0 && key.B<=1))
            throw new InvalidDataException("Yedekteki atama bu sürümde geri yüklenemiyor.");
        var profile=Profile.Parse(current.Profile.Serialize());
        profile.Keys[index]=key;
        var previous=new PadImage(profile,raw);
        if(!current.HasChange(previous,index,key))
            throw new InvalidDataException("Yedekle tek tuştan fazla fark var. Cihaz değişmedi.");
        return (previous,index);
    }

    // SDTech listesinde 1F 13 var, V101 tuş işleyicisinde karşılığı görülmedi.
    internal static bool Supported(Binding next) => Assignable(next) && next is not {Type:31,A:19};
    internal static bool Assignable(Binding next) => next.Type switch {
        16 => next.B==0 && next.C==0 && Catalog.MouseKeys.ContainsKey(next.A),
        31 => next.B==0 && next.C==0 && Catalog.PadKeys.ContainsKey(next.A),
        32 => next.C==0 && (next.B==0 ? next.A!=0 : next.B<=101 && Catalog.Keys.ContainsKey(next.B)),
        48 => next.C==0 && Catalog.Media.ContainsKey(next.A+(next.B<<8)),
        64 => next.B==0 && next.C==0 && Catalog.Power.ContainsKey(next.A),
        96 => next.A<16 && !LocalSettings.Current.Reserved(next.A) && next.C<=3 && next.B>0,
        _=>false
    };

    internal static void Guard(PadImage source, PadImage current, int index, Binding next, PadImage? undo=null)
    {
        LocalSettings.Current.Allow(index,next);
        if(!source.Profile.Spec.Main || !current.Profile.Spec.Main || !Catalog.Visible.Contains(index) || !current.Same(source) || source.Raw.Length!=4292
            || source.Raw[^2]!=1 || current.Profile.Count!=6)
            throw new InvalidDataException("Profil veya ayarlar değişti. Cihazı yeniden oku.");
        LocalSettings.Current.Allow(index,current.Profile.Keys[index]);
        if(current.Profile.Keys[index]==next)
            throw new InvalidOperationException("Bu atama zaten cihazda.");
        if(undo is not null) {
            if(!current.HasChange(undo,index,next))
                throw new InvalidOperationException("Geri alma kaydı cihazla eşleşmiyor.");
        } else if(next.Type==96 && (next.A>=16 || current.Profile.Macros[next.A].Count==0))
            throw new InvalidOperationException("Önce makroyu cihaza yaz.");
        else if(!Supported(next))
            throw new InvalidOperationException("USB tuş aralığı dışında veya taslağa özel bir atama seçildi.");
    }

    private static void Restore(PadImage before, int index, Binding sent)
    {
        Exception? last=null;
        for(int attempt=0;attempt<2;attempt++)
        {
            try
            {
                Thread.Sleep(180);
                using var usb=Device.Open();
                var read=Device.Capture(usb);
                if(read.Same(before)) return;
                if(!before.HasChange(read,index,sent))
                    throw new InvalidDataException("Geri yükleme öncesinde tuş veya profil beklenenden farklı.");
                Send(usb,index,before.Profile.Keys[index]);
                if(Device.Capture(usb).Same(before)) return;
                throw new IOException("İlk ayarlarla fark bulundu.");
            }
            catch(Exception ex) {last=ex;}
        }
        throw new IOException("Geri yükleme doğrulanamadı. Cihazı yeniden oku ve yedeği kontrol et.",last);
    }

    // Uygulama ve donanım testi aynı tek tuş yazıcısını kullanır.
    internal static PadImage Apply(PadImage expected, int index, Binding next, string directory,
        bool trial=false, Action<string>? log=null, PadImage? undo=null)
    {
        Device.RequireWrites();
        using var mutex=new Mutex(false,@"Local\StarlitPad-0819-D18A");
        try { if(!mutex.WaitOne(0)) throw new InvalidOperationException("Başka bir tuş işlemi sürüyor."); }
        catch(AbandonedMutexException) { mutex.ReleaseMutex(); throw new IOException("Önceki işlem kesildi. Cihazı yeniden oku."); }
        try
        {
            if(Process.GetProcessesByName("SDTech Options").Length!=0)
                throw new InvalidOperationException("Önce SDTech Options’ı kapat.");
            using var usb=Device.Open();
            var before=Device.Capture(usb);
            Guard(expected,before,index,next,undo);
            var path=Backup(before,directory);
            log?.Invoke($"Yedek doğrulandı · {Path.GetFileName(path)} · SHA256 {Convert.ToHexString(SHA256.HashData(before.Raw))}");
            if(!Device.Capture(usb).Same(before))
                throw new InvalidDataException("Yedek alındıktan sonra cihaz ayarları değişti.");
            bool verified=false;
            try
            {
                Send(usb,index,next);
                var after=Device.Capture(usb);
                if(!before.HasChange(after,index,next))
                    throw new InvalidDataException("Yazılan tuş veya diğer ayarlar beklenen değerlerle eşleşmedi.");
                log?.Invoke($"Profil {after.Profile.Active+1} · Tuş {index+1} · {before.Profile.Keys[index].Label} → {after.Profile.Keys[index].Label} · kalan {before.Raw.Length-4} bayt aynı.");
                verified=true;
                return after;
            }
            finally
            {
                if(trial || !verified)
                {
                    usb.Dispose();
                    Restore(before,index,next);
                    log?.Invoke($"Geri alındı · {before.Profile.Keys[index].Label} · {before.Raw.Length} bayt eşleşti.");
                }
            }
        }
        finally {mutex.ReleaseMutex();}
    }
}

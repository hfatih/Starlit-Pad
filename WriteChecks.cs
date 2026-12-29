using System.IO;

namespace StarlitPad;

// Bu testte USB akışı yok. Raporları byte dizisindeki sanal bir profil işler.
internal static partial class WriteChecks
{
    private static void Test(bool pass,string name) {
        if(!pass) throw new Exception("Sanal cihaz · "+name);
    }
    internal sealed class Simulator(PadImage seed)
    {
        private readonly byte[] memory=seed.Raw.ToArray();
        public readonly List<byte[]> Trace=[];
        public PadImage Read()=>Device.Snapshot(Reply);
        public int Reply(byte[] q,byte[] r) {
            int cmd=q[2],off=q[4]+256*q[5];
            r[1]=170; r[2]=(byte)(cmd==8?7:cmd); r[3]=cmd switch {5=>14,10=>11,_=>q[3]};
            r[4]=q[4]; r[5]=q[5];
            switch(cmd) {
                case 5: Array.Copy(memory,4282,r,6,6); Array.Copy(memory,4288,r,16,4);break;
                case 10:Array.Copy(memory,175,r,6,11);break;
                default:
                    var (start,total)=cmd switch {8=>(0,100),19=>(100,75),12=>(186,4096),_=>throw new Exception()};
                    Array.Copy(memory,start+off,r,9,Math.Min(56,total-off));break;
            }
            return 65;
        }
        public void Send(byte[] p)
        {
            Test(p.Length==65 && p[0]==0 && p[1]==6,"Rapor kimliği");
            int off=p[4]+256*p[5],length=p[3];
            var local=LocalSettings.Current;
            switch(p[2]) {
                case 16:
                    Test(length==7 && off%4==0 && Catalog.Visible.Contains(off/4) && !local.Locked(off/4)
                        && !(p[9]==96 && local.Reserved(p[10])),"Kontrol sınırı");
                    Array.Copy(p,9,memory,off,4);break;
                case 20:
                    Test(length==3 && off%3==0 && off<36 && !local.LedLocked(off/3),"LED sınırı");
                    Array.Copy(p,9,memory,100+off,3);break;
                case 11:
                    Test(length==11 && off==0,"Işık ayarı");
                    Array.Copy(p,6,memory,175,11);break;
                case 13:
                    Test(off+length<=4096 && length>0 && length<=59,"Makro aralığı");
                    Test(off>=64 || off<32 && off%2==0 && length==2 && !local.Reserved(off/2),"Makro başlığı");
                    Array.Copy(p,6,memory,186+off,length);break;
                default:throw new InvalidDataException("Bilinmeyen komut");
            }
            Trace.Add(p);
        }
    }

    // Boş makro belleği ve tek katmanlı V101 yanıtları, hiçbir HID aygıtı açılmaz.
    internal static PadImage Sample()
    {
        var raw=new byte[4292];
        foreach(int i in Catalog.Visible.Where(i=>!LocalSettings.Current.Locked(i))) {
            raw[i*4]=32;
            raw[i*4+2]=(byte)(4+i);
        }
        new byte[]{1,0,1,4,1,0,0,7,255,255,255}.CopyTo(raw,175);
        new byte[]{1,0,0x8a,0xd1,101,0,6,0,1,1}.CopyTo(raw,4282);
        return new Simulator(new PadImage(PadModel.Primary.Empty(),raw)).Read();
    }

    internal static PadImage OneKey(PadImage seed,int id,Binding value)
    {
        Device.RequireWrites();
        var sim=new Simulator(seed);
        SingleKey.Guard(seed,sim.Read(),id,value);
        sim.Send(SingleKey.Report(id,value));
        var result=sim.Read();
        Test(sim.Trace.Count==1 && seed.HasChange(result,id,value),"Tek seçim");
        SingleKey.Guard(result,result,id,seed.Profile.Keys[id],seed);
        sim.Send(SingleKey.Report(id,seed.Profile.Keys[id]));
        Test(sim.Read().Same(seed),"Tek seçim geri alma");
        return result;
    }

    internal static void Run(PadImage seed)
    {
        var local=LocalSettings.Current;
        var fake=new Simulator(seed);
        Test(seed.Same(fake.Read()),"Başlangıç");
        var normal=Sample();
        CheckBatch(normal);
        var raw=normal.Raw.ToArray();
        byte[] preset=[1,0,6,4,2,0,0,7,255,255,255];
        preset.CopyTo(raw,175);
        var extra=new Simulator(normal with {Raw=raw}).Read();
        var known=normal with {Presets=new(){{6,preset}}};
        var stripes=PadEdit.Lighting(known,extra.Profile);
        var stripeUsb=new Simulator(known);
        Test(stripes.Execute(stripeUsb.Read,stripeUsb.Send).Same(extra) && stripeUsb.Trace.Count==1 &&
            stripeUsb.Trace[0][2]==11 && stripeUsb.Trace[0].AsSpan(6,11).SequenceEqual(preset),"06 kaydına birebir geçiş");
        Test(stripes.Reverse().Execute(stripeUsb.Read,stripeUsb.Send).Same(normal),"06 geri alma");
        var exit=new Simulator(extra);
        Test(PadEdit.Lighting(extra,normal.Profile).Execute(exit.Read,exit.Send).Same(normal),"06 modundan çıkış");
        var bad=(byte[])preset.Clone();bad[7]=9;
        var malformed=normal with {Presets=new(){{6,bad}}};
        var changed=Profile.Parse(extra.Profile.Serialize());changed.Speed=0;
        foreach(var (source,target) in new[]{(normal,extra.Profile),(malformed,extra.Profile),(known,changed)}) {
            try {
                PadEdit.Lighting(source,target);
                throw new Exception("Doğrulanmamış 06 kaydı kabul edildi");
            } catch(InvalidDataException) { }
        }
        Test(!Device.StatusChanged(seed,fake.Reply),"Aynı profil ve aydınlatma");
        foreach(var offset in new[]{4289,177}) {
            byte[] clone=[..seed.Raw];clone[offset]^=1;
            var hardware=new Simulator(seed with { Raw=clone });
            Test(Device.StatusChanged(seed,hardware.Reply) && hardware.Trace.Count==0,"Profil veya efekt değişimi");
        }
        var binding=new Binding(48,233,0,0);
        foreach(int i in Catalog.Visible.Where(x=>x>=16)) {
            var sim=new Simulator(seed);
            var value=seed.Profile.Keys[i]==binding?new Binding(48,234,0,0):binding;
            SingleKey.Guard(seed,seed,i,value);
            sim.Send(SingleKey.Report(i,value));
            Test(seed.HasChange(sim.Read(),i,value),"Düğme yönü");
            sim.Send(SingleKey.Report(i,seed.Profile.Keys[i]));
            Test(seed.Same(sim.Read()),"Düğme geri alma");
        }
        string[] labels=["RGB aç / kapat","Sonraki efekt","Efekt hızı +","Efekt hızı −","Sonraki renk","RGB parlaklık +","RGB parlaklık −"];
        for(byte code=0;code<labels.Length;code++) {
            var effect=new Binding(31,code,0,0);
            Test(effect.Label==labels[code] && SingleKey.Report(16,effect).AsSpan(9,4)
                .SequenceEqual(new byte[]{31,code,0,0}),"V101 pad işlevleri");
        }
        Test(!SingleKey.Supported(new(31,19,0,0)) && SingleKey.Assignable(new(31,19,0,0)),"Profil kısayolu yalnız taslakta");
        var choices=Catalog.MouseKeys.Keys.Select(x=>new Binding(16,x,0,0))
            .Concat(Catalog.Media.Keys.Select(x=>new Binding(48,(byte)x,(byte)(x>>8),0)))
            .Concat(Catalog.PadKeys.Keys.Where(x=>x!=19).Select(x=>new Binding(31,x,0,0)))
            .Concat(Catalog.Power.Keys.Select(x=>new Binding(64,x,0,0)))
            .Concat(Catalog.Shortcuts.Keys.Select(x=>new Binding(32,1,x,0)))
            .Concat(Catalog.Keys.Keys.Where(x=>x is >0 and <=101).Select(x=>new Binding(32,0,x,0)))
            .Append(new Binding(32,4,0,0));
        foreach(var action in choices) {
            Test(SingleKey.Supported(action) && action.Label.Length>0,"Atama kodları");
            var trial=new Simulator(seed);
            trial.Send(SingleKey.Report(16,action));
            Test(seed.HasChange(trial.Read(),16,action),"Atama geri okuma");
        }
        Test(!SingleKey.Supported(new Binding(31,14,0,0)) && !SingleKey.Supported(new Binding(64,3,0,0))
            && !SingleKey.Supported(new Binding(16,255,0,0)),"Tanımsız komut reddedildi");
        for(int n=0;n<6;n++) {
            if(n==seed.Profile.Active) continue;
            var current=seed;
            var copy=seed.Raw.ToArray();copy[^3]=(byte)n;
            var next=new Simulator(seed with {Raw=copy}).Read();
            var result=ProfileSwitch.Change(seed,n,()=>current,frame=>{
                Test(frame.Length==65 && frame[1]==6 && frame[2]==251 && frame[3]==n && frame.Skip(4).All(x=>x==0),"Profil seçimi");
                current=next;
            });
            Test(result.Same(next) && result.Profile.Active==n,"Profil geri okuma");
            if(local.LockedKeys.Length>0) {
                current=seed;
                var broken=copy.ToArray();
                broken[4*(local.LockedKeys[0]-1)]=48;
                var incompatible=new Simulator(seed with {Raw=broken}).Read();
                try {
                    ProfileSwitch.Change(seed,n,()=>current,frame=>current=frame[3]==n?incompatible:seed);
                    throw new Exception("Yerel kilit korunmadı.");
                } catch(IOException) {}
                Test(current.Same(seed),"Uyumsuz profilden geri dönüldü");
            }
        }
        Test(StepRecorder.KeyCode(System.Windows.Input.Key.A)==4 &&
            StepRecorder.KeyCode(System.Windows.Input.Key.LeftCtrl)==224 &&
            StepRecorder.KeyCode(System.Windows.Input.Key.F13)==0,"Kayıt kodları");
        var tape=new StepRecorder(6,null);
        Test(tape.Append(2,224,true,0) && !tape.Append(2,224,true,7) && tape.Append(2,6,true,50)
            && tape.Append(2,6,false,82) && tape.Append(2,224,false,121) && tape.Complete &&
            tape.Steps.Select(x=>x.Delay).SequenceEqual(new[]{50,32,39,0}),"Gerçek gecikme");
        var fixedTape=new StepRecorder(3,90);
        Test(fixedTape.Append(3,1,true,1) && !fixedTape.Append(2,4,true,10) && fixedTape.Append(3,1,false,55)
            && fixedTape.Append(4,255,false,110) && fixedTape.Complete && fixedTape.Steps[0].Delay==90,"Sabit gecikme");
        var draft=Profile.Parse(seed.Profile.Serialize());
        draft.Mode=5;
        draft.Brightness=(draft.Brightness+1)%5;
        for(int i=0;i<12;i++) draft.Colors[i]=draft.Colors[i]=="ABCDEF"?"123456":"ABCDEF";
        var lights=PadEdit.Lighting(seed,draft);
        var lit=lights.Execute(fake.Read,fake.Send);
        Test(lights.Global && lights.Leds==Enumerable.Range(0,12).Count(i=>!local.LedLocked(i)) && lit.Profile.Brightness==draft.Brightness,"RGB değişikliği");
        for(int i=0;i<12;i++) Test(lit.Profile.Colors[i]==(local.LedLocked(i)?seed.Profile.Colors[i]:draft.Colors[i]),"LED değeri");
        Test(lights.Reverse().Execute(fake.Read,fake.Send).Same(seed),"RGB geri alma");
        var customRaw=seed.Raw.ToArray();customRaw[177]=5;
        var custom=Device.ReadBackup(customRaw);
        for(int i=0;i<12;i++) {
            if(local.LedLocked(i)) continue;
            var ledUsb=new Simulator(custom);
            var one=PadEdit.SingleLed(custom,draft,i);
            var rgb=one.Execute(ledUsb.Read,ledUsb.Send);
            var expected=custom.Raw.ToArray();
            Convert.FromHexString(draft.Colors[i]).CopyTo(expected,100+3*i);
            Test(one.OnlyLed==i && !one.Global && ledUsb.Trace.Count==1 &&
                ledUsb.Trace[0][2]==20 && ledUsb.Trace[0][3]==3 && ledUsb.Trace[0][4]==3*i &&
                rgb.Raw.SequenceEqual(expected),"Tek LED · atama, diğer renkler ve makrolar korundu");
            Test(one.Reverse().Execute(ledUsb.Read,ledUsb.Send).Same(custom),"Tek LED geri alma");
        }
        int writes=fake.Trace.Count;
        try {
            lights.Execute(()=>lit,fake.Send);
            throw new Exception("Eski profil kabul edildi.");
        } catch(InvalidDataException) {}
        Test(fake.Trace.Count==writes,"Eski veriye yazılmadı");
        byte[] reply=new byte[65];
        new byte[]{0,170,22,11,0,0,1,0,3,4,2,0,1}.CopyTo(reply,0);
        Test(Device.ValidPreset(reply,3) && !Device.ValidPreset(reply,4) && !Device.ValidPreset(reply[..16],3),"Önayar kimliği");
        reply[8]=6;
        Test(Device.ValidPreset(reply,6) && !Device.ValidPreset(reply,7),"V101 altıncı önayar");
        reply[8]=7;Test(!Device.ValidPreset(reply,7),"Önayar üst sınırı");
        reply[8]=3;
        reply[9]=68;
        Test(!Device.ValidPreset(reply,3),"Önayar parlaklık sınırı");
        for(int mode=0;mode<6;mode++) {
            var effect=Profile.Parse(seed.Profile.Serialize());
            effect.Mode=mode; effect.SingleColor=mode!=0; effect.Hsv[1]^=7;
            var plan=PadEdit.Lighting(seed,effect);
            if(!plan.Changed) { Test(mode==0 && seed.Profile.Mode==0,"Işık değişmedi");continue; }
            var applied=plan.Execute(fake.Read,fake.Send);
            Test(applied.Profile.Mode==mode,"Işık modu");
            if(mode==0) Test(applied.Profile.Hsv.SequenceEqual(seed.Profile.Hsv) &&
                applied.Profile.Brightness==seed.Profile.Brightness && applied.Profile.Speed==seed.Profile.Speed,"Kapalı mod renk koruması");
            Test(plan.Reverse().Execute(fake.Read,fake.Send).Same(seed),"Efekt geri alma");
        }
        var slots=Enumerable.Range(0,16).Where(i=>!local.Reserved(i) &&
            !local.LockedKeys.Any(k=>seed.Profile.Keys[k-1].Type==96 && seed.Profile.Keys[k-1].A==i)).ToArray();
        if(slots.Length==0) return;
        int slot=slots[0];
        List<Step> sequence=[];
        for(int i=0;i<24;i++) {
            sequence.Add(new(2,true,4,35)); sequence.Add(new(2,false,4,500+i));
        }
        foreach(int m in local.ReservedMacros) {
            try { PadEdit.Macro(seed,m,sequence); throw new Exception("Kilit atlandı."); }
            catch(InvalidOperationException) {}
        }
        try { PadEdit.Macro(seed,slot,[new(2,true,4,35)]); throw new Exception("Basılı kaldı."); }
        catch(InvalidDataException) {}
        // Serbest alanı sınamak için makro tablosu olmayan sanal bir temel kullan.
        var clean=seed with { Raw=seed.Raw.ToArray() };
        Array.Clear(clean.Raw,186,4096);
        clean=new Simulator(clean).Read();
        var planM=PadEdit.Macro(clean,slot,sequence);
        var test=new Simulator(clean);
        var after=planM.Execute(test.Read,test.Send);
        Test(after.Profile.Macros[slot].SequenceEqual(sequence) && test.Trace.Count==5,"Çok parçalı makro");
        Test(test.Trace.Last()[4]==2*slot && test.Trace.Last()[3]==2 && test.Trace.Last()[6]==64,"Başlık son paket");
        Test(test.Trace.Take(4).All(f=>f[4]+256*f[5]>=64),"Başka yuva değişmedi");
        if(slots.Length>1) {
            var bulk=Profile.Parse(clean.Profile.Serialize());
            bulk.Macros[slot]=sequence;
            bulk.Macros[slots[1]]=[new(4,false,255,26)];
            var planAll=PadEdit.MacroSet(clean,bulk);
            var multi=new Simulator(clean);
            var done=planAll.Execute(multi.Read,multi.Send);
            Test(planAll.Slots.SequenceEqual(slots.Take(2)) && done.Profile.Serialize()==bulk.Serialize(),"Toplu makro");
            Test(multi.Trace.TakeLast(2).Select(p=>p[4]/2).SequenceEqual(planAll.Slots) &&
                 multi.Trace.SkipLast(2).All(p=>p[4]+256*p[5]>=64),"İçerik önce, yalnız değişen adresler sonra");
            var updated=Profile.Parse(done.Profile.Serialize());
            updated.Macros[slot]=[new(4,false,1,21)];
            updated.Macros[slots[1]].Clear();
            var replacePlan=PadEdit.MacroSet(done,updated);
            Test(replacePlan.Execute(multi.Read,multi.Send).Profile.Serialize()==updated.Serialize(),"Dolu iki yuvayı güncelle ve boşalt");
            Test(replacePlan.Reverse().Execute(multi.Read,multi.Send).Same(done),"Toplu değiştirmeyi geri al");
            Test(planAll.Reverse().Execute(multi.Read,multi.Send).Same(clean),"Toplu geri alma");
            foreach(int failure in new[]{1,5,6,7}) {
                var lost=new Simulator(clean);int sends=0;
                try {
                    planAll.Execute(lost.Read,packet=>{lost.Send(packet);if(++sends==failure) throw new IOException();});
                    throw new Exception("Yarım kalan toplu işlem kabul edildi.");
                } catch(IOException) {}
                Test(lost.Read().Same(clean),"Toplu makro kesintisinde geri alma");
            }
            var other=PadEdit.Macro(after,slots[1],[new(3,true,1,1),new(3,false,1,2),new(4,false,255,4)]);
            var saved=other.Execute(test.Read,test.Send);
            Test(test.Trace.Last()[6]==4 && test.Trace.Last()[7]==1 && saved.Profile.Macros[slot].SequenceEqual(sequence),
                "Düşük baytı sıfır olan adres atlandı");
            Test(other.Reverse().Execute(test.Read,test.Send).Same(after),"Önceki makro korundu");
        }
        int id=Catalog.Visible.First(i=>!local.Locked(i) && after.Profile.Keys[i].Type!=96);
        foreach(byte mode in new byte[]{0,1,2,3}) {
            var action=new Binding(96,(byte)slot,mode==0?(byte)7:(byte)1,mode);
            SingleKey.Guard(after,after,id,action);
            var bound=new Simulator(after);
            bound.Send(SingleKey.Report(id,action));
            Test(after.HasChange(bound.Read(),id,action),"Makro tekrar modu");
        }
        Test(!SingleKey.Supported(new Binding(96,(byte)slot,0,0)) &&
            !SingleKey.Supported(new Binding(96,(byte)slot,1,4)),"Geçersiz döngü");
        var macroKey=new Binding(96,(byte)slot,1,0);
        SingleKey.Guard(after,after,id,macroKey);
        var link=new Simulator(after);
        link.Send(SingleKey.Report(id,macroKey));
        Test(after.HasChange(link.Read(),id,macroKey),"Makro bağlantısı");
        var clear=PadEdit.Macro(after,slot,[]);
        Test(clear.Execute(test.Read,test.Send).Profile.Macros[slot].Count==0,"Seçili makroyu boşaltma");
        Test(clear.Reverse().Execute(test.Read,test.Send).Same(after),"Boşaltmayı geri al");
        Test(planM.Reverse().Execute(test.Read,test.Send).Same(clean),"Makro geri alma");
        foreach(int failAt in new[]{1,3,5}) {
            var faulty=new Simulator(clean);
            int count=0;
            try {
                planM.Execute(faulty.Read,p=>{
                    faulty.Send(p);
                    if(++count==failAt) throw new IOException("Yanıt kesildi.");
                });
                throw new Exception("Eksik yanıt kabul edildi.");
            } catch(IOException) {}
            Test(faulty.Read().Same(clean),"Kesintide geri yükleme");
        }
        var unrelated=new Simulator(clean);
        int unexpected=0;
        try {
            planM.Execute(unrelated.Read,p=>{
                unrelated.Send(p);
                if(++unexpected==1) {
                    unrelated.Send(SingleKey.Report(16,clean.Profile.Keys[16]==binding?new Binding(48,234,0,0):binding));
                    throw new IOException("Bağımsız fark");
                }
            });
            throw new Exception("Beklenmeyen değişiklik kabul edildi.");
        } catch(IOException) {}
        Test(unexpected==1,"Yabancı farkta yeni yazma yapılmadı");
        var dropped=new Simulator(clean);
        try {
            planM.Execute(dropped.Read,p=>{if(p[4]!=64) dropped.Send(p);});
            throw new Exception("Eksik veri kabul edildi.");
        } catch(IOException) {}
        Test(!dropped.Trace.Any(p=>p[4]==2*slot && p[5]==0) && dropped.Read().Same(clean),"Eksik içerik bağlanmadı");
    }
}

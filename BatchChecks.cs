using System.IO;

namespace StarlitPad;

internal static partial class WriteChecks
{
    private static void CheckBatch(PadImage source)
    {
        var local=LocalSettings.Current;
        int slot=Enumerable.Range(0,16).First(n=>!local.Reserved(n));
        int key=Enumerable.Range(0,12).First(i=>!local.Locked(i));
        if(local.ReservedMacros.Length>0 && local.LockedKeys.Length>0) {
            var memory=source.Raw.ToArray();
            foreach(int n in local.LockedKeys)
                new byte[]{96,(byte)local.ReservedMacros[0],1,0}.CopyTo(memory,4*(n-1));
            source=Device.ReadBackup(memory);
        }
        var draft=Profile.Parse(source.Profile.Serialize());
        draft.Macros[slot]=[new(2,true,4,20),new(2,false,4,0)];
        draft.Keys[key]=new(96,(byte)slot,1,0);
        draft.Keys[17]=new(48,551%256,2,0);
        draft.Mode=5;
        for(int i=0;i<12;i++) if(!local.LedLocked(i)) draft.Colors[i]="10EC5F";
        var batch=PadEdit.AllChanges(source,draft);
        int lamps=12-local.LockedKeys.Length;
        Test(batch.ChangeCount==lamps+4 && batch.Leds==lamps && batch.Assignments==2 && batch.Global,"Karışık işlem");
        var sim=new Simulator(source);
        var result=batch.Execute(sim.Read,sim.Send);
        Test(result.Profile.Macros[slot].SequenceEqual(draft.Macros[slot]) &&
            result.Profile.Keys.SequenceEqual(draft.Keys) && result.Profile.Mode==5,"Toplu yazma");
        Test(sim.Trace.Take(2).All(p=>p[2]==13) && sim.Trace[2][2]==16 &&
            sim.Trace.Last()[2]==11 && sim.Trace.Count==batch.ChangeCount+1,"Makro önce, renkler sonra");
        Test(sim.Trace.All(p=>p[2]!=20 || !local.Locked(p[4]/3)) &&
            local.LockedKeys.All(n=>result.Profile.Colors[n-1]==source.Profile.Colors[n-1]),"Kilitli renk korunuyor");
        Test(!PadEdit.AllChanges(result,draft).Changed,"Aynı veriyi tekrar gönderme");
        var empty=Profile.Parse(result.Profile.Serialize());
        empty.Macros[slot].Clear();
        try {PadEdit.AllChanges(result,empty);throw new Exception("Boş yuvaya bağlantı");}
        catch(InvalidDataException) {}
        empty.Keys[key]=source.Profile.Keys[key];
        var detach=new Simulator(result);
        var removed=PadEdit.AllChanges(result,empty).Execute(detach.Read,detach.Send);
        Test(removed.Profile.Macros[slot].Count==0 && detach.Trace.Count==2 &&
            detach.Trace[0][2]==16 && detach.Trace[1][2]==13,"Önce bağlantıyı kaldır");
        Test(batch.Reverse().Execute(sim.Read,sim.Send).Same(source),"Toplu geri alma");
        var many=Profile.Parse(source.Profile.Serialize());
        foreach(int i in Catalog.Visible.Where(i=>!local.Locked(i))) many.Keys[i]=new(32,1,(byte)(4+i),0);
        foreach(int n in Enumerable.Range(0,16).Where(n=>!local.Reserved(n)))
            many.Macros[n]=[new(2,true,(byte)(4+n),50),new(2,false,(byte)(4+n),0)];
        many.Mode=5;
        for(int i=0;i<12;i++) if(!local.LedLocked(i)) many.Colors[i]="A0F25E";
        var full=PadEdit.AllChanges(source,many);
        var all=new Simulator(source);
        var applied=full.Execute(all.Read,all.Send);
        Test(full.Assignments==lamps+9 && full.Leds==lamps && full.Slots.Length==16-local.ReservedMacros.Length &&
            applied.Profile.Keys.SequenceEqual(many.Keys) &&
            applied.Profile.Macros.Zip(many.Macros).All(p=>p.First.SequenceEqual(p.Second)) &&
            local.LockedKeys.All(n=>applied.Profile.Colors[n-1]==source.Profile.Colors[n-1]) &&
            full.Reverse().Execute(all.Read,all.Send).Same(source),"Tüm kullanılabilir alanlar ve geri alma");
        int reports=sim.Trace.Count/2;
        for(int stop=1;stop<=reports;stop++) {
            var failed=new Simulator(source);
            try {
                batch.Execute(failed.Read,p=>{
                    failed.Send(p);
                    if(failed.Trace.Count==stop) throw new IOException("Sanal yanıt kaybı");
                });
                throw new Exception("Toplu kesinti gizlendi");
            } catch(IOException) {}
            Test(failed.Read().Same(source),"Her pakette yanıt kaybı ve geri alma");
        }
        var stale=new Simulator(result);
        try {batch.Execute(stale.Read,stale.Send);throw new Exception("Eski kayıt kabul edildi");}
        catch(InvalidDataException) {}
        Test(stale.Trace.Count==0,"Güncel olmayan plan yazılmadı");
        var invalid=Profile.Parse(draft.Serialize());
        invalid.Keys[17]=new(31,19,0,0);
        try {PadEdit.AllChanges(source,invalid);throw new Exception("Desteklenmeyen atama kabul edildi");}
        catch(InvalidDataException) {}
        foreach(int n in local.LockedKeys) {
            var locked=Profile.Parse(draft.Serialize());
            locked.Keys[n-1]=new(32,1,4,0);
            try {PadEdit.AllChanges(source,locked);throw new Exception("Kilitli atama");}
            catch(InvalidDataException) {}
        }
        foreach(int n in local.ReservedMacros) {
            var locked=Profile.Parse(draft.Serialize());
            locked.Macros[n]=[..draft.Macros[slot]];
            try {PadEdit.AllChanges(source,locked);throw new Exception("Kilitli makro");}
            catch(InvalidDataException) {}
        }
    }
}

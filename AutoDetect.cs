using System.IO;

namespace StarlitPad;

internal partial class Editor
{
    private bool detecting,allDevices,reconnect;
    private string? attachedId;
    private readonly Dictionary<string,string> seenPorts=[];
    private readonly Dictionary<string,string> portHistory=[];
    private UsbReport? priorPad,priorComputer;

    internal static PadModel? ChoosePad(IEnumerable<string> ids,PadModel? selected)
    {
        var available=ids.ToArray();
        if(selected!=null) return available.Count(i=>i==selected.Id)==1?selected:null;
        var candidates=PadModel.All.Where(m=>available.Contains(m.Id)).ToList();
        var primary=candidates.FirstOrDefault(m=>m.Main);
        var match=primary??(candidates.Count==1?candidates[0]:null);
        return match!=null && available.Count(i=>i==match.Id)==1?match:null;
    }
    private void Remember(UsbReport next)
    {
        var previous=next.Path=="PC"?priorComputer:priorPad;
        if(previous!=null && previous.Path!=next.Path && next.Path!="PC") {
            seenPorts.Clear();portHistory.Clear();
        }
        usbChanges=Changes(previous,next);
        foreach(var row in next.Ports.Where(r=>r.Id!="")) {
            string path=next.Path+"/"+row.Port;
            string name=row.Product+"  ·  "+row.Id;
            if(seenPorts.TryGetValue(path,out var old) && old!=name)
                portHistory[path]=old+"  →  "+name;
            seenPorts[path]=name;
        }
        if(next.Path=="PC") priorComputer=next; else priorPad=next;
        usbReport=next;
        if(!next.Ports.Any(p=>p.Port==usbSelection))
            usbSelection=(next.Ports.FirstOrDefault(p=>p.Id==current?.Spec.Id)??next.Ports.FirstOrDefault())?.Port;
    }
    private void DetachPad()
    {
        if(!reconnect) StopReplug();
        live=null;undo=null;undoEdit=null;attachedId=null;
        Device.LockWrites();
    }
    private bool preserveOnReturn;
    private bool monitorSettings=true;
    private int monitorFailures;
    private void UpdateReference(PadImage fresh,bool keepDraft)
    {
        Local.CheckDraft(fresh.Profile,null);
        Device.LockWrites();undo=null;undoEdit=null;lastBatch=null;
        bool changed=Pad.Active!=fresh.Profile.Active;
        if(!keepDraft) {
            priorDraft=preparedDraft=null;maintenanceNote="";
            current=Profile.Parse(fresh.Profile.Serialize());
            effects.Clear();phase=0;paintInk=null;beforeTemplate=afterTemplate=null;
            source=$"USB’den okundu  ·  {DateTime.Now:HH:mm:ss}";
        }
        live=fresh;attachedId=fresh.Profile.Spec.Id;reconnect=false;preserveOnReturn=false;
        status=$"Profil {fresh.Profile.Active+1}  ·  "+(keepDraft?"Cihaz yeniden okundu. Taslak korundu.":
            changed?"Etkin profil güncellendi.":"Cihazın ışık ayarları okundu.");
    }
    private async Task ObserveSettings()
    {
        if(!monitorSettings || busy || detecting || Device.Writable || live==null ||
            !IsLoaded || Owner?.IsActive!=true || pendingInput!=null || IsEditingText()) return;
        var old=live;
        try {
            var fresh=await Task.Run(()=>Device.ReadIfChanged(old));
            if(busy || detecting || !ReferenceEquals(live,old) || Device.Writable || !monitorSettings ||
               !IsLoaded || Owner?.IsActive!=true || pendingInput!=null || IsEditingText()) return;
            if(fresh==null || fresh.Same(old)) {monitorFailures=0;return;}
            UpdateReference(fresh,dirty || Pad.Serialize()!=old.Profile.Serialize());
            monitorFailures=0;
            Render();
        } catch(Exception) {
            if(!ReferenceEquals(live,old) || busy || !IsLoaded || Device.Writable || ++monitorFailures<3) return;
            monitorSettings=false;Device.LockWrites();
            status="Otomatik okuma durdu. Taslak korundu. Cihazı yeniden oku.";
            Render();
        }
        static bool IsEditingText()=>System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;
    }
    internal async Task DetectUsb(bool startup=false)
    {
        if(busy || detecting) return;
        detecting=true;
        try {
            var ids=await Task.Run(UsbTree.Connected);
            if(busy || !IsLoaded) return;
            if(Device.Writable) {
                Device.LockWrites();
                status="USB bağlantısı değişti. Salt okuma yeniden açıldı.";
                Render();
            }
            connected=ids;
            var target=ChoosePad(ids,current?.Spec);
            bool gone=attachedId!=null && target?.Id!=attachedId;
            if(replug!=null && !ids.Contains(PadModel.MainId)) replug.Removed=true;
            if(gone) {
                if(replug!=null && ids.Contains(PadModel.MainId)) StopReplug();
                reconnect=true;
                if(live!=null && Pad.Serialize()!=live.Profile.Serialize()) preserveOnReturn=true;
                DetachPad();
                status="USB bağlantısı değişti. Taslak korundu.";
                usbReport=null;
            }
            if(target?.Main==true && current!=null && reconnect && pendingInput==null) {
                var prior=current;
                var test=replug;
                var fresh=await Task.Run(()=>test?.Removed==true?Device.ReadStable():Device.ReadImage());
                if(!busy && IsLoaded && ReferenceEquals(prior,current) && pendingInput==null && reconnect) {
                    UpdateReference(fresh,dirty || preserveOnReturn);
                    if(test!=null && test==replug && test.Removed) FinishReplug(fresh);
                    Render();
                }
            } else if(target!=null && (startup || current==null || reconnect && !dirty)) {
                if(!dirty && pendingInput==null) {
                    int activeTab=tab;
                    await RefreshDevice(target);
                    if(!startup && activeTab==5 && current!=null) {tab=5;allDevices=false;usbSelection=null;}
                }
            } else if(startup && target==null) {
                status=ids.Any(i=>PadModel.All.Any(m=>m.Id==i))?"Birden fazla pad var. Model seç.":"Pad bekleniyor. Bağlandığında otomatik okunacak.";
                tab=6;Render();
            }
            if(gone) {source="USB bağlantısı kesildi";if(tab==5) allDevices=true;}
            bool waiting=!startup && target!=null && attachedId==null && current!=null && dirty;
            if(waiting)
                status="Pad bulundu. Taslağı korumak için otomatik yükleme bekliyor.";
            if(tab==5) await ReadPorts();
            else {
                if(target!=null && current?.Spec==target) {
                    try {
                        var report=await Task.Run(()=>UsbTree.Scan(target.Id));
                        if(!busy && current?.Spec==target && tab!=5) {allDevices=false;Remember(report);}
                    } catch(IOException) {usbReport=null;}
                }
                if(!busy && (gone || waiting && pendingInput==null || tab==6 || current==null)) Render();
            }
        } catch(Exception e) {
            if(!busy) {
                status=e is IOException?e.Message:"USB bilgileri alınamadı. Taslak korundu.";
                if(current==null || tab is 5 or 6) Render();
            }
        }
        finally {detecting=false;}
    }
}

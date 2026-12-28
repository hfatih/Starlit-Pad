using System.IO;

namespace StarlitPad;

internal sealed partial class PadEdit
{
    private bool batch;
    internal int Assignments=>parts.Count(p=>p.Address<Colors);
    internal int ChangeCount=>Assignments+Leds+Slots.Length+(Global?1:0);
    internal bool SendsColor(int index)=>parts.Any(p=>p.Address==Colors+index*3);
    private static Binding KeyAt(byte[] raw,int offset)=>
        new(raw[offset],raw[offset+1],raw[offset+2],raw[offset+3]);

    internal static bool LightChanged(Profile a,Profile b)=>a.Mode!=b.Mode || b.Mode!=0 &&
        (a.Brightness!=b.Brightness || a.Speed!=b.Speed || a.SingleColor!=b.SingleColor || !a.Hsv.SequenceEqual(b.Hsv));

    // Yeni makroları bağlamadan önce hazırla. Boşaltılacak yuvaların bağlantılarını önce kaldır.
    internal static PadEdit AllChanges(PadImage source,Profile draft)
    {
        var local=LocalSettings.Current;
        var original=source.Profile;
        if(!original.Spec.Main || !draft.Spec.Main || original.Active!=draft.Active)
            throw new InvalidDataException("Önce aynı cihaz profilini oku.");
        var edit=MacroSet(source,draft);
        edit.batch=true;
        var remove=edit.parts.Where(p=>p.Address<Memory+64 && Address(edit.target,(p.Address-Memory)/2)==65535).ToArray();
        foreach(var p in remove) edit.parts.Remove(p);
        foreach(int i in original.Spec.Targets) {
            var before=original.Keys[i];
            var next=draft.Keys[i];
            if(next.Type==96 && draft.Macros[next.A].Count==0 &&
                (before!=next || edit.Slots.Contains((int)next.A)))
                throw new InvalidDataException($"M{next.A} boş. Önce makro bağlantısını kaldır veya adım ekle.");
            if(before==next) continue;
            local.Allow(i,before);
            local.Allow(i,next);
            if(!SingleKey.Supported(next))
                throw new InvalidDataException($"Bu atama cihaza yazılamıyor · {next.Label}. Taslağı denetle.");
            edit.Add(i*4,[next.Type,next.A,next.B,next.C]);
        }
        edit.parts.AddRange(remove);
        var global=LightChanged(original,draft);
        if(global || draft.Mode==5) {
            var lighting=Lighting(source,draft);
            foreach(var part in lighting.parts) {
                int pos=part.Address;
                if(pos==Light ? !global : local.Locked((pos-Colors)/3)) continue;
                edit.Add(pos,lighting.target[pos..(pos+part.Length)]);
            }
        }
        edit.Guard(local);
        return edit;
    }
}

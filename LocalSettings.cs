using System.IO;
using System.Text.Json;

namespace StarlitPad;

// Numaralar kasadaki tuşlar için 1'den, makro yuvaları için 0'dan başlar.
internal sealed record LocalSettings(int[] LockedKeys, int[] ReservedMacros, string KeyLabel)
{
    // Yalnız kilitli tuşların ışıkları için yerel istisnalar. Eski dosyalarda kilit aynen kalır.
    public int[] EditableLeds {get;init;}=[];
    private static string FileName => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"StarlitPad","0819-D18A.local.json");
    internal static LocalSettings Default => new([],[],"Kilitli");
    public static LocalSettings Current {get; private set;} = Default;
    public static LocalSettings For(PadModel model) => model.Main?Current:Current with { LockedKeys=[],EditableLeds=[] };
    public bool Locked(int index) => LockedKeys.Contains(index+1);
    public bool LedLocked(int index) => Locked(index) && !EditableLeds.Contains(index+1);
    public bool Reserved(int slot) => ReservedMacros.Contains(slot);
    public static LocalSettings Read()
    {
        try {
            var settings=JsonSerializer.Deserialize<LocalSettings>(File.ReadAllText(FileName));
            if(settings==null || settings.LockedKeys is null || settings.ReservedMacros is null ||
                settings.EditableLeds is null || settings.EditableLeds.Any(x=>!settings.LockedKeys.Contains(x))
                || settings.LockedKeys.Any(x=>x is <1 or >12) || settings.ReservedMacros.Any(x=>x is <0 or >15)
                || string.IsNullOrWhiteSpace(settings.KeyLabel) || settings.KeyLabel.Length>18)
                throw new InvalidDataException();
            return settings with {
                LockedKeys=settings.LockedKeys.Distinct().ToArray(),
                ReservedMacros=settings.ReservedMacros.Distinct().ToArray(),
                EditableLeds=settings.EditableLeds.Distinct().ToArray()
            };
        }
        catch(FileNotFoundException) {return Default;}
        catch(DirectoryNotFoundException) {return Default;}
    }
    public static void Initialize() => Current=Read();
    public void Allow(int index,Binding binding)
    {
        if(Locked(index) || binding.Type==96 && Reserved(binding.A))
            throw new InvalidOperationException("Bu kontrol yerel ayarlarda kilitli.");
    }
    public void CheckDraft(Profile draft,Profile? live)
    {
        if(live!=null && draft.Model!=live.Model)
            throw new InvalidDataException("Açık cihaz ile dosyanın modelleri farklı.");
        if(ReservedMacros.Any(m=>draft.Macros[m].Count!=0))
            throw new InvalidDataException("Taslak kilitli bir makro yuvası içeriyor.");
        for(int i=0;i<draft.Keys.Length;i++)
        {
            if(live!=null && LedLocked(i) && !string.Equals(draft.Colors[i],live.Colors[i],StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Taslak kilitli bir tuşun rengini değiştiremez.");
            var key=draft.Keys[i];
            if(live!=null && (Locked(i) || key.Type==96 && Reserved(key.A)) && key!=live.Keys[i])
                throw new InvalidDataException("Taslak kilitli bir atamayı değiştiremez.");
            if(live==null && !Locked(i) && key.Type==96 && Reserved(key.A))
                throw new InvalidDataException("Kilitli bir makro başka bir tuşa atanamaz.");
        }
    }
}

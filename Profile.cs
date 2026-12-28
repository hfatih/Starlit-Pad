using System.IO;
using System.Text.Json;

namespace StarlitPad;

internal record Step(byte Type, bool Down, byte Code, int Delay)
{
    public string Label => Type switch
    {
        2 => Catalog.Keys.GetValueOrDefault(Code, $"Tuş {Code}"),
        3 => Code switch { 1=>"Sol tık", 2=>"Sağ tık", 4=>"Orta tık", 8=>"İleri", 16=>"Geri", _=>$"Fare {Code}" },
        4 => Code == 255 ? "Yukarı kaydır" : "Aşağı kaydır",
        _ => $"Kod {Type}/{Code}"
    };
}

internal record Binding(byte Type, byte A, byte B, byte C)
{
    public string Label => Type switch
    {
        32 => string.Join(" + ", Catalog.Mods.Where(x => (A & x.Key) != 0).Select(x => x.Value)
            .Append(Catalog.Keys.GetValueOrDefault(B, $"Kod {B}")).Where(s => s.Length > 0)),
        48 => Catalog.Media.GetValueOrDefault(A + B * 256, $"Medya {A + B * 256}"),
        16 => Catalog.MouseKeys.GetValueOrDefault(A,$"Fare {A}"),
        31 => Catalog.PadKeys.GetValueOrDefault(A,$"Cihaz {A}"),
        64 => Catalog.Power.GetValueOrDefault(A,$"Sistem {A}"),
        96 => C switch {0 when B>1=>$"M{A} × {B}",1=>$"M{A} · Basılı tut",2=>$"M{A} · Tuşla dur",3=>$"M{A} · Aç/kapat",_=>$"M{A}"},
        0 => "Boş", _ => $"Kod {Type:X2} {A:X2} {B:X2} {C:X2}"
    };
}

internal static class Catalog
{
    public static readonly string[] Modes = ["Kapalı", "Sabit", "Nefes", "Tepki", "Dalga", "Tuşa özel", "Şeritler (06)"];
    public static readonly Dictionary<int, string> Media = new() {
        [205]="Oynat / Duraklat", [181]="Sonraki parça", [182]="Önceki parça", [183]="Durdur",
        [226]="Sessize al", [233]="Ses artır", [234]="Ses azalt", [404]="Bu bilgisayar",
        [111]="Ekran parlaklığı +", [112]="Ekran parlaklığı −",
        [387]="Medya oynatıcı", [547]="Tarayıcı ana sayfası", [551]="Yenile", [550]="Yüklemeyi durdur",
        [549]="Tarayıcıda ileri", [548]="Tarayıcıda geri", [554]="Yer imleri", [545]="Web araması",
        [402]="Hesap makinesi", [394]="E-posta"
    };
    public static readonly Dictionary<byte,string> MouseKeys = new() {
        [1]="Sol tık", [2]="Sağ tık", [4]="Orta tık", [16]="İleri", [8]="Geri"
    };
    public static readonly Dictionary<byte,string> Power = new() {
        [1]="Güç düğmesi", [2]="Uyku", [4]="Uyandır"
    };
    // K12HUBN3 V101, 0x1F. Firmware 0x16FA dalları ve 0x0A yanıt alanları.
    public static readonly Dictionary<byte,string> PadKeys = new() {
        [0]="RGB aç / kapat", [1]="Sonraki efekt", [2]="Efekt hızı +", [3]="Efekt hızı −",
        [4]="Sonraki renk", [5]="RGB parlaklık +", [6]="RGB parlaklık −", [19]="Sonraki profil"
    };
    public static readonly Dictionary<byte,string> OtherPadKeys = new() {
        [0]="RGB aç / kapat", [3]="Sonraki efekt", [4]="Sonraki renk", [1]="RGB parlaklık +",
        [2]="RGB parlaklık −", [5]="Efekt hızı +", [6]="Efekt hızı −", [19]="Sonraki profil"
    };
    public static readonly Dictionary<byte,string> Shortcuts = new() {
        [4]="Tümünü seç", [6]="Kopyala", [25]="Yapıştır", [22]="Kaydet", [10]="Git", [29]="Geri al"
    };
    public static readonly Dictionary<byte,string> LocalShortcuts = new() {
        [75]="Önceki yerel profil", [78]="Sonraki yerel profil"
    };
    public static readonly Dictionary<int, string> Mods = new() {
        [1]="Ctrl", [2]="Shift", [4]="Alt", [8]="Win", [16]="Sağ Ctrl", [32]="Sağ Shift", [64]="Alt Gr", [128]="Sağ Win"
    };
    public static readonly Dictionary<byte, string> Keys = MakeKeys();
    public static readonly int[] Visible = [..Enumerable.Range(0,12), ..Enumerable.Range(16,9)];
    public static string Position(int id) => id < 16 ? $"Tuş {id + 1:00}" :
        $"Düğme {(id - 16) / 3 + 1} · {new[]{"Bas", "Sol", "Sağ"}[(id - 16) % 3]}";

    private static Dictionary<byte, string> MakeKeys()
    {
        var keys = new Dictionary<byte,string> { [0] = "" };
        void Range(int first, IEnumerable<string> names)
        {
            foreach (string name in names) keys.Add((byte)first++, name);
        }
        Range(4, "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890".Select(c=>c.ToString()));
        Range(40, ["Enter","Esc","Geri sil","Tab","Boşluk"]);
        Range(45, ["−","=","[","]","\\","ISO #",";", "'", "\u0060",",",".","/"]);
        keys[100]="ISO < >"; keys[101]="Menü";
        Range(57, ["Caps Lock"]);
        Range(58, Enumerable.Range(1,12).Select(i=>$"F{i}"));
        Range(70, ["PrtSc","Scroll Lock","Pause","Insert","Home","Page Up","Delete","End","Page Down",
            "Sağ","Sol","Aşağı","Yukarı","Num Lock","Num /","Num ×","Num −","Num +","Num Enter"]);
        Range(89, "1234567890.".Select(c=>$"Num {c}"));
        Range(104, Enumerable.Range(13,12).Select(i=>$"F{i}"));
        Range(224, Mods.Values);
        return keys;
    }
}

internal class Profile
{
    public string Model { get; init; } = "0819:D18A/101-v1";
    public required int Count { get; init; }
    public required int Active { get; init; }
    public required string Name { get; set; }
    public required Binding[] Keys { get; init; }
    public required List<Step>[] Macros { get; init; }
    public required int Mode { get; set; }
    public required int Brightness { get; set; }
    public required int Speed { get; set; }
    public bool? SingleColor { get; set; }
    public required byte[] Hsv { get; init; }
    public required string[] Colors { get; init; }

    internal PadModel Spec=>PadModel.From(Model);
    public int Steps => Macros.Sum(list=>list.Count);
    public IEnumerable<int> EmptyRefs => Spec.Targets.Where(i => Keys[i].Type == 96 && Macros[Keys[i].A].Count == 0);
    public void Validate()
    {
        var spec=Spec;
        if (Count is < 1 or > 6 || Active < 0 || Active >= Count
            || string.IsNullOrWhiteSpace(Name) || Name.Length > 42 || Name.Any(char.IsControl)
            || Keys?.Length!=spec.Slots || Keys.Any(k=> k is null || k.Type == 96 && k.A > 15)
            || Macros is not {Length:16} || Macros.Any(m=>m is null || m.Any(s=>s is null || s.Delay is <0 or >65535))
            || Steps > 1008 || Mode<0 || Mode>(spec.Main?6:5) || Brightness is <0 or >4 || Speed is <0 or >2
            || Hsv is not {Length:3} || Colors?.Length!=spec.Slots
            || Colors.Any(c=> c is not {Length:6} || !c.All(Uri.IsHexDigit)))
            throw new InvalidDataException("Taslak bu cihazla uyumlu değil veya eksik.");
    }
    public string Serialize()
    {
        Validate();
        return JsonSerializer.Serialize(this, new JsonSerializerOptions {IgnoreReadOnlyProperties = true, WriteIndented = true});
    }
    public static Profile Parse(string json)
    {
        var p = JsonSerializer.Deserialize<Profile>(json) ?? throw new InvalidDataException("Boş taslak.");
        p.Validate();
        return p;
    }
}

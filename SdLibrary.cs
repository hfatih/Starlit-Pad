using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace StarlitPad;

// Read only data entries from a local Electron archive. No script, firmware or updater is executed.
internal sealed class SdLibrary
{
    internal const string KnownFirmware="B451813740BB75F9E66F97E7304996FACB235F0C7ACAF18F613D3A59F6813D11";
    internal string Version {get;private set;}="";
    internal int Firmware {get;private set;}
    internal string Digest {get;private set;}="";
    internal Binding[][] Templates {get;private set;}=[];
    internal string Error {get;private set;}="";
    internal Dictionary<string,Dictionary<string,string>> Languages {get;}=[];
    private static readonly string LocalData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static string Installed=>Resolve(Path.Combine(LocalData,"Programs","SDTech Options","resources","app.asar"));
    internal static string Resolve(string installed)
    {
        if(File.Exists(installed)) return installed;
        try {
            var pointer=new FileInfo(Path.Combine(LocalData,"StarlitPad","SDTech.path"));
            if(pointer.Exists && pointer.Length<=4096) {
                string path=File.ReadAllText(pointer.FullName).Trim();
                if(Path.IsPathFullyQualified(path) && Path.GetPathRoot(path) is {Length:3} drive &&
                    char.IsAsciiLetter(drive[0]) && drive[1]==':' && new DriveInfo(drive).DriveType==DriveType.Fixed &&
                    Path.GetFileName(path).Equals("app.asar",StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                    return path;
            }
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException) { }
        return installed;
    }

    private sealed class Archive : IDisposable
    {
        private readonly FileStream file;
        private readonly JsonDocument header;
        private readonly long start;
        internal Archive(string path)
        {
            file=File.OpenRead(path);
            try {
                Span<byte> buffer=stackalloc byte[16];
                file.ReadExactly(buffer);
                int length=BitConverter.ToInt32(buffer[12..]);
                start=8L+BitConverter.ToUInt32(buffer[4..]);
                if(length is <16 or >4194304 || start<16+length || start>file.Length) throw new InvalidDataException();
                var bytes=new byte[length];
                file.ReadExactly(bytes);
                header=JsonDocument.Parse(bytes);
            } catch {file.Dispose();throw;}
        }
        internal byte[] Read(string path,int cap=65536)
        {
            var item=header.RootElement;
            foreach(string name in path.Split('/')) item=item.GetProperty("files").GetProperty(name);
            int length=item.GetProperty("size").GetInt32();
            if(length<1 || length>cap || !long.TryParse(item.GetProperty("offset").GetString(),out var offset)
                || offset<0 || offset>file.Length-start-length) throw new InvalidDataException();
            var bytes=new byte[length];
            file.Position=start+offset;
            file.ReadExactly(bytes);
            return bytes;
        }
        public void Dispose() {header.Dispose();file.Dispose();}
    }

    internal static Binding[][] DecodeLayouts(byte[] firmware)
    {
        if(firmware.Length!=32768 || Convert.ToHexString(SHA256.HashData(firmware))!=KnownFirmware ||
            !firmware.AsSpan(26688,768).SequenceEqual(firmware.AsSpan(27456,768)))
            throw new InvalidDataException("Tanımlı sürümle eşleşmeyen düzen tablosu.");
        return Enumerable.Range(0,6).Select(profile=>Enumerable.Range(0,25).Select(index=>{
            int pos=26688+128*profile+index*4;
            return new Binding(firmware[pos],firmware[pos+1],firmware[pos+2],firmware[pos+3]);
        }).ToArray()).ToArray();
    }
    internal static SdLibrary Inspect(string path)
    {
        var result=new SdLibrary();
        if(!File.Exists(path)) {result.Error="Yerel paket bulunamadı. Paket seç ile app.asar dosyasını açabilirsin.";return result;}
        try {
            using var archive=new Archive(path);
            using var pkg=JsonDocument.Parse(archive.Read("package.json"));
            string? version=pkg.RootElement.GetProperty("version").GetString();
            result.Version=System.Version.TryParse(version,out var parsed)?parsed.ToString():"?";
            using var updates=JsonDocument.Parse(archive.Read("src/update.json"));
            var item=updates.RootElement.GetProperty("0819_d18a");
            string? name=item.GetProperty("file").GetString();
            if(name==null || !Regex.IsMatch(name,@"\A[\w.-]{1,90}\.bin\z")) throw new InvalidDataException();
            result.Firmware=item.GetProperty("version").GetInt32();
            byte[] firmware=archive.Read("src/"+name,1048576);
            result.Digest=Convert.ToHexString(SHA256.HashData(firmware));
            if(result.Digest==KnownFirmware && result.Firmware==101)
                result.Templates=DecodeLayouts(firmware);
            if(result.Version=="1.0.3") result.ReadLabels(archive);
        } catch(Exception) {result.Error="SDTech paketi bu model için okunamadı.";}
        return result;
    }

    private void ReadLabels(Archive archive)
    {
        const string dir="src/_next/static/chunks/";
        (string Locale,string File)[] entries=[
            ("English","1249.8662295ccbac4a8e"),("简体中文","2234.eb2a29cb1366bae5"),
            ("Français","6564.4aec27cef83f2a8e"),("Español","4504.6305f0ed8831b95a"),
            ("Português","195.5d161d086699bb7b"),("Русский","4486.4d5affd1f3054a30"),
            ("Čeština","2943.ce35b9feac6f0999"),("日本語","9310.ce821429cbdb2eef"),
            ("한국어","1373.93162ce857af5cf3"),("العربية","3421.eab6768b62513656")];
        foreach(var entry in entries) {
            try {
                string chunk=Encoding.UTF8.GetString(archive.Read(dir+entry.File+".js",32768));
                int first=chunk.IndexOf("JSON.parse('",StringComparison.Ordinal),last=chunk.LastIndexOf("')",StringComparison.Ordinal);
                if(first<0 || last<=first+12) continue;
                string json=chunk[(first+12)..last].Replace("\\x","\\u00").Replace("\\'","'");
                var labels=JsonSerializer.Deserialize<Dictionary<string,string>>(json);
                if(labels!=null && labels.ContainsKey("60001")) Languages.Add(entry.Locale,labels);
            } catch(Exception) { /* A missing translation must not block the local version check. */ }
        }
    }
}

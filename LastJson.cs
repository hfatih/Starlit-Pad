using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace StarlitPad;

internal partial class Editor
{
    private static string LastPath(string folder,int index)=>Path.ChangeExtension(LocalFile(folder,index),".son");
    private static string Fingerprint(string json)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

    private static bool ProtectedFile(string path)=>
        File.Exists(Path.ChangeExtension(path,".bin")) || File.Exists(Path.ChangeExtension(path,".sha256")) ||
        Path.GetFullPath(path).StartsWith(BackupDirectory+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);

    private static bool ExternalProfile(string folder,string path)=>
        Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\") &&
        Path.GetExtension(path).Equals(".json",StringComparison.OrdinalIgnoreCase) &&
        !ProtectedFile(path) && !Enumerable.Range(0,6).Any(i=>
            string.Equals(Path.GetFullPath(path),LocalFile(folder,i),StringComparison.OrdinalIgnoreCase));

    // Her profil yalnız kendi JSON hedefini tutar. Kullanıcı tarafından sonradan değiştirilen dosyayı ezme.
    private static void RememberJson(string folder,int index,string file,string contents)
    {
        var pointer=LastPath(folder,index);
        Directory.CreateDirectory(folder);
        var temp=pointer+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllLines(temp,[file,Fingerprint(contents)]);
            File.Move(temp,pointer,true);
        } finally {if(File.Exists(temp)) File.Delete(temp);}
    }

    private void TrackJson(string path,string contents)
    {
        if(!Pad.Spec.Main || !ExternalProfile(ProfileFolder,path)) return;
        try {RememberJson(ProfileFolder,Pad.Active,path,contents);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
            status="Dosya işlemi tamamlandı. Son JSON hedefi kaydedilemedi.";
        }
    }

    private static void UpdateLastJson(string folder,Profile profile)
    {
        int index=profile.Active;
        var pointer=LastPath(folder,index);
        var file=Path.Combine(folder,$"StarlitPad-P{index+1}-Son.json");
        bool known=File.Exists(pointer);
        if(known) {
            if(new FileInfo(pointer).Length>65536) throw new InvalidDataException();
            var lines=File.ReadAllLines(pointer);
            if(lines.Length!=2 || !ExternalProfile(folder,lines[0])) throw new InvalidDataException();
            file=lines[0];
            var info=new FileInfo(file);
            if(!info.Exists || info.Length>524288 || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidDataException();
            var contents=File.ReadAllText(file);
            if(Fingerprint(contents)!=lines[1]) throw new InvalidDataException();
            var previous=Profile.Parse(contents);
            if(previous.Model!=profile.Model || previous.Active!=index) throw new InvalidDataException();
        } else if(ProtectedFile(file)) throw new InvalidDataException();
        StoreProfile(file,profile,known);
        RememberJson(folder,index,file,profile.Serialize());
    }
}

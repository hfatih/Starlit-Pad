using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private static string ProfileFolder=>Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"StarlitPad","Profiller","0819-D18A");
    private static string LocalFile(string folder,int index)
    {
        if(index is <0 or >5) throw new InvalidDataException("Geçersiz profil numarası.");
        return Path.Combine(folder,$"StarlitPad-P{index+1}.json");
    }
    private Profile CopyToProfile(int index)
    {
        if(!Pad.Spec.Main || index is <0 or >5) throw new InvalidDataException();
        Local.CheckDraft(Pad,live?.Profile);
        return new Profile {
            Model=Pad.Model,Count=6,Active=index,
            Name=Pad.Name==$"Profil {Pad.Active+1}"?$"Profil {index+1}":Pad.Name,
            Keys=[..Pad.Keys],Colors=[..Pad.Colors],Mode=Pad.Mode,Brightness=Pad.Brightness,
            Speed=Pad.Speed,SingleColor=Pad.SingleColor,Hsv=[..Pad.Hsv],
            Macros=Pad.Macros.Select(steps=>steps.ToList()).ToArray()
        };
    }
    private Profile ReadLocal(string folder,int index)
    {
        string path=LocalFile(folder,index);
        if(new FileInfo(path).Length>524288) throw new InvalidDataException();
        var draft=Profile.Parse(File.ReadAllText(path));
        if(!draft.Spec.Main || draft.Active!=index || draft.Count!=6) throw new InvalidDataException();
        foreach(int n in Local.LockedKeys) {
            draft.Keys[n-1]=Pad.Keys[n-1];
            if(Local.LedLocked(n-1)) draft.Colors[n-1]=Pad.Colors[n-1];
        }
        Local.CheckDraft(draft,live?.Profile);
        return draft;
    }
    private void StoreLocal(string folder,int index,bool overwrite)
    {
        StoreProfile(LocalFile(folder,index),CopyToProfile(index),overwrite);
    }
    private static void StoreProfile(string file,Profile profile,bool overwrite)
    {
        var json=profile.Serialize();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllText(temp,json);
            if(Profile.Parse(File.ReadAllText(temp)).Serialize()!=json) throw new IOException();
            File.Move(temp,file,overwrite);
            if(File.ReadAllText(file)!=json) throw new IOException("Dosya kayıttan sonra doğrulanamadı.");
        } finally {if(File.Exists(temp)) File.Delete(temp);}
    }
    private void SaveLocal(int index)
    {
        if(busy || !Pad.Spec.Main) return;
        bool exists=File.Exists(LocalFile(ProfileFolder,index));
        if(exists && MessageBox.Show(Owner!,$"Bilgisayardaki {index+1}. profilin üzerine kaydedilsin mi? Cihaz değişmez.",
            "Yerel profil",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        try {
            StoreLocal(ProfileFolder,index,exists);
            if(index==Pad.Active) dirty=false;
            status=$"Yerel profil {index+1} kaydedildi. Açık taslak ve cihaz profili değişmedi.";
        } catch {status="Yerel profil kaydedilemedi. Taslağın ve kilitli alanların uyumunu kontrol et.";}
        Render();
    }
    internal void ProfileShortcut(object sender,KeyEventArgs e)
    {
        if(e.Handled || e.IsRepeat || Keyboard.Modifiers!=ModifierKeys.Control ||
           Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBox or ComboBoxItem ||
           sender is not Window {IsActive:true}) return;
        e.Handled=OpenShortcut(e.Key,ProfileFolder);
    }
    private bool OpenShortcut(Key key,string folder)
    {
        if(busy || current==null || !Pad.Spec.Main || pendingInput!=null || measuring!=null ||
            dragging!=null || tab==9) return false;
        int target;
        if(key is >=Key.D1 and <=Key.D6) target=key-Key.D1;
        else if(key is Key.PageDown or Key.PageUp) {
            int step=key==Key.PageDown?1:-1;
            target=Enumerable.Range(1,5).Select(n=>(Pad.Active+step*n+6)%6)
                .FirstOrDefault(i=>File.Exists(LocalFile(folder,i)),-1);
        } else return false;

        if(target<0 || !File.Exists(LocalFile(folder,target))) {
            status=target<0?"Başka yerel profil yok. Profiller → Yerel profiller’den bir kayıt oluştur.":
                $"P{target+1} boş. Profiller → Yerel profiller’den buraya kaydedebilirsin.";
            Render();
            return true;
        }
        OpenLocal(target,folder);
        return true;
    }
    private void OpenLocal(int index,string? folder=null)
    {
        if(busy || !Pad.Spec.Main || !ConfirmDiscard()) return;
        try {
            var draft=ReadLocal(folder??ProfileFolder,index);
            Device.LockWrites();
            LoadProfile(draft,$"Bilgisayardaki profil {index+1} açıldı.");
            status=$"Yerel profil {index+1}   ·   "+(live==null?"Çevrimdışı":$"Cihazda profil {live.Profile.Active+1} etkin.");
        } catch {status="Yerel profil açılamadı. Taslak korundu.";}
        Render();
    }
    private StackPanel LocalProfiles()
    {
        var panel=Stack(Title("Yerel profiller"),Space(6),
            Hint("Ctrl + 1–6 ile bir kaydı aç. Ctrl + Page Up / Down, boş konumları atlayarak kayıtlar arasında geçer. USB profili değişmez."),Space(12),
            Text($"Taslak   ·   {Pad.Name}   /   P{Pad.Active+1}",14,Blue,true),Space(5),
            Text(live==null?"USB bağlı değil":$"Cihazda etkin   ·   P{live.Profile.Active+1}",13,Muted),Rule());
        for(int i=0;i<6;i++) {
            int id=i;
            string path=LocalFile(ProfileFolder,id);
            bool exists=File.Exists(path);
            string description="Boş";
            if(exists) {
                try {
                    var loaded=ReadLocal(ProfileFolder,id);
                    description=loaded.Name+"   ·   "+loaded.Steps+" adım";
                } catch {description="Dosya okunamadı";}
            }
            var label=Text($"P{i+1}  ·  Ctrl+{i+1}",12,Pad.Active==i?Blue:Ink,true,true);
            var open=ActionButton("Aç",()=>OpenLocal(id),White,Blue);
            open.IsEnabled=exists;
            var save=ActionButton("Buraya kaydet",()=>SaveLocal(id));
            open.Padding=save.Padding=new(10,7,10,7);
            panel.Children.Add(Stack(ArrangeParts(Row(open,Space(5),save),Dock.Right,label),Space(3),
                Text(description,12.5,Muted),Rule()));
        }
        panel.Children.Add(Hint("Cihaza kaydet, doğrulanan ayarları aynı numaralı yerel profile ve son JSON dosyasına yazar. Kayıtları paylaşırken dikkat et."));
        panel.Children.Add(Stack(Space(6),Text(ProfileFolder,11,Muted,false,true)));
        return panel;
    }
}

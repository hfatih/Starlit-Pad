using System.IO;
using System.Windows.Controls;

namespace StarlitPad;

internal partial class Editor
{
    private Func<bool>? pendingInput;
    private TextBlock? footerStatus;
    private bool CanSaveDirect=>MatchesProfile && !busy && replug==null;

    private void SaveStatus(string message)
    {
        status=message;
        if(footerStatus!=null) footerStatus.Text=message;
    }

    private bool FinishInput()
    {
        if(pendingInput==null || pendingInput()) return true;
        SaveStatus(colorPending?"Renk değerini kontrol et.":"Atama eksik veya geçersiz. Seçimi kontrol et.");
        return false;
    }

    private Batch? DirectChanges()
    {
        if(!CanSaveDirect) return null;
        if(colorPending && Pad.Mode==5 && Local.Locked(selected)) {
            SaveStatus("Korumalı tuşun rengi ayrı yazılır. Yalnız bu LED için renk yazma seçeneğini kullan.");
            return null;
        }
        if(!FinishInput()) return null;
        if(ShowStripes && stripePreview) {
            if(!PadEdit.StripeRecord(StripePreset)) {
                SaveStatus("Efekt 06 önayarı doğrulanamadı. Önizlemeyi kapatıp tekrar dene.");
                return null;
            }
            SelectEffect(6,true);
        }
        return PrepareBatch(Differences());
    }

    private void SaveVerifiedProfile(string folder,int skipped,int written=0)
    {
        int number=Pad.Active+1;
        try {
            var verified=Profile.Parse(live!.Profile.Serialize());
            verified.Name=Pad.Name;
            Local.CheckDraft(verified,live.Profile);
            StoreProfile(LocalFile(folder,verified.Active),verified,true);
            try {
                UpdateLastJson(folder,verified);
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException
                or ArgumentException or System.Text.Json.JsonException) {
                dirty=true;
                status=$"P{number} · Cihaz ve yerel profil güncel. Son JSON yazılamadı. Dosyaya kaydet ile hedef seç.";
                return;
            }
            dirty=skipped>0;
            string result=written==0?"Cihaz güncel.":$"{written} değişiklik cihaza yazıldı.";
            status=$"P{number} · {result} Yerel profil ve son JSON doğrulandı."+
                (skipped>0?$" {skipped} renk sadece düzenleyicide kaldı.":"");
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException) {
            dirty=true;
            status=$"P{number} · Cihaz doğrulandı. Yerel kayıt başarısız. Son JSON korunuyor.";
        }
    }

    private async Task SaveUnchangedProfile(Batch job)
    {
        busy=true;
        status="Cihazdaki profil doğrulanıyor…";
        Render();
        try {
            var currentImage=await Task.Run(Device.ReadStable);
            if(!job.Plan.Matches(currentImage)) {
                status="Cihaz ayarları değişti. Yerel profil korunuyor. Önce cihazı yeniden oku.";
                return;
            }
            SaveVerifiedProfile(ProfileFolder,job.Skipped);
        } catch(Exception) {
            status="Cihaz doğrulanamadı. Yerel profil korunuyor. Bağlantıyı kontrol et.";
        } finally {busy=false;Render();}
    }

    private async Task SaveToDevice()
    {
        try {
            if(DirectChanges() is not { } job) return;
            if(job.Plan.Changed) await ApplyBatch(job,false,true);
            else await SaveUnchangedProfile(job);
        } catch(Exception e) when(e is InvalidDataException or InvalidOperationException) {
            SaveStatus(e.Message);
        }
    }
}

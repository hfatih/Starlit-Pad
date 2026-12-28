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
        var job=PrepareBatch(Differences());
        if(job.Plan.Changed) return job;
        if(job.Skipped==0 && Pad.Serialize()==live!.Profile.Serialize()) dirty=false;
        SaveStatus(job.Skipped>0?"Korumalı veya etkin olmayan renkler toplu kaydedilemez.":"Cihaz zaten güncel.");
        return null;
    }

    private async Task SaveToDevice()
    {
        try {
            if(DirectChanges() is { } job) await ApplyBatch(job,false);
        } catch(Exception e) when(e is InvalidDataException or InvalidOperationException) {
            SaveStatus(e.Message);
        }
    }
}

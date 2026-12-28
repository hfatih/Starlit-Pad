using System.IO;
using System.Windows;
using System.Windows.Controls;
using static StarlitPad.Ui;

namespace StarlitPad;

internal partial class Editor
{
    private Button UndoButton() => ActionButton(undoEdit!.Slots.Length>1?"Toplu makro yazımını geri al":undoEdit.Slot is int slot ? $"M{slot} yazımını geri al":"RGB yazımını geri al",
        async()=>{ if(CanUndoEdit) await SendEdit(undoEdit!,true); });

    private StackPanel SaveControls(int? slot)
    {
        var area=Stack(Space(10));
        if(!MatchesProfile) {
            area.Children.Add(Hint(Pad.Spec.Main?"Yazmak için önce etkin profili cihazdan oku.":"Bu modelde USB yazımı kapalı. Taslağı bilgisayara kaydedebilirsin."));
            return area;
        }
        PadEdit Plan()=>slot is int m?PadEdit.Macro(live!,m,Pad.Macros[m]):PadEdit.Lighting(live!,Pad);
        var submit=Primary(slot is int id?$"M{id} makrosunu cihaza yaz":"RGB’yi cihaza yaz",async()=>{
            if(slot==null && colorPending) return;
            try {await SendEdit(Plan(),false);}
            catch(Exception e) {status=e.Message; Render();}
        });
        Button? single=null;
        if(slot==null && Device.Writable && Pad.Mode==5 && live!.Profile.Mode==5 &&
            selected>=0 && selected<Pad.Spec.Keys && !Local.LedLocked(selected)) {
            int led=selected;
            single=ActionButton($"Yalnız {Position(led)} rengini yaz",async()=>{
                if(colorPending || !Device.Writable || !MatchesProfile || selected!=led) return;
                try {await SendEdit(PadEdit.SingleLed(live!,Pad,led),false);}
                catch(Exception e) {status=e.Message;Render();}
            },White,Blue);
            single.Margin=new(0,0,0,6);
            area.Children.Add(single);
        }
        area.Children.Add(submit);
        if(Device.Writable && CanUndoEdit && undoEdit!.Slot==slot) {
            area.Children.Add(Space(6));
            area.Children.Add(UndoButton());
        }
        var info=Hint("");
        area.Children.Add(Space(5)); area.Children.Add(info);
        void Update() {
            if(single!=null) single.Visibility=Visibility.Collapsed;
            if(slot==null && colorPending) {
                info.Text="Üstteki Cihaza kaydet seçtiğin rengi de gönderir.";
                submit.IsEnabled=false;
                submit.Visibility=Visibility.Collapsed;
                return;
            }
            try {
                var edit=Plan();
                if(single!=null && Device.Writable && edit.OnlyLed==null &&
                    PadEdit.SingleLed(live!,Pad,selected).Changed) single.Visibility=Visibility.Visible;
                if(slot==null && edit.OnlyLed is int id) submit.Content=$"Yalnız {Position(id)} rengini yaz";
                submit.IsEnabled=Device.Writable && edit.Changed;
                submit.Visibility=Device.Writable && edit.Changed?Visibility.Visible:Visibility.Collapsed;
                info.Text=!edit.Changed?"Cihazla aynı":!Device.Writable?"Salt okuma açık. Değişiklik taslakta.":
                    slot is int m?$"Cihazda {live!.Profile.Macros[m].Count} adım · taslakta {Pad.Macros[m].Count} adım":
                    edit.Leds==0?"Genel ışık ayarı değişecek.":
                    $"{edit.Leds} tuş rengi"+(edit.Global?" ve genel ışık ayarı değişecek.":" değişecek.");
            } catch(Exception ex) when(ex is InvalidOperationException or InvalidDataException) {
                info.Text=ex.Message;
                submit.Visibility=Visibility.Collapsed;
                submit.IsEnabled=false;
            }
        }
        Update();
        if(slot!=null) refreshSteps=Update;
        else refreshLights=Update;
        return area;
    }
    private UIElement BatchMacros()
    {
        var panel=Stack(Rule(),Text("Makro değişiklikleri",16,Ink,true),Space(6));
        try {
            var plan=PadEdit.MacroSet(live!,Pad);
            if(!plan.Changed) return Space(0);
            string list=string.Join(", ",plan.Slots.Select(i=>$"M{i}"));
            panel.Children.Add(Text(list,14,Blue,true));
            panel.Children.Add(Space(7));
            if(!Device.Writable) panel.Children.Add(Hint("Bellek uygun. Salt okuma açık. Yalnız bu yuvalar değişebilir."));
            else panel.Children.Add(Primary("Değişen makroları yaz",async()=>await SendEdit(plan,false)));
        } catch(Exception e) when(e is InvalidOperationException or InvalidDataException) {
            panel.Children.Add(Notice(e.Message));
        }
        return panel;
    }
    private Action? refreshSteps;
    private async Task SendEdit(PadEdit edit,bool reverse)
    {
        if(!Device.Writable || busy || !MatchesProfile || !edit.Changed || !edit.Matches(live!)) return;
        var before=live!;
        string title=edit.Slots.Length>1?"Toplu makro":edit.Slot is int id?$"M{id}":"RGB";
        string detail;
        if(edit.Slots.Length>1) {
            detail=string.Join("\n",edit.Slots.Select(i=>{
                var used=Catalog.Visible.Where(k=>before.Profile.Keys[k].Type==96 && before.Profile.Keys[k].A==i)
                    .Select(Position);
                return $"M{i}   ·   "+(reverse?"Geri yükle":Pad.Macros[i].Count==0?"Boşalt":$"{Pad.Macros[i].Count} adım")
                    +"   ·   "+string.Join(", ",used.DefaultIfEmpty("Bağlı tuş yok"));
            }));
        } else if(edit.Slot is int slot) {
            var used=Catalog.Visible.Where(i=>before.Profile.Keys[i].Type==96 && before.Profile.Keys[i].A==slot)
                .Select(Position).ToArray();
            detail=(reverse?"Önceki içerik geri yüklenecek.":Pad.Macros[slot].Count==0?
                "Bu yuva boşaltılacak.":$"{Pad.Macros[slot].Count} adım yazılacak.")+
                "\nCihazda bağlı kontroller  ·  "+(used.Length==0?"Yok":string.Join(", ",used));
        } else {
            detail=edit.OnlyLed is int led?$"{Position(led)}   ·   #{before.Profile.Colors[led]} → #{edit.LedColor}\nYalnızca bu LED değişecek. Tuş ataması ve makrolar korunur.":
                (edit.Leds>0?$"{edit.Leds} tuşun rengi değişecek.":"")+
                (edit.Global?"\nGenel aydınlatma tüm pad’i etkiler.":"");
            if(!reverse && edit.Global) {
                detail+="\n"+Catalog.Modes[Pad.Mode];
                if(Pad.Mode==6) detail+="\nSDTech menüsünde gizli 06 önayarı gönderilecek. Güç kesintisi sonrası kalıcılık doğrulanmadı.";
                if(Pad.Mode!=0) detail+=$"   ·   Parlaklık {Pad.Brightness}/4";
            }
        }
        var msg=$"Profil {Pad.Active+1}   ·   {title}\n\n{detail}\n\n"+
            "Deneysel USB yazımı. Önce yedek alınacak, sonra cihazdan geri okunacak. İşlem sırasında profili değiştirme veya kabloyu çıkarma.\n\nDevam edilsin mi?";
        if(MessageBox.Show(Owner!,msg,reverse?"Yazmayı geri al":"Cihaza yaz",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        if(!Device.Writable || busy || !MatchesProfile || !ReferenceEquals(live,before) || !edit.Matches(before)) {
            status="Bağlantı veya etkin profil değişti. Yazma iptal edildi.";Render();return;
        }
        busy=true; status="Yedekleme ve USB doğrulaması sürüyor…"; Render();
        try {
            var result=await Task.Run(()=>edit.Apply(BackupDirectory));
            live=result with {Presets=edit.Global?result.Presets:before.Presets};
            undo=null;
            undoEdit=reverse?null:edit.Reverse();
            if(reverse) {
                var p=live.Profile;
                if(edit.Slots.Length>0) {
                    foreach(int m in edit.Slots)
                        if(!Local.Reserved(m) && Pad.Macros[m].SequenceEqual(before.Profile.Macros[m])) Pad.Macros[m]=[..p.Macros[m]];
                } else {
                    for(int i=0;i<12;i++)
                        if(!Local.LedLocked(i) && Pad.Colors[i]==before.Profile.Colors[i]) Pad.Colors[i]=p.Colors[i];
                    if(Pad.Mode==before.Profile.Mode) Pad.Mode=p.Mode;
                    if(Pad.Speed==before.Profile.Speed) Pad.Speed=p.Speed;
                    if(Pad.Brightness==before.Profile.Brightness) Pad.Brightness=p.Brightness;
                    if(Pad.SingleColor==before.Profile.SingleColor) Pad.SingleColor=p.SingleColor;
                    if(Pad.Hsv.SequenceEqual(before.Profile.Hsv)) p.Hsv.CopyTo(Pad.Hsv,0);
                }
                dirty=true;
            }
            status=$"{title}   ·   Yedek alındı ve cihazdan doğrulandı.";
        } catch(Exception ex) {
            DetachPad();
            status="İşlem sonrasında cihazı tekrar oku.";
            MessageBox.Show(Owner!,ex.Message+"\n\n"+status+"\n"+BackupDirectory,"Starlit Pad",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        finally {busy=false; Render();}
    }
}

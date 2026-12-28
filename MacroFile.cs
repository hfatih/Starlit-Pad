using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static StarlitPad.Ui;

namespace StarlitPad;

internal static class MacroFile
{
    // SDTech JSON'da fare/klavye/tekerlek türleri 1,2,3; cihazda sırasıyla 3,2,4.
    private static readonly byte[] Types = [0,3,2,4];

    public static List<Step>[] Read(string json)
    {
        using var content=JsonDocument.Parse(json);
        var array=content.RootElement;
        if(array.ValueKind!=JsonValueKind.Array || array.GetArrayLength()!=16)
            throw new InvalidDataException("Dosyada 16 makro yuvası olmalı.");
        var result=new List<Step>[16];
        int total=0;
        for(int i=0;i<16;i++)
        {
            var slot=array[i];
            if(slot.GetProperty("name").GetString()!=$"M{i}")
                throw new InvalidDataException("Makro yuva sırası uyuşmuyor.");
            result[i]=[];
            foreach(var row in slot.GetProperty("list").EnumerateArray())
            {
                int kind=row.GetProperty("type").GetInt32(), action=row.GetProperty("action").GetInt32();
                if(++total>1008 || kind is <1 or >3 || action is <1 or >2)
                    throw new InvalidDataException("Makro biçimi veya kapasitesi uyumsuz.");
                result[i].Add(new(Types[kind],action==1,row.GetProperty("code").GetByte(),
                    row.GetProperty("delay").GetUInt16()));
            }
        }
        return result;
    }
    public static string Write(List<Step>[] macros)
    {
        var json=JsonSerializer.Serialize(macros.Select((steps,i)=>new {
            name=$"M{i}", list=steps.Select(s=>new {name=s.Label,code=s.Code,
                type=Array.IndexOf(Types,s.Type),action=s.Down?1:2,delay=s.Delay})
        }),new JsonSerializerOptions {WriteIndented=true});
        var roundtrip=Read(json);
        if(macros.Where((steps,i)=>!steps.SequenceEqual(roundtrip[i])).Any())
            throw new InvalidDataException("Makrolar dosyaya kayıpsız aktarılamıyor.");
        return json;
    }
}

internal partial class Editor
{
    private void MergeSlots(List<Step>[] incoming,bool replace)
    {
        if(incoming.Length!=16 || Local.ReservedMacros.Any(i=>incoming[i].Count>0))
            throw new InvalidDataException("Makro dosyası yerel kilitlerle uyumsuz.");
        var indices=Enumerable.Range(0,16).Where(i=>!Local.Reserved(i) && (replace || incoming[i].Count!=0)).ToArray();
        if(Pad.Steps+indices.Sum(i=>incoming[i].Count-Pad.Macros[i].Count)>1008)
            throw new InvalidDataException("Birleşen makrolar 1.008 adım sınırını aşıyor.");
        foreach(int i in indices) Pad.Macros[i]=[..incoming[i]];
        macro=indices.FirstOrDefault(i=>incoming[i].Count>0,macro);
    }
    private void ImportMacros()
    {
        var open=new OpenFileDialog {Title="SDTech makro dosyası", Filter="SDTech makro dosyası|*macro*.json|Tüm JSON dosyaları|*.json",
            InitialDirectory=DraftFolder()};
        if(open.ShowDialog(Owner)!=true) return;
        try {
            if(new FileInfo(open.FileName).Length>512*1024) throw new InvalidDataException();
            var incoming=MacroFile.Read(File.ReadAllText(open.FileName));
            if(Local.ReservedMacros.Any(i=>incoming[i].Count>0)) {
                status="Dosyada kilitli bir yuvaya ait adımlar var. İçe aktarma iptal edildi.";
                Render();
                return;
            }
            int used=incoming.Count(x=>x.Count>0);

            int conflicts=incoming.Where((x,i)=>x.Count>0 && Pad.Macros[i].Count>0).Count();
            int cleared=incoming.Where((x,i)=>!Local.Reserved(i) && x.Count==0 && Pad.Macros[i].Count>0).Count();
            var message=$"Dosyada {used} dolu makro var. Taslakta {conflicts} dolu yuva değişecek.\n\n"+
                $"Evet   ·   Dosyayı olduğu gibi al. {cleared} yuva boşalacak.\nHayır   ·   Yalnız dolu yuvaları birleştir.\nİptal   ·   Taslağı koru.\n\nKilitli yuvalar ve cihaz değişmez.";
            var choice=MessageBox.Show(Owner!,message,"Makro al",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,
                MessageBoxResult.Cancel);
            if(choice==MessageBoxResult.Cancel) return;
            MergeSlots(incoming,choice==MessageBoxResult.Yes);
            Edited();
        }
        catch(InvalidDataException e) {status=e.Message;Render();}
        catch(Exception) {status="Makrolar alınamadı. SDTech biçiminde 16 yuvalı bir makro dosyası seç."; Render();}
    }
    private void ExportMacros()
    {
        var save=new SaveFileDialog {Filter="SDTech makro dosyası|*.json",FileName="macro.json"};
        if(save.ShowDialog(Owner)!=true) return;
        try {
            Local.CheckDraft(Pad,live?.Profile);
            var json=MacroFile.Write(Pad.Macros);
            File.WriteAllText(save.FileName,json);
            if(File.ReadAllText(save.FileName)!=json) throw new IOException();
            status="Yalnız makrolar dışarı aktarıldı. Cihaz ayarları değişmedi.";
        }
        catch(Exception) {status="SDTech dosyası kaydedilemedi.";}
        Render();
    }
}

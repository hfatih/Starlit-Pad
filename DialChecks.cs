using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace StarlitPad;

internal partial class Editor
{
    private static void TestDialInputs(PadImage sample)
    {
        static void Verify(bool ok,string label) {
            if(!ok) throw new InvalidDataException("Düğme testi · "+label);
        }
        static void Invalid(Action step) {
            try { step(); }
            catch(InvalidDataException) { return; }
            throw new InvalidDataException("Beklenmeyen düğme raporu kabul edildi.");
        }
        var raw=sample.Raw.ToArray();
        int[] codes=[183,551,550,547,549,548,387,554,545];
        for(int i=0;i<codes.Length;i++) new byte[]{48,(byte)codes[i],(byte)(codes[i]>>8),0}.CopyTo(raw,4*(16+i));
        var image=Device.ReadBackup(raw);
        var p=image.Profile;
        var editor=new Editor{directions=new DialChoice?[3]};
        editor.LoadDevice(image);
        var json=editor.Pad.Serialize();
        var run=new PressRun(p);
        Verify(run.Total==3 && !run.Finished,"Üç benzersiz merkez");
        Invalid(()=>run.Accept([1,183,0]));
        Invalid(()=>run.Accept([3,183]));
        Invalid(()=>run.Accept([3,39,2]));
        run.Accept([3,0,0]);run.Accept([3,183,0]);run.Accept([3,183,0]);
        Verify(run.Down==16 && run.Completed.Count==0,"Bırakma bekleniyor");
        Invalid(()=>run.Accept([3,35,2]));
        run.Accept([3,0,0]);
        Verify(run.Down==null && run.Completed.Count==0,"Karışık basış");
        var panel=new PressPanel(p,run,Ui.ActionButton("Kapat",null));
        panel.Start();
        foreach(int code in new[]{547,547,183,387}) {
            int id=16+Array.IndexOf(codes,code);
            run.Accept([3,(byte)code,(byte)(code>>8)]);
            Verify(run.Down==id && !run.Finished,"Merkez ve yüksek bayt");
            if(id==16) {
                panel.Update();editor.Content=panel.View;
                editor.CaptureTestView("BasmaTesti",466,440);
            }
            run.Accept([3,0,0]);
            Verify(run.Completed.Contains(id) && run.Down==null,"Bırakıldı");
        }
        Verify(run.Finished && run.Completed.SetEquals([16,19,22]),"Tekrarlanan basış");
        var invalid=Profile.Parse(json);
        invalid.Keys[0]=invalid.Keys[19];invalid.Keys[16]=new(32,0,4,0);
        Verify(new PressRun(invalid).Total==1 && !DialProbe.CanPress(invalid,17),"Belirsiz komutlar");
        int[] expected=[18,16,17,21,19,20,24,22,23];
        for(int n=0;n<3;n++) {
            int start=16+n*3;
            Verify(editor.DialIndex(start+1)==start+2 && editor.DialIndex(start+2)==start+1,"Fiziksel sıra");
            Verify(editor.Position(start+1).EndsWith("Sağ") && editor.Position(start+2).EndsWith("Sol"),"Yön etiketleri");
            editor.RememberDirections(image,n,DialProbe.Resolve(start,start+1,start+2));
        }
        editor.Results(image).Presses.UnionWith(run.Completed);
        editor.Results(image).Keys.UnionWith(Enumerable.Range(0,12).Where(i=>!editor.Local.Locked(i)));
        editor.Go(15);
        editor.CaptureTestView("SanalTestSonucu");
        editor.CaptureTestView("SanalTestDar",960,560);
        Verify(editor.Results(image).Count==21-editor.Local.LockedKeys.Length,"Oturum kapsamı");
        foreach(int id in expected) {
            editor.Go(15);
            editor.Measure(new Size(1320,864)); editor.Arrange(new Rect(0,0,1320,864));editor.UpdateLayout();
            var cells=Find<Button>(editor).Where(b=>b.ToolTip is string text && text.StartsWith("Düğme ")).ToArray();
            Verify(cells.Length==9,"Dokuz hücre");
            var cell=cells[Array.IndexOf(expected,id)];
            Verify(((TextBlock)cell.Content).Text==p.Keys[id].Label,"Hücre etiketi");
            cell.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Verify(editor.tab==0 && editor.selected==id && editor.Pad.Serialize()==json,"Hücre hedefi");
            editor.Measure(new Size(1320,864)); editor.Arrange(new Rect(0,0,1320,864));editor.UpdateLayout();
            var pad=Find<Button>(editor).Single(b=>Equals(b.ToolTip,editor.Position(id)+" · "+p.Keys[id].Label));
            editor.selected=0;
            pad.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Verify(editor.selected==id,"Pad hedefi");
            var bind=new Binding(32,1,6,0);
            var changed=WriteConfirmed(true,()=>WriteChecks.OneKey(image,editor.selected,bind));
            Verify(image.HasChange(changed,id,bind) && !Device.Writable,"Sanal tek atama ve adres");
        }
        editor.LoadDevice(sample);
        Verify(editor.testResults==null,"Ayar değişiminden sonra sayaçlar");
        editor.LoadDevice(image);editor.Results(image).Presses.Add(16);editor.DetachPad();
        Verify(editor.testResults==null,"Bağlantı kesilince sayaçlar");
        editor.LoadProfile(PadModel.From("0816:2478/101-v1").Empty(),"Diğer model");
        Verify(editor.DialIndex(17)==17 && !DialProbe.CanPress(editor.Pad,16),"Diğer modellerin yönleri");
    }
}

using System.IO;

namespace StarlitPad;

internal static class ModelChecks
{
    private static void Verify(bool ok,string title)
    {
        if(!ok) throw new InvalidDataException("Model testi · "+title);
    }
    internal static void Run()
    {
        Verify(PadModel.All.Select(m=>m.Id).Concat(PadModel.Other.Select(m=>m.Id)).Distinct().Count()==63,"Kimlikler");
        Verify(UsbTree.Describe(new byte[4]).Max==null,"Kesik USB yanıtı");
        byte[] invalid=new byte[25];
        invalid[12]=9;invalid[13]=2;invalid[14]=13;
        Verify(UsbTree.Describe(invalid).Max==null,"Sıfır uzunlukta alt tanımlayıcı");
        foreach(var model in PadModel.All) {
            var draft=model.Empty();
            Verify(Profile.Parse(draft.Serialize()).Model==draft.Model,model.Id);
            Verify(model.Targets.All(i=>i<model.Slots && model.RawIndex(model.RawIndex(i))==i),model.Id);
            int Reply(byte[] q,byte[] r) {
                int off=BitConverter.ToUInt16(q,4);
                r[1]=170;r[2]=q[2];r[3]=q[3];r[4]=q[4];r[5]=q[5];
                switch(q[2]) {
                    case 5:
                        r[3]=14;r[6]=1;
                        BitConverter.GetBytes(Convert.ToUInt16(model.Id[5..],16)).CopyTo(r,8);
                        r[10]=101;r[16]=6;r[18]=1;r[19]=1;break;
                    case 8:
                        for(int i=0;i<56 && off+i<model.Slots*4;i+=4) {
                            r[9+i]=32;r[11+i]=(byte)(4+(off+i)/4);
                        }
                        break;
                    case 19:
                        for(int i=0;i<56 && off+i<model.Slots*3;i++) r[9+i]=(byte)(off+i);
                        break;
                    case 10:r[3]=11;r[6]=1;r[8]=5;r[9]=3;r[10]=1;break;
                    case 12:break;
                    default:throw new IOException("Okuma dışında komut.");
                }
                return 65;
            }
            var read=Device.Snapshot(Reply,model);
            foreach(int i in model.Targets) {
                int raw=model.RawIndex(i);
                Verify(read.Profile.Keys[i].B==4+raw && read.Profile.Colors[i].StartsWith((raw*3).ToString("X2")),model.Id);
            }
            if(!model.Main) {
                try {PadEdit.Lighting(read,draft);throw new Exception("Başka modele RGB açıldı.");}
                catch(InvalidDataException){}
                try {SingleKey.Guard(read,read,0,new(32,0,44,0));throw new Exception("Başka modele yazma açıldı.");}
                catch(InvalidDataException){}
            }
        }
    }
}

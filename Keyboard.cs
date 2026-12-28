using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static StarlitPad.Ui;
using static StarlitPad.Catalog;

namespace StarlitPad;

internal partial class Editor
{
    private bool keyboardOpen;

    private static Binding KeyboardBinding(int code) => code switch {
        <0=>new Binding(32,(byte)-code,0,0),
        >255=>new Binding(48,(byte)(code-256),(byte)((code-256)>>8),0),
        _=>new Binding(32,0,(byte)code,0)
    };
    private UIElement VirtualKeyboard()
    {
        var keys=new Canvas{Width=1000,Height=278};
        void KeyAt(int code,double x,double y,double width=1,double height=1)
        {
            var value=KeyboardBinding(code);
            string name=code switch {
                42=>"Geri sil",57=>"Caps",70=>"Prt",71=>"Scr",72=>"Pau",73=>"Ins",74=>"Home",
                75=>"PgUp",76=>"Del",77=>"End",78=>"PgDn",79=>"→",80=>"←",81=>"↓",82=>"↑",
                83=>"Num",88=>"Ent",101=>"Menü",-16=>"Ctrl",-32=>"Shift",-64=>"Alt Gr",
                255=>"Fn",482=>"Sessiz",490=>"Ses −",489=>"Ses +",658=>"Hesap",
                >=84 and <=99=>value.Label.Replace("Num ",""),_=>value.Label
            };
            bool active=Pad.Keys[selected]==value;
            var button=ActionButton(name,()=>{
                if(!Local.Locked(selected) && SingleKey.Supported(value)) {
                    Pad.Keys[selected]=value;Edited();
                }
            },active?"#354329":White,active?Blue:Ink,active?"#8BAB4B":Line);
            button.Padding=new(0);button.FontSize=name.Length>=5?11:13;
            button.ToolTip=code==255?"Cihaz tek katmanlı. Fn için ikinci katman yok.":value.Label;
            button.IsEnabled=SingleKey.Supported(value);
            if(button.IsEnabled) EnableDrag(button,()=>value);
            At(keys,button,x*44+2,y*45+2,width*44-4,height*45-4);
        }
        void RowKeys(int row,double x,params int[] values) {
            foreach(int code in values) KeyAt(code,x++,row);
        }
        KeyAt(41,0,0);
        for(int group=0;group<3;group++) RowKeys(0,2+group*4.5,Enumerable.Range(58+group*4,4).ToArray());
        RowKeys(0,15.5,70,71,72);RowKeys(0,19,482,490,489,658);
        RowKeys(1,0,53,30,31,32,33,34,35,36,37,38,39,45,46);KeyAt(42,13,1,2);
        RowKeys(1,15.5,73,74,75);RowKeys(1,19,83,84,85,86);
        KeyAt(43,0,2,1.5); RowKeys(2,1.5,20,26,8,21,23,28,24,12,18,19,47,48);
        KeyAt(49,13.5,2,1.5); RowKeys(2,15.5,76,77,78);RowKeys(2,19,95,96,97);
        KeyAt(87,22,2,1,2);
        KeyAt(57,0,3,1.75); RowKeys(3,1.75,4,22,7,9,10,11,13,14,15,51,52);
        KeyAt(40,12.75,3,2.25);RowKeys(3,19,92,93,94);
        KeyAt(-2,0,4,2.25);RowKeys(4,2.25,29,27,6,25,5,17,16,54,55,56);
        KeyAt(-32,12.25,4,2.75);KeyAt(82,16.5,4);RowKeys(4,19,89,90,91);KeyAt(88,22,4,1,2);
        KeyAt(-1,0,5,1.25);KeyAt(-8,1.25,5,1.25);KeyAt(-4,2.5,5,1.25);KeyAt(44,3.75,5,6.25);
        KeyAt(-64,10,5,1.25);KeyAt(255,11.25,5,1.25);KeyAt(101,12.5,5,1.25);KeyAt(-16,13.75,5,1.25);
        RowKeys(5,15.5,80,81,79);KeyAt(98,19,5,2);KeyAt(99,21,5);
        keys.Width=1012;
        var text=Text("Tıkla veya pad’e sürükle. Semboller Windows klavye düzenine göre değişir.",12,Muted);
        text.TextAlignment=TextAlignment.Center;
        return new Border{Background=Paint("#14171B"),BorderBrush=Paint(Line),BorderThickness=new(0,1,0,0),
            Padding=new(13,9,13,7),Child=Stack(new Viewbox{Child=keys,MaxHeight=225},text)};
    }
}

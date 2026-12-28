using System.IO;

namespace StarlitPad;

// Geometry and dial order from the active V1 layouts, checked against the packaged USB descriptors.
// Names are short layout labels, not a manufacturer's retail part number.
internal sealed record PadModel(string Id,string Name,int Keys,int Columns,int Knobs,bool Swap)
{
    internal const string MainId="0819:D18A";
    public bool Main=>Id==MainId;
    public int Slots=>Knobs==0?Keys:16+Knobs*3;
    public int[] Targets {get;}=[..Enumerable.Range(0,Keys),..Enumerable.Range(16,Knobs*3)];
    public string Format=>Id+"/101-v1";
    public int RawIndex(int logical) => !Swap || logical<16?logical:
        ((logical-16)%3) switch {1=>logical+1,2=>logical-1,_=>logical};
    public static readonly PadModel[] All=[
        new("0816:246D","K3N1 SD",3,3,1,true),
        new("0816:246E","K4N1 SD",4,4,1,true),
        new("0816:246F","K6N1 SD",6,3,1,true),
        new("0816:2470","K8N1 SD",8,4,1,true),
        new("0816:2471","K9N2 SD",9,3,2,false),
        new("0816:2472","K10N2 SD",10,5,2,true),
        new("0816:2473","K12N2 SD",12,4,2,true),
        new("0816:2474","K15N2 SD",15,5,2,true),
        new("0816:2475","K16N3 SD",16,4,3,false),
        new("0816:2476","K16HUBN4 SD",16,4,4,true),
        new("0816:2477","K16HUBN2 SD",16,4,2,true),
        new("0816:2478","K12HUBN3 SD",12,4,3,true),
        new("0816:2479","K6HUBN2 SD",6,3,2,false),
        new("0817:D18A","K16HUBN4",16,4,4,false),
        new("0818:D18A","K16HUBN2",16,4,2,false),
        new("0819:D18A","K12HUBN3",12,4,3,false),
        new("6D7B:DCFA","K3N1",3,3,1,false),
        new("6D7C:DCFB","K4N1",4,4,1,false),
        new("6D7D:DCFC","K16N3",16,4,3,false),
        new("6D7E:DCFD","K15N2",15,5,2,false),
        new("6D7F:DCFE","K9N2",9,3,2,false),
        new("6D80:DC81","K6N1",6,3,1,false),
        new("6D81:DC82","K8N1",8,4,1,false),
        new("6D82:DC83","K10N2",10,5,2,false),
        new("6D83:DC84","K12N2",12,4,2,false),
        new("6D83:DC85","K12N0 SD",12,4,0,false),
        new("6D83:DCFA","K6HUBN2",6,3,2,false),
    ];
    public static readonly PadModel Primary=All.Single(m=>m.Main);
    public static PadModel From(string model)=>All.FirstOrDefault(m=>m.Format==model)
        ??throw new InvalidDataException("Model veya taslak sürümü desteklenmiyor.");

    public Profile Empty() => new(){
        Model=Format,Name=Name,Active=0,Count=1,
        Keys=Enumerable.Repeat(new Binding(0,0,0,0),Slots).ToArray(),
        Colors=Enumerable.Repeat("CBF760",Slots).ToArray(),Mode=5,Speed=1,Brightness=4,
        SingleColor=false,Hsv=[0,0,255],
        Macros=Enumerable.Range(0,16).Select(_=>new List<Step>()).ToArray()
    };

    internal record Reference(string Id,string Name,int Positions,int Lights);
    internal static readonly Reference[] Other=[
        new("05AC:021D","Rapture CHARLIE",68,19),
        new("05AC:021E","Klavye",68,17),
        new("05AC:024F","GAMEKB-SDV68",68,17),
        new("05AC:0250","Klavye",68,16),
        new("0816:021D","CIDOO-V21",23,9),
        new("0816:021F","SummerFest1",21,8),
        new("0816:024C","designer",22,0),
        new("0816:0600","Klavye",28,7),
        new("0816:0601","Klavye",9,7),
        new("0816:0605","keyboard8n1",11,0),
        new("0817:DCFB","K98",98,17),
        new("0818:DCFA","K104",105,18),
        new("0818:DCFB","K98",98,17),
        new("08A1:DCFC","K67_3M",67,17),
        new("08A3:1CFC","Y940",101,17),
        new("08A3:2CFC","AK107",107,17),
        new("08A5:DCFC","HC68_3M",68,17),
        new("08AE:DCFB","K87",87,17),
        new("342D:E451","Keychron K4 Pro ANSI RGB",100,0),
        new("342D:E453","Keychron K7 Pro ANSI RGB",68,0),
        new("68BD:DCFC","K104",108,18),
        new("6D02:DCFC","K98a",98,15),
        new("6D03:DCFC","AK163A",63,17),
        new("6D04:DCFC","AK187A",87,15),
        new("6D05:DCFC","AK161A",61,17),
        new("6D06:DCFC","AK187A",87,15),
        new("6D07:DCFC","AK168A",68,17),
        new("7DFA:DCFA","keyboard4n1",4,6),
        new("7DFA:DCFB","K2",2,6),
        new("7DFA:DCFC","K3",3,6),
        new("7DFA:DCFD","keyboard4n1",4,6),
        new("7DFA:DCFE","Klavye",35,6),
        new("7DFA:DCFF","F_12Key",12,8),
        new("7DFA:DDFC","K3",3,6),
        new("7DFA:DEFA","MK-STORM",106,17),
        new("9A9A:BABA","K104",107,6),
    ];
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QK;

class Fake : ILink {
    public byte[] matrix=new byte[12];
    public Profile p=Layout.Example();
    public bool allow,ignore;
    public List<byte[]> writes=new List<byte[]>();
    public byte[] Ask(params byte[] cmd){
        byte[] b=new byte[32];cmd.CopyTo(b,0);
        int k=b[1]*98+96+b[3];
        int offset=b[1]*256+b[2];
        switch(b[0]){
            case 1:b[2]=12;break;
            case 2:
                if(!cmd.SequenceEqual(new byte[]{2,3,0}))throw new Exception("VIA matrix request");
                matrix.CopyTo(b,3);break;
            case 17:b[1]=4;break;
            case 12:b[1]=16;break;
            case 13:b[1]=1;b[2]=66;break;
            case 18:
                for(int i=0;i<b[3];i+=2) {
                    int n=(offset+i)/2;
                    int code=p.Map[n/96*98+n%96];
                    b[4+i]=(byte)(code>>8);b[5+i]=(byte)code;
                }break;
            case 14:Array.Copy(p.Macros,offset,b,4,b[3]);break;
            case 20:b[4]=(byte)(p.Map[k]>>8);b[5]=(byte)p.Map[k];break;
            case 8:b[3]=p.Light[b[2]-1];if(b[2]==4)b[4]=p.Light[4];break;
            default:
                if(!allow)throw new Exception("Write before backup");
                writes.Add(cmd);
                if(ignore)break;
                switch(b[0]){
                    case 5:p.Map[b[1]*98+16*b[2]+b[3]]=256*b[4]+b[5];break;
                    case 21:p.Map[k]=256*b[4]+b[5];break;
                    case 7:p.Light[b[2]-1]=b[3];if(b[2]==4)p.Light[4]=b[4];break;
                    case 9:if(b[1]!=3)throw new Exception();break;
                    case 15:Array.Copy(b,4,p.Macros,offset,b[3]);break;
                    default:throw new Exception("Unexpected command");
                }break;
        }
        return b;
    }
}

class Tests {
    static int checks;
    public static void Check(bool condition,string why){
        if(!condition)throw new Exception(why);checks++;
    }
    static void Reject<T>(Action action) where T:Exception {
        try{action();}catch(T){checks++;return;}
        throw new Exception("Expected "+typeof(T).Name);
    }
    [STAThread]
    static void Main(){
        Check(Layout.Positions.Distinct().Count()==84,"matrix and encoder count");
        Check(Layout.Effects.Length==46,"effect count");
        Check(Codes.Name(57)=="Caps" && Codes.Name(0x5222)=="Fn 2","labels");
        var f=new Fake();var v=new Via(f);
        f.p.Light[0]=255;
        f.p.Map[281]=0x7c03;
        var a=v.Read();var b=a.Copy();
        Check(a.Same(f.p),"read");
        f.matrix[1]=1;
        Check(v.Pressed().SetEquals(new[]{0}),"Esc, not 8");
        f.matrix[1]=0;f.matrix[2]=1;
        Check(v.Pressed().SetEquals(new[]{24}),"digit 8");
        f.matrix=new byte[]{128,1,0,0,0,0,0,0,0,0,64,0};
        Check(v.Pressed().SetEquals(new[]{0,15,94}),"matrix order");
        foreach(int pos in Layout.Rows.SelectMany(row=>row)){
            f.matrix=new byte[12];
            int cell=pos/16*2+(pos%16<8?1:0);
            f.matrix[cell]=(byte)(1<<(pos%8));
            Check(v.Pressed().SetEquals(new[]{pos}),"matrix "+pos);
        }
        b.Map[98+46]=4;b.Map[97]=169;b.Map[292]=170;
        b.Light[1]=45;b.Light[3]=145;b.Light[4]=132;
        var macros=Macro.Split(b.Macros);
        macros[15]=Macro.Encode("Hello!{{{Ctrl+Shift+S}{Enter}");
        Check(Macro.Decode(macros[15])=="Hello!{{{Ctrl+Shift+S}{Enter}","macro roundtrip");
        Check(Macro.Encode("{Ctrl+C}").SequenceEqual(new byte[]{1,2,224,1,1,6,1,3,224}),"macro protocol");
        b.Macros=Macro.Pack(macros);
        macros[1]=new byte[307];
        Reject<InvalidDataException>(()=>Macro.Pack(macros));
        Reject<FormatException>(()=>Macro.Encode("текст"));
        Reject<FormatException>(()=>Macro.Encode("{Ctrl+Missing}"));
        b.Save("build/test.json");
        Check(Profile.Load("build/test.json",a).Same(b),"profile roundtrip");
        var bad=b.Copy();bad.Map[1]=0x7c00;
        Reject<InvalidDataException>(()=>bad.Validate(a));
        Reject<IOException>(()=>v.Apply(a,b,()=>{throw new IOException();}));
        f.p.Map[0]=4;
        Reject<IOException>(()=>v.Apply(a,b,()=>{throw new Exception();}));
        Check(f.writes.Count==0,"conflict and backup protection");
        f.p=a.Copy();
        Check(v.Apply(a,b,()=>f.allow=true).Same(b),"verified write");
        Check(f.writes.First().SequenceEqual(new byte[]{15,1,65,1,255}),"macro guard");
        Check(f.writes.Any(c=>c.SequenceEqual(new byte[]{5,1,2,14,0,4})),"physical Del");
        Check(f.writes.Any(c=>c.SequenceEqual(new byte[]{21,2,0,0,0,170})),"counterclockwise");
        Check(!f.writes.Any(c=>c[0]==7 && c[2]==1),"keep brightness");
        Check(f.writes.Last().SequenceEqual(new byte[]{9,3}),"lighting save");
        f.ignore=true;
        Reject<IOException>(()=>v.Apply(b,a,()=>{}));
        var app=new Application();
        new Studio(true).Exercise();
        Console.WriteLine("OK: "+checks+" checks");
    }
}
namespace QK {
public partial class Studio {
    static void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    public void Exercise(){
        var fake=new Fake();
        var link=new Via(fake);
        Click(caps[15]);
        var actions=(Canvas)body.Children.OfType<Border>().Last().Child;
        Click(actions.Children.OfType<Button>().Single(x=>(string)x.Content=="Print Screen"));
        Tests.Check(edit.Map[15]==70 && edit.Map[96]==170 && edit.Map[97]==169,"press only");
        Click(body.Children.OfType<Button>().Single(x=>x.Content.ToString().Contains("Влево")));
        actions=(Canvas)body.Children.OfType<Border>().Last().Child;
        Click(actions.Children.OfType<Button>().Single(x=>(string)x.Content=="Пред. трек"));
        Click(body.Children.OfType<Button>().Single(x=>x.Content.ToString().Contains("Вправо")));
        actions=(Canvas)body.Children.OfType<Border>().Last().Child;
        Click(actions.Children.OfType<Button>().Single(x=>(string)x.Content=="След. трек"));
        Tests.Check(ChangesList().Count==3,"confirmation entries");
        link.Apply(original,edit,()=>fake.allow=true);
        Tests.Check(fake.writes.Count==3,"independent encoder writes");
        Tests.Check(fake.writes[0].SequenceEqual(new byte[]{5,0,0,15,0,70}),"knob print screen");
        Tests.Check(fake.writes[1].SequenceEqual(new byte[]{21,0,0,0,0,172}),"knob previous");
        Tests.Check(fake.writes[2].SequenceEqual(new byte[]{21,0,0,1,0,171}),"knob next");
        Click(caps[46]);Tests.Check(selected==46,"key selection");
        var side=(Canvas)((System.Windows.Controls.Border)body.Children[body.Children.Count-1]).Child;
        var scroll=side.Children.OfType<ScrollViewer>().Single();
        Click(((WrapPanel)scroll.Content).Children.OfType<Button>().First());
        Tests.Check(edit.Map[46]==4 && original.Map[46]==76,"map edit");
        Switch(1);side=(Canvas)body.Children.OfType<Border>().Last().Child;
        side.Children.OfType<Slider>().First().Value=42;
        Tests.Check(edit.Light[0]==42,"slider change");
        var text=side.Children.OfType<TextBox>().ToArray();
        text[0].Text="#3D9AF4";
        Tests.Check(Hex(Requested())=="#3D9AF4" && text[1].Text=="61" && text[2].Text=="154" && text[3].Text=="244","24-bit hex");
        text[1].Text="255";text[2].Text="0";text[3].Text="0";
        Tests.Check(text[0].Text=="#FF0000" && edit.Light[3]==0 && edit.Light[4]==255,"RGB fields");
        text[0].Text="#FFFFFF";Tests.Check(edit.Light[0]==255 && edit.Light[4]==0,"white");
        text[0].Text="#000000";Tests.Check(edit.Light[0]==0,"black");
        text[0].Text="#A120FE";PickEffect(13);
        Tests.Check(Hex(Requested())=="#A120FE","preserve precise RGB while switching effects");
        PickEffect(0);Tests.Check(rememberMode==13,"remember mode");
        PickEffect(rememberMode);
        for(int i=0;i<46;i++){
            edit.Light[1]=(byte)i;
            phase=.87;Pulse(15);PaintLight();
            Tests.Check(caps[15].Background is SolidColorBrush,"effect "+i);
        }
        var draft=edit.Copy();
        link.Apply(fake.p.Copy(),draft,()=>{});
        Tests.Check(fake.writes.Any(w=>w.SequenceEqual(new byte[]{7,3,4,draft.Light[3],draft.Light[4]})),"RGB VIA");
        Switch(2);
        var panel=(Canvas)body.Children.OfType<Border>().Last().Child;
        panel.Children.OfType<TextBox>().Single().Text="{Ctrl+V}";
        Click(panel.Children.OfType<Button>().First(x=>(string)x.Content=="В черновик"));
        Tests.Check(Macro.Decode(Macro.Split(edit.Macros)[0])=="{Ctrl+V}","edit macro");
        Switch(3);Tests.Check(caps.Count==82,"test page");
    }
}
}

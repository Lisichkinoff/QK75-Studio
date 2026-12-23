using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace QK {
public partial class Studio {
    static byte ByteValue(double v){return (byte)Math.Max(0,Math.Min(255,Math.Round(v)));}
    static string Percent(int value){return Math.Round(value*100.0/255)+"%";}
    static string Hex(Color c){return "#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");}
    static Color Hsv(double hue,double sat,double val) {
        double h=(hue-256*Math.Floor(hue/256))*6/256, s=Math.Max(0,Math.Min(1,sat/255));
        double c=val*s,x=c*(1-Math.Abs(h%2-1)),m=val-c;
        byte hi=ByteValue(val),mid=ByteValue(x+m),lo=ByteValue(m);
        switch((int)h){
            case 0:return Color.FromRgb(hi,mid,lo);
            case 1:return Color.FromRgb(mid,hi,lo);
            case 2:return Color.FromRgb(lo,hi,mid);
            case 3:return Color.FromRgb(lo,mid,hi);
            case 4:return Color.FromRgb(mid,lo,hi);
            default:return Color.FromRgb(hi,lo,mid);
        }
    }
    static Color LightColor(byte[] a){return Hsv(a[3],a[4],a[0]);}
    static void SetColor(Color c,byte[] a){
        int max=Math.Max(c.R,Math.Max(c.G,c.B)),min=Math.Min(c.R,Math.Min(c.G,c.B));
        double d=max-min;
        if(d>0){
            double h=max==c.R?(c.G-c.B)/d:max==c.G?2+(c.B-c.R)/d:4+(c.R-c.G)/d;
            a[3]=(byte)((int)Math.Round((h+6)*256/6)%256);
        }
        a[4]=max==0?(byte)0:ByteValue(d*255/max);
        a[0]=(byte)max;
    }
    static BitmapSource disc;
    static BitmapSource ColorDisc(){
        if(disc!=null)return disc;
        const int n=480;
        var pixels=new byte[n*n*4];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            double dx=(x+.5-n/2)/(n/2),dy=(y+.5-n/2)/(n/2),r=Math.Sqrt(dx*dx+dy*dy);
            if(r>1)continue;
            var c=Hsv(Math.Atan2(dy,dx)*128/Math.PI,r*255,255);
            int i=(n*y+x)*4;
            pixels[i]=c.B;pixels[i+1]=c.G;pixels[i+2]=c.R;pixels[i+3]=ByteValue((1-r)*n/2*255);
        }
        disc=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,pixels,n*4);disc.Freeze();return disc;
    }
    int rememberMode=1;
    bool paused;
    Color exact;
    byte[] exactSource;
    byte[] exactState;
    Color Requested(){
        var a=edit.Light;
        return exactSource==a && a[0]==exactState[0] && a[3]==exactState[3] && a[4]==exactState[4]?exact:LightColor(a);
    }
    void PickEffect(int effect){
        if(edit.Light[1]>0 && edit.Light[1]<46)rememberMode=edit.Light[1];
        edit.Light[1]=(byte)effect;phase=0;paused=false;Draw();
    }
    void EffectsMenu(){
        var panel=new Canvas();
        Place(panel,T("Эффекты подсветки",24,Ink,true),26,20);
        var search=Place(panel,Entry(""),358,21,286,38);
        Place(panel,T("Поиск",13,Muted),307,31);
        var list=new WrapPanel{Width=636};
        var scroll=Place(panel,new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},25,83,650,423);
        Window window=null;
        Action fill=()=>{
            list.Children.Clear();
            for(int i=0;i<Layout.Effects.Length;i++){
                string name=Layout.Effects[i];
                if(name.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                int id=i;
                bool selected=edit.Light[1]==id;
                var b=B("",()=>{window.DialogResult=true;PickEffect(id);},selected?Orange:Sub);
                b.Content=T(name,14,selected?Bg:Ink,true);b.Width=204;b.Height=51;b.Padding=new Thickness(10,0,10,0);
                b.Margin=new Thickness(0,0,8,8);
                list.Children.Add(b);
            }
            if(list.Children.Count==0)list.Children.Add(T("Нет совпадений",15,Muted));
            scroll.ScrollToTop();
        };
        search.TextChanged+=(s,e)=>fill();fill();
        Place(panel,B("×",()=>window.DialogResult=false,Card,Muted,25),651,17,40,40);
        Modal(Surface(panel,700,535),700,535,d=>window=d);
    }
    void Lighting() {
        var a=edit.Light;
        int mode=a[1];
        bool on=mode>0;
        bool canColor=on && mode!=24 && mode!=28 && mode!=29 && mode!=32;
        bool dynamic=mode>=5;
        Head("Подсветка",mode>=31 && mode<=41?"Нажимай клавиши на схеме, чтобы увидеть пример отклика.":"Предпросмотр на экране. Клавиатура изменится после применения.");
        Place(body,B(on?"●   Вкл.":"○   Выкл.",()=>PickEffect(on?0:rememberMode),on?"#203831":Sub,on?Mint:Muted),426,2,100,40);
        Place(body,B((mode<46?Layout.Effects[mode]:"Другой эффект")+"      ▾",EffectsMenu,Sub,Ink,14),538,2,298,40);
        Place(body,T("Палитра",15,Ink,true),1,482);
        var side=Side("Цвет RGB");
        Place(side,B("↶",()=>{edit.Light=(byte[])original.Light.Clone();Draw();},Sub,Ink,19),252,15,48,36).ToolTip="Вернуть исходную подсветку";
        const int size=220;
        var wheel=Place(side,new Canvas{Background=Brushes.Transparent,Cursor=Cursors.Cross},51,61,size,size);
        Place(wheel,new Image{Source=ColorDisc()},0,0,size,size);
        var ring=Place(wheel,new Ellipse{Stroke=Brushes.Black,StrokeThickness=4,IsHitTestVisible=false},0,0,17,17);
        var marker=Place(wheel,new Ellipse{Stroke=Brushes.White,StrokeThickness=2,IsHitTestVisible=false},0,0,17,17);
        var swatch=Place(side,Box(null,Bg,0,8),22,306,39,39);
        var fields=new TextBox[4];
        var names=new[]{"HEX","R","G","B"};
        int[] left={68,172,216,260};
        for(int i=0;i<4;i++){
            Place(side,T(names[i],11,Muted,true),left[i]+2,288);
            fields[i]=Place(side,Entry(""),left[i],306,i==0?97:40,39);
            fields[i].FontSize=14;fields[i].TextAlignment=TextAlignment.Center;
            fields[i].Padding=new Thickness(0);fields[i].MaxLength=i==0?7:3;
        }
        var values=new TextBlock[2];
        var sliders=new Slider[2];
        for(int i=0;i<2;i++){
            int y=367+68*i;
            Place(side,T(i==0?"Яркость":"Скорость",14,Muted,true),22,y);
            values[i]=Place(side,T("",14,Ink,true),240,y,58);values[i].TextAlignment=TextAlignment.Right;
            sliders[i]=Place(side,new Slider{Maximum=255,TickFrequency=1,IsSnapToTickEnabled=true,
                IsMoveToPointEnabled=true,IsEnabled=i==0?on:on && mode!=1,Cursor=Cursors.Hand},20,y+19,282,30);
        }
        var caption=Place(side,T("",12,Muted),22,496,278,47);
        bool updating=false;
        Action<TextBox> refresh=active=>{
            updating=true;
            var c=Requested();
            string[] strings={Hex(c),c.R.ToString(),c.G.ToString(),c.B.ToString()};
            for(int i=0;i<4;i++)if(fields[i]!=active)fields[i].Text=strings[i];
            swatch.Background=new SolidColorBrush(c);
            swatch.ToolTip="Цвет VIA  "+Hex(LightColor(a));
            double angle=a[3]*Math.PI/128,r=a[4]*size/(2.0*255);
            foreach(var m in new[]{marker,ring}){
                Canvas.SetLeft(m,size/2+Math.Cos(angle)*r-8.5);
                Canvas.SetTop(m,size/2+Math.Sin(angle)*r-8.5);
            }
            for(int i=0;i<2;i++){
                byte value=i==0?a[0]:a[2];
                sliders[i].Value=value;values[i].Text=Percent(value);
            }
            caption.Text=!on?"Подсветка выключена.":!canColor?"Этот эффект сам выбирает цвета.":
                c!=LightColor(a)?"Ближайший цвет VIA   "+Hex(LightColor(a)):"16 777 216 цветов   /   RGB 24 бит";
            updating=false;PaintLight();State();
        };
        Action<Color,TextBox> set=(c,active)=>{
            SetColor(c,a);exactSource=a;exact=c;exactState=(byte[])a.Clone();refresh(active);
        };
        foreach(var field in fields){
            var box=field;box.IsEnabled=canColor;
            box.GotKeyboardFocus+=(s,e)=>box.SelectAll();
            box.TextChanged+=(s,e)=>{
                if(updating)return;
                bool ok=false;
                if(box==fields[0]){
                    string raw=box.Text.Trim().TrimStart('#');
                    int n;
                    if(raw.Length==6 && int.TryParse(raw,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out n)){
                        set(Color.FromRgb((byte)(n>>16),(byte)(n>>8),(byte)n),box);ok=true;
                    }
                } else {
                    byte red,green,blue;
                    if(byte.TryParse(fields[1].Text,out red) && byte.TryParse(fields[2].Text,out green) && byte.TryParse(fields[3].Text,out blue)){
                        set(Color.FromRgb(red,green,blue),box);ok=true;
                    }
                }
                box.BorderBrush=Paint(ok?Line:Orange);
                if(!ok)caption.Text="Введи #RRGGBB или числа от 0 до 255.";
            };
            box.LostKeyboardFocus+=(s,e)=>{box.BorderBrush=Paint(Line);refresh(null);};
            box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){System.Windows.Input.Keyboard.ClearFocus();e.Handled=true;}};
        }
        wheel.IsEnabled=canColor;wheel.Opacity=canColor?1:.36;
        Action<Point> pick=p=>{
            double x=p.X-size/2,y=p.Y-size/2;
            a[3]=(byte)((int)Math.Round(Math.Atan2(y,x)*128/Math.PI+256)%256);
            a[4]=ByteValue(Math.Sqrt(x*x+y*y)*510/size);
            exactSource=null;refresh(null);
        };
        wheel.MouseLeftButtonDown+=(s,e)=>{System.Windows.Input.Keyboard.ClearFocus();wheel.CaptureMouse();pick(e.GetPosition(wheel));};
        wheel.MouseMove+=(s,e)=>{if(wheel.IsMouseCaptured)pick(e.GetPosition(wheel));};
        wheel.MouseLeftButtonUp+=(s,e)=>wheel.ReleaseMouseCapture();
        sliders[0].ValueChanged+=(s,e)=>{if(!updating){a[0]=(byte)sliders[0].Value;exactSource=null;refresh(null);}};
        sliders[1].ValueChanged+=(s,e)=>{if(!updating){a[2]=(byte)sliders[1].Value;refresh(null);}};
        for(int i=0;i<12;i++){
            int hue=i*256/11;
            string hex=i==11?"#FFFFFF":Hex(Hsv(hue,235,255));
            var b=Place(body,B("",()=>{a[3]=(byte)hue;a[4]=(byte)(hue>=256?0:235);exactSource=null;refresh(null);},hex),92+38*i,477,29,29);
            b.Tag=new CornerRadius(15);b.IsEnabled=canColor;b.ToolTip=hex;
        }
        Place(body,B("Один цвет",()=>PickEffect(1)),564,472,121,39);
        Place(body,B(paused?"▷   Продолжить":"Ⅱ   Пауза",()=>{paused=!paused;Draw();}),694,472,142,39).IsEnabled=dynamic;
        Place(body,T("Эффекты на схеме приблизительные. Для точного выбора базового цвета используй режим «Один цвет».",14,Muted),0,529,835);
        refresh(null);
        if(dynamic && !paused && !preview)animation.Start();
    }
}
}

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace QK {
public partial class Studio {
    readonly DispatcherTimer animation=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
    double phase;
    struct Hit {public double x,y,time;}
    readonly List<Hit> hits=new List<Hit>();
    static double X(Button key){return (Canvas.GetLeft(key)+key.Width/2-419)/50;}
    static double Y(Button key){return (Canvas.GetTop(key)+key.Height/2-175)/50;}
    void Pulse(int id){
        if(edit.Light[1]<31 || edit.Light[1]>41)return;
        if(hits.Count>=8)hits.RemoveAt(0);
        hits.Add(new Hit{x=X(caps[id]),y=Y(caps[id]),time=phase});PaintLight();
    }
    void PaintLight(){
        if(tab!=1)return;
        var a=edit.Light;
        int mode=a[1];
        hits.RemoveAll(hit=>phase-hit.time>3);
        foreach(var pair in caps){
            var b=pair.Value;
            Color c=EffectColor(mode,pair.Key,X(b),Y(b),a);
            b.Background=new SolidColorBrush(c);
            b.Foreground=(c.R*299+c.G*587+c.B*114)>143000?Brushes.Black:Brushes.White;
            b.BorderBrush=Brushes.Black;
        }
    }
    static double Wave(double z){return .5+.5*Math.Sin(z);}
    static double Frac(double x){return x-Math.Floor(x);}
    static double Peak(double x){return Math.Max(0,1-Math.Abs(x));}
    Color EffectColor(int mode,int id,double x,double y,byte[] a){
        if(mode==0 || a[0]==0)return Color.FromRgb(37,40,47);
        double h=a[3],s=a[4],v=a[0],t=phase*3;
        double radius=Math.Sqrt(x*x+y*y),angle=Math.Atan2(y,x);
        double seed=Frac(Math.Sin(id*431.47+2)*43759);
        double wave=0;
        switch(mode){
            case 2:if(Layout.Width(id)>1 || id<16)h+=a[2];break;
            case 3:h+=(y+3)*a[2]/6;break;
            case 4:h+=(x+8)*a[2]/16;break;
            case 5:v*=.08+.92*Wave(t);break;
            case 6:case 7:case 8:case 9:case 10:case 11:
                wave=Wave((mode<8?x*.65:mode<10?angle*3:radius-angle*2)-t);
                if(mode%2==0)s*=wave;else v*=wave;
                break;
            case 12:h+=t*29;break;
            case 13:h+=x*16-t*27;break;
            case 14:h+=y*31-t*27;break;
            case 15:h+=radius*28+t*29;break;
            case 16:h+=Math.Abs(radius-4)*43+t*29;break;
            case 17:h+=(x+Math.Abs(y))*21-t*30;break;
            case 18:h+=angle*82-t*34;break;
            case 19:h+=angle*41+radius*19-t*35;break;
            case 20:case 21:case 22:
                if(mode>20)h+=angle*41+t*25;
                v*=.08+.92*Math.Pow(Wave(angle*(mode==22?4:2)-t*2),3);break;
            case 23:h+=radius*21-t*21;v*=Wave(Math.Cos(angle*6)*2-radius+t);break;
            case 24:case 25:
                h+=seed*(mode==24?65:255);v*=Math.Pow(1-Frac(seed*149+phase),3);break;
            case 26:h+=Wave(t)*47;break;
            case 27:h+=Math.Sin(t+x*.23)*46;break;
            case 28:h+=x*7+Math.Sin(t+y)*43;break;
            case 29:h+=Math.Floor(x-t)*23;v*=Wave(x*1.6-t*2+y*2);break;
            case 30:h=89;s=245;v*=Math.Pow(1-Frac(t*.31-y*.13+Math.Sin(Math.Round(x)*82)),3);break;
            case 31:case 32:case 33:case 34:case 35:case 36:case 37:case 38:case 39:case 40:case 41:
                double strength=0;
                bool multi=mode>=33 && mode%2==1;
                for(int i=hits.Count-1;i>=0;i--){
                    double dx=Math.Abs(x-hits[i].x),dy=Math.Abs(y-hits[i].y),age=phase-hits[i].time;
                    double dist=Math.Sqrt(dx*dx+dy*dy);
                    double k=mode==31?Peak(dist*2):mode<=33?Peak(dist/3):
                        mode<=35?Peak(Math.Min(dx,dy)*2)*Peak(dist/6):
                        mode<=37?Peak(Math.Min(dx,dy))*Peak(dist-age*6):Peak((dist-age*6)/1.6);
                    strength=Math.Max(strength,k*Peak(age/2));
                    if(!multi)break;
                }
                if(mode==38 || mode==39)h+=strength*110;
                v*=.09+.91*strength;break;
            case 42:case 43:case 44:
                if(mode==43 && seed>.5)h+=90;
                if(mode==44 && seed>.5)s*=.25;
                v*=.03+.97*Math.Pow(Wave(t*(.4+seed)+seed*70),9);break;
            case 45:h+=Math.Sin(y*.8+x*.4+t)*23;v*=.35+.65*Wave(x*.8+Math.Sin(y+t)-t);break;
        }
        return Hsv(h,s,v);
    }
}
}

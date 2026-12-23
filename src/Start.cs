using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QK {
public partial class Studio {
    [STAThread]
    public static void Main(string[] args) {
        try {
            var app=new Application();
            bool demo=args.Length==1 && args[0]=="--preview";
            var studio=new Studio(demo);
            if(demo){
                for(int i=0;i<5;i++){
                    if(i==4){
                        studio.edit.Map[15]=70;
                        studio.edit.Map[96]=172;
                        studio.edit.Map[97]=171;
                        studio.Switch(0);
                        var dim=Box(null,"#AA000000",0,0);
                        Place(studio.frame,dim,0,0,1240,764);
                        Place(studio.frame,studio.WriteCard(()=>{},()=>{}),340,188);
                    }else studio.Switch(i);
                    var root=studio.frame;
                    root.Measure(new Size(1240,764));
                    root.Arrange(new Rect(0,0,1240,764));
                    root.UpdateLayout();
                    var bitmap=new RenderTargetBitmap(1240,764,96,96,PixelFormats.Pbgra32);
                    bitmap.Render(root);
                    var file=new PngBitmapEncoder();
                    file.Frames.Add(BitmapFrame.Create(bitmap));
                    using(var output=File.Create("build/view"+i+".png"))file.Save(output);
                }
            } else app.Run(studio);
        } catch(Exception ex){
            if(args.Length>0)throw;
            MessageBox.Show(ex.Message,"QK75 Studio");
        }
    }
}
}

using System;
using System.Windows;
using System.Windows.Threading;

namespace QK {
public partial class Studio {
    // Explicit, read-only integration test. Never export real macro data.
    public void ReadOnlyCheck(){
        Dispatcher.BeginInvoke(new Action(Connect));
        var done=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        done.Tick+=(s,e)=>{
            if(busy)return;
            done.Stop();
            try{
                if(device==null)throw new Exception(message.Text);
                if(!device.Read().Same(original))throw new Exception("Unstable profile");
                edit.Validate(Layout.Example());
                for(int l=0;l<4;l++){layer=l;Switch(0);}
                Switch(1);Switch(2);
                device.Pressed();
                Console.WriteLine("OK: USB profile read twice, model validated, matrix query accepted, editors loaded.");
                Application.Current.Shutdown(0);
            }catch(Exception ex){
                Console.WriteLine(ex.Message);Application.Current.Shutdown(1);
            }finally{Disconnect();}
        };
        done.Start();
    }
}
public class UsbCheck{
    [STAThread]
    public static int Main(){
        var app=new Application();
        var studio=new Studio(true);
        studio.ReadOnlyCheck();
        return app.Run();
    }
}
}

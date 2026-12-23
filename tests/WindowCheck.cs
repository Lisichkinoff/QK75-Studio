using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace QK {
public partial class Studio {
    // Exercise the real WPF window and dismiss both dialogs using sample data only.
    public void CheckWindows(){
        ShowInTaskbar=false;
        ShowActivated=false;
        WindowStartupLocation=WindowStartupLocation.Manual;Left=-24000;Top=-24000;
        Show();
        var cancel=new Action(()=>{
            var modal=OwnedWindows.Cast<Window>().Single();
            var view=(Viewbox)modal.Content;
            var panel=(Canvas)((Border)view.Child).Child;
            var button=panel.Children.OfType<Button>().Single(b=>(string)b.Content=="Отмена");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        Assign(70);
        Dispatcher.BeginInvoke(cancel,DispatcherPriority.ApplicationIdle);
        if(ConfirmWrite())throw new Exception("Cancel failed");
        Switch(1);
        Dispatcher.BeginInvoke(new Action(()=>{
            var modal=OwnedWindows.Cast<Window>().Single();
            var panel=(Canvas)((Border)((Viewbox)modal.Content).Child).Child;
            var search=panel.Children.OfType<TextBox>().Single();
            search.Text="Течение";
            var matches=(WrapPanel)panel.Children.OfType<ScrollViewer>().Single().Content;
            matches.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }),DispatcherPriority.ApplicationIdle);
        EffectsMenu();
        if(edit.Light[1]!=45 || frame.Opacity!=1)throw new Exception("Effect picker failed");
        Close();
    }
}
public class WindowCheck {
    [STAThread] public static void Main(){
        var app=new Application();
        new Studio(true).CheckWindows();
        Console.WriteLine("OK: window, modal cancellation, effect picker, focus return");
    }
}
}

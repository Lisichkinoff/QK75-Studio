using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;
using System.Collections.Generic;

namespace QK {
public partial class Studio {
    void InstallTheme(){
        WindowStyle=WindowStyle.None;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,CornerRadius=new CornerRadius(0),
            GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(6),UseAeroCaptionButtons=false});
        var style=(ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
        <Style TargetType='ScrollBar'>
            <Setter Property='Width' Value='10'/>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
                <Grid Background='Transparent'>
                  <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
                    <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
                    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#545B67' CornerRadius='3' Margin='2,0'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                    <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
                  </Track>
                </Grid>
            </ControlTemplate></Setter.Value></Setter>
        </Style>
        <Style TargetType='Slider'>
          <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
            <Grid Background='Transparent'>
              <Border Height='5' CornerRadius='2.5' Background='#414752'/>
              <Track x:Name='PART_Track'>
                <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='#FF8959' CornerRadius='2.5' Height='5'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
                <Track.Thumb><Thumb Width='16' Height='16'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='#FAF7F2' Stroke='#FF8959' StrokeThickness='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Opacity='0'/></Track.IncreaseRepeatButton>
              </Track>
            </Grid>
            <ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers>
          </ControlTemplate></Setter.Value></Setter>
        </Style>
        <Style TargetType='TextBox'>
          <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
             <Border x:Name='box' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='7'>
               <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/>
             </Border>
             <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#FF8959'/></Trigger></ControlTemplate.Triggers>
          </ControlTemplate></Setter.Value></Setter>
        </Style></ResourceDictionary>");
        Resources.MergedDictionaries.Add(style);
    }
    void WindowButtons(){
        Action toggle=()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        Place(frame,Box(null,Line),1080,26,1,36);
        var min=Place(frame,B("\uE921",()=>WindowState=WindowState.Minimized,Bg,Muted,12),1090,23,43,42);
        var max=Place(frame,B("\uE922",toggle,Bg,Muted,12),1135,23,43,42);
        var exit=Place(frame,B("\uE8BB",Close,Bg,Ink,12),1180,23,43,42);
        min.FontFamily=max.FontFamily=exit.FontFamily=new FontFamily("Segoe MDL2 Assets");
        min.ToolTip="Свернуть";max.ToolTip="Развернуть";exit.ToolTip="Закрыть";
        exit.MouseEnter+=(s,e)=>exit.Background=Paint("#AD372D");
        exit.MouseLeave+=(s,e)=>exit.Background=Paint(Bg);
        StateChanged+=(s,e)=>{
            max.Content=WindowState==WindowState.Maximized?"\uE923":"\uE922";
            max.ToolTip=WindowState==WindowState.Maximized?"Восстановить":"Развернуть";
        };
        frame.MouseLeftButtonDown+=(s,e)=>{
            if(e.Handled || e.GetPosition(frame).Y>85)return;
            if(e.ClickCount==2)toggle();
            else if(e.LeftButton==MouseButtonState.Pressed)DragMove();
        };
    }

    // Owned dialogs keep their own keyboard focus and block the editor until dismissed.
    bool Modal(FrameworkElement content,double w,double h,Action<Window> setup){
        double scale=Math.Min(1,Math.Min(ActualWidth/(w+32),ActualHeight/(h+32)));
        var dialog=new Window{Owner=this,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            Background=Brushes.Transparent,AllowsTransparency=true,Width=scale*w,Height=scale*h,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Title="QK75 Studio",FontFamily=FontFamily,
            Content=new Viewbox{Child=content}};
        dialog.Resources.MergedDictionaries.Add(Resources.MergedDictionaries[0]);
        dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){dialog.DialogResult=false;e.Handled=true;}};
        setup(dialog);
        frame.Opacity=.35;
        try{return dialog.ShowDialog()==true;}
        finally{frame.Opacity=1;}
    }
    static Border Surface(Canvas panel,double width,double height) {
        var card=Box(panel,Card,0,20);
        card.BorderThickness=new Thickness(1);card.BorderBrush=Paint("#404650");card.Width=width;card.Height=height;
        return card;
    }
    bool Yes(string prompt){
        var panel=new Canvas();
        Place(panel,T("QK75 STUDIO",12,Orange,true),26,22);
        Place(panel,T(prompt,19,Ink,true),26,55,444,75);
        return Modal(Surface(panel,500,219),500,219,d=>{
            Place(panel,B("Назад",()=>d.DialogResult=false),192,152,125,43);
            Place(panel,B("Подтвердить",()=>d.DialogResult=true,Orange,Bg),328,152,145,43);
        });
    }
    List<string> ChangesList(){
        var lines=new List<string>();
        for(int i=0;i<edit.Map.Length;i++){
            int pos=i%98;
            if(edit.Map[i]==original.Map[i])continue;
            string name=pos==15?"Нажатие колёсика":pos==96?"Поворот влево":pos==97?"Поворот вправо":Codes.Name(example.Map[pos]);
            lines.Add(Layout.Layers[i/98]+"   ·   "+name+"        "+ActionLabel(original.Map[i])+"  →  "+ActionLabel(edit.Map[i]));
        }
        if(!edit.Light.SequenceEqual(original.Light))
            lines.Add("RGB   ·   "+Layout.Effects[edit.Light[1]]+"    /    "+Percent(edit.Light[0])+"    /    "+Hex(LightColor(edit.Light)));
        if(!edit.Macros.SequenceEqual(original.Macros))lines.Add("Макросы   ·   Обновление памяти");
        return lines;
    }
    static string ActionLabel(int code){
        switch(code){
            case 70:return "Print Screen";
            case 171:return "Следующий трек";
            case 172:return "Предыдущий трек";
            case 174:return "Пуск / пауза";
            default:return Codes.Name(code);
        }
    }
    Border WriteCard(Action cancel,Action confirm){
        var panel=new Canvas();
        Place(panel,T("CIDOO QK75    /    USB",12,Orange,true),28,24);
        Place(panel,T("Применить изменения?",25,Ink,true),28,49);
        var list=Stack();
        foreach(var line in ChangesList()){
            var label=T(line,15,Ink,true);label.Margin=new Thickness(12,6,6,6);list.Children.Add(label);
        }
        var viewer=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Place(panel,Box(viewer,Bg,6,10),28,101,504,125);
        Place(panel,T("Сначала сохраним на ПК копию профиля с макросами. Оставь кабель подключённым до завершения проверки.",14,Muted),28,243,493);
        Place(panel,B("Отмена",cancel),186,315,134,44);
        Place(panel,B("Записать в QK75",confirm,Orange,Bg),332,315,200,44);
        return Surface(panel,560,388);
    }
    bool ConfirmWrite(){
        Window dialog=null;
        var card=WriteCard(()=>dialog.DialogResult=false,()=>dialog.DialogResult=true);
        return Modal(card,560,388,d=>dialog=d);
    }
}
}

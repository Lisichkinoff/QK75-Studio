using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;

namespace QK {
public partial class Studio:Window {
    const string Bg="#121417", Card="#1C1F24", Sub="#292D34", Line="#373B43", Ink="#F3F4F6", Muted="#A4AAB5", Orange="#FF8959", Mint="#76E2BE";
    static SolidColorBrush Paint(string hex) {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b;
    }
    static TextBlock T(string s,double size=14,string color=Ink,bool bold=false) {
        return new TextBlock{Text=s,FontSize=size,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    }
    static StackPanel Stack(bool horizontal=false) {
        return new StackPanel{Orientation=horizontal?Orientation.Horizontal:Orientation.Vertical};
    }
    static Border Box(UIElement child,string bg=Card,double pad=0,double radius=14){
        return new Border{Child=child,Background=Paint(bg),Padding=new Thickness(pad),CornerRadius=new CornerRadius(radius)};
    }
    static TItem Place<TItem>(Panel host,TItem child,double x,double y,double w=double.NaN,double h=double.NaN) where TItem:FrameworkElement {
        if(!double.IsNaN(w)) child.Width=w;
        if(!double.IsNaN(h)) child.Height=h;
        Canvas.SetLeft(child,x);Canvas.SetTop(child,y);host.Children.Add(child); return child;
    }
    static ControlTemplate template=(ControlTemplate)XamlReader.Parse(
        @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
        <Grid><Border x:Name='surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}'>
        <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center' Margin='{TemplateBinding Padding}' RecognizesAccessKey='False'/></Border>
        <Border x:Name='shine' Background='White' Opacity='0' CornerRadius='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}' IsHitTestVisible='False'/></Grid>
        <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shine' Property='Opacity' Value='0.13'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='shine' Property='Background' Value='Black'/><Setter TargetName='shine' Property='Opacity' Value='0.18'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
        </ControlTemplate.Triggers></ControlTemplate>");
    static Button B(string label,Action click,string bg=Sub,string fg=Ink,double size=14) {
        var b=new Button{Content=label,FontWeight=FontWeights.SemiBold,FontSize=size,Background=Paint(bg),Foreground=Paint(fg),
            BorderThickness=new Thickness(0),BorderBrush=Paint(Orange),Cursor=Cursors.Hand,Template=template,Tag=new CornerRadius(8),
            HorizontalContentAlignment=HorizontalAlignment.Center,Height=38};
        b.Click+=(s,e)=>click(); return b;
    }
    static TextBox Entry(string text){
        return new TextBox{Text=text,Padding=new Thickness(12,7,10,7),FontSize=15,Background=Paint(Bg),Foreground=Paint(Ink),
            CaretBrush=Paint(Orange),SelectionBrush=Paint(Orange),BorderBrush=Paint(Line),VerticalContentAlignment=VerticalAlignment.Center};
    }
    Profile original=Layout.Example(), edit;
    Hid hid; Via device;
    bool busy,preview;
    bool hasProfile;
    int tab,layer,selected=15,slot;
    Canvas frame=new Canvas{Width=1240,Height=764,Background=Paint(Bg)};
    Canvas body;
    TextBlock message,connection,change;
    Button apply,undo;
    readonly List<Button> tabs=new List<Button>();
    readonly Dictionary<int,Button> caps=new Dictionary<int,Button>();
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(30)};
    readonly DispatcherTimer heartbeat=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QK75 Studio","Backups");
    public Studio(bool sample) {
        preview=sample;
        Title="QK75 Studio   /   CIDOO QK75";
        Background=Paint(Bg);
        FontFamily=new FontFamily("Segoe UI");
        Width=Math.Min(1240,SystemParameters.WorkArea.Width);
        Height=Math.Min(764,SystemParameters.WorkArea.Height);
        MinWidth=Math.Min(895,Width); MinHeight=Math.Min(580,Height);
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Content=new Viewbox{Child=frame,Stretch=Stretch.Uniform};
        InstallTheme();
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        edit=original.Copy();
        var logo=new Canvas();
        for(int i=0;i<3;i++){
            var bar=Box(null,i==2?"#FFE6D9":Bg,0,1.8);
            bar.RenderTransform=new SkewTransform(-16,0);
            Place(logo,bar,13+i*8,11,5,20);
        }
        Place(frame,Box(logo,Orange,0,11),30,22,42,42);
        Place(frame,T("QK75 Studio",21,Ink,true),85,27);
        Place(frame,T("CIDOO   /   75%",11,Muted,true),87,53);
        string[] labels={"Клавиши","Подсветка","Макросы","Тест клавиш"};
        for(int i=0;i<4;i++){
            int t=i;
            var b=Place(frame,B(labels[i],()=>Switch(t)),253+i*128,24,124,42);
            tabs.Add(b);
        }
        connection=Place(frame,T("●   Подключение…",13,Muted,true),789,32,151);
        Place(frame,B("↻   Прочитать",Connect),936,25,125,39).ToolTip="Заново прочитать настройки по USB";
        WindowButtons();
        Place(frame,Box(null,Line),30,86,1180,1);
        body=Place(frame,new Canvas(),30,107,1180,558);
        Place(frame,Box(null,Line),30,682,1180,1);
        Place(frame,B("Профили   ▴",Profiles),30,704,136,42);
        message=Place(frame,T("",14,Muted),185,689,560,60);
        change=Place(frame,T("",12,Orange,true),185,733,620,20);
        undo=Place(frame,B("Отменить всё",Revert),845,704,145,42);
        apply=Place(frame,B("Применить  →",Save,Orange,Bg,15),1002,704,208,42);
        timer.Tick+=(s,e)=>Poll();
        animation.Tick+=(s,e)=>{
            if(!IsActive || busy || tab!=1)return;
            phase+=.009+edit.Light[2]*.00022;
            PaintLight();
        };
        heartbeat.Tick+=(s,e)=>CheckLink();
        Deactivated+=(s,e)=>{if(tab==3)ClearDown();};
        PreviewKeyDown+=(s,e)=>{if(tab==3 && e.Key!=Key.System)e.Handled=true;};
        Closing+=(s,e)=>{if(busy || (!preview && !Discard())) e.Cancel=true;};
        Closed+=(s,e)=>{timer.Stop();heartbeat.Stop();animation.Stop();if(hid!=null)hid.Dispose();};
        Loaded+=(s,e)=>{if(!preview) Connect();};
        Draw();
    }
    void Note(string s,bool warning=false){message.Text=s;message.Foreground=Paint(warning?Orange:Muted);}
    void State(){
        bool dirty=!original.Same(edit);
        undo.IsEnabled=dirty || draftSlot>=0;
        apply.IsEnabled=dirty && device!=null && !busy && draftSlot<0;
        change.Text=draftSlot>=0?"Макрос M"+draftSlot+" ещё в редакторе. Добавь его в черновик или сбрось поле.":edit.Changes(original);
        connection.Text=device!=null?"●   USB  ·  VIA 12":preview?"●   Просмотр":"○   Без подключения";
        connection.Foreground=Paint(device!=null?Mint:Muted);
    }
    bool Discard(){return (edit.Same(original) && draftSlot<0)||Yes("Отменить все изменения в черновике и редакторе макросов?");}
    void Revert(){
        if(!Discard()) return;
        draftSlot=-1;edit=original.Copy();Draw();Note("Черновик сброшен. Настройки устройства не изменились.");
    }
    void Disconnect(){
        timer.Stop();heartbeat.Stop();
        if(hid!=null) hid.Dispose();
        hid=null;device=null;State();
    }
    bool pinging;
    async void CheckLink(){
        if(busy || pinging || device==null || (tab==3 && IsActive))return;
        var link=hid;
        pinging=true;
        try { await Task.Run(()=>link.Ask(1)); }
        catch(Exception ex){if(link==hid && !busy){Disconnect();Note("USB отключён. Черновик остался в окне. "+ex.Message,true);}}
        finally{pinging=false;}
    }
    void Lock(bool value){
        busy=value;frame.IsEnabled=!value;Mouse.OverrideCursor=value?Cursors.Wait:null;
        if(value)timer.Stop();else if(tab==3 && device!=null)timer.Start();
    }
    async void Connect() {
        if(busy || !Discard())return;
        Lock(true);Disconnect();Note("Читаю раскладку, подсветку и макросы…");
        try {
            var p=await Task.Run(()=>{
                hid=new Hid();device=new Via(hid); return device.Read();
            });
            original=p;edit=p.Copy();seen.Clear();down.Clear();draftSlot=-1;hasProfile=true;heartbeat.Start();
            Draw();Note("Настройки прочитаны с CIDOO QK75.");
        } catch(Exception ex){Disconnect();Draw();Note("Автономный режим. "+ex.Message,true);}
        finally{Lock(false);State();}
    }
    async void Save(){
        if(busy || device==null || original.Same(edit) || draftSlot>=0) return;
        if(!ConfirmWrite())return;
        Lock(true);Note("Проверяю профиль и записываю изменения…");
        bool backed=false;
        try {
            var p=await Task.Run(()=>device.Apply(original,edit,()=>{
                Directory.CreateDirectory(Folder);
                original.Save(Path.Combine(Folder,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+".json"));
                backed=true;
            }));
            bool rounded=p.Light[0]!=edit.Light[0];
            original=p;edit=p.Copy();Draw();Note(rounded?"Настройки проверены. Клавиатура округлила яркость до "+Percent(p.Light[0])+".":"Готово. Записанные настройки проверены чтением по USB.");
        } catch(Exception ex){
            Disconnect();
            Note((backed?"Возможна частичная запись. Копия в «Профилях». ":"Запись не начата. ")+ex.Message,true);
        } finally {Lock(false);State();}
    }
    void Profiles(){
        var choices=new StackPanel{Width=268};
        var menu=new Popup{Placement=PlacementMode.MousePoint,Child=Box(choices,Card,7,10),StaysOpen=false,AllowsTransparency=true};
        Action<string,Action> add=(title,run)=>{
            var item=B(title,()=>{menu.IsOpen=false;try{run();}catch(Exception ex){Note(ex.Message,true);}},Card);
            item.HorizontalContentAlignment=HorizontalAlignment.Left;item.Padding=new Thickness(12,0,0,0);
            choices.Children.Add(item);
        };
        add("Сохранить профиль…",()=>{
            if(!hasProfile){Note("На экране пример. Прочитай QK75 или открой сохранённый профиль.",true);return;}
            if(draftSlot>=0){Switch(2);Note("Сначала добавь макрос в черновик или сбрось поле.",true);return;}
            var d=new SaveFileDialog{Filter="QK75 Studio (*.json)|*.json",FileName="QK75-"+DateTime.Now.ToString("yyyy-MM-dd")+".json"};
            if(d.ShowDialog(this)==true){edit.Save(d.FileName);Note("Профиль сохранён вместе с макросами. Храните его в надёжном месте.");}
        });
        Action<bool> open=backups=>{
            var d=new OpenFileDialog{Filter="QK75 Studio (*.json)|*.json"};
            if(backups){
                if(!Directory.Exists(Folder)){Note("Копия появится перед первой записью на клавиатуру.");return;}
                d.InitialDirectory=Folder;
            }
            if(d.ShowDialog(this)!=true)return;
            var p=Profile.Load(d.FileName,original);
            if(!Discard())return;
            draftSlot=-1;if(!hasProfile){original=p.Copy();hasProfile=true;}
            edit=p;Draw();Note("Профиль открыт как черновик. Проверьте назначения и макросы перед записью.",true);
        };
        add("Открыть профиль…",()=>open(false));
        add("Восстановить из копии…",()=>open(true));
        menu.IsOpen=true;
    }
    void Switch(int index){if(index!=3)down.Clear();tab=index; Draw();}
    void Draw() {
        timer.Stop();animation.Stop();caps.Clear();body.Children.Clear();
        for(int i=0;i<tabs.Count;i++){
            tabs[i].Background=Paint(i==tab?Sub:Bg); tabs[i].Foreground=Paint(i==tab?Ink:Muted);
        }
        if(tab==2) MacroPage();
        else {
            Keyboard();
            if(tab==0) KeysPage();
            if(tab==1) Lighting();
            if(tab==3) TestPage();
        }
        State();
    }
    Canvas Side(string title){
        var host=new Canvas();
        Place(body,Box(host,Card,0,18),858,0,322,558);
        Place(host,T(title,21,Ink,true),22,18,279);
        return host;
    }
    void Head(string title,string subtitle){
        Place(body,T(title,29,Ink,true),0,1,440);
        Place(body,T(subtitle,14,Muted),1,46,810);
    }
    void Hint(string title,string text){
        Place(body,T(title,15,Ink,true),2,477,830);
        Place(body,T(text,14,Muted),2,506,820);
    }
}
}

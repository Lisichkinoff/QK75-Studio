using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace QK {
public partial class Studio {
    readonly Profile example=Layout.Example();
    string group="Основные", query="";
    int Index {get{return layer*98+selected;}}
    void Keyboard(){
        var plate=new Canvas();
        var outer=Box(plate,"#383C43",0,21);
        outer.BorderBrush=Paint("#4B5058");outer.BorderThickness=new Thickness(1,1,1,6);
        Place(body,outer,0,96,836,355);
        for(int r=0;r<6;r++){
            double x=19;
            foreach(int position in Layout.Rows[r]){
                int id=position;
                if(id==1 || id==5 || id==9 || id==46)x+=12.5;
                if(id==93)x+=25;
                double w=Layout.Width(id)*50;
                var b=B("",()=>{if(tab==0)SelectPosition(id);else if(tab==1)Pulse(id);});
                b.IsHitTestVisible=tab==0 || tab==1;b.Focusable=tab==0;
                b.Tag=new CornerRadius(id==15?24:7);
                b.BorderThickness=new Thickness(0,0,0,4);
                Place(plate,b,x,20+r*50+(r==0?0:12.5),w-4,46);
                caps.Add(id,b);x+=w;
            }
        }
        KeyColors();
    }
    void KeyColors() {
        foreach(var pair in caps){
            int id=pair.Key;var b=pair.Value;
            bool chosen=tab==0 && selected==id;
            int k=tab==0?layer*98+id:id;
            int code=tab==0?edit.Map[k]:example.Map[id];
            bool mod=id<16 || Layout.Width(id)>1 && id!=85 || new[]{46,47,62,63,78,79,93,94,95}.Contains(id);
            bool dark=mod && id!=0 && id!=61;
            string face=dark?"#606673":"#E3E2DE",font=dark?Ink:"#22252B", edge=dark?"#464C57":"#AAA9A8";
            if(id==0 || id==61){face="#F4BEA2";edge="#B47B62";}
            if(tab==0 && original.Map[k]!=code){face=Mint;font=Bg;edge="#49947C";}
            if(chosen){face=Orange;font=Bg;edge="#BA5029";}
            if(tab==3){
                face=down.Contains(id)?Orange:seen.Contains(id)?Mint:"#525863";
                font=seen.Contains(id)?Bg:Ink;edge="#3A414A";
            }
            string name=Codes.Name(code);
            if(code==1)name="▽";
            if(code==0)name="—";
            if(code==44 && tab!=0)name="";
            b.Background=Paint(face); b.Foreground=Paint(font); b.BorderBrush=Paint(edge);
            b.Content=name; b.FontSize=name.Length<=2?15:name.Length<=4?12:name.Length>6?9:10;
            b.ToolTip=tab==1?"Нажми для примера отклика":(id==15?"Нажатие колёсика":Codes.Name(example.Map[id]))+"  →  "+Codes.Name(code)+"    ·    0x"+code.ToString("X4");
        }
    }
    void SelectPosition(int id){
        selected=id;query="";Draw();
    }
    void Assign(int code){
        edit.Map[Index]=code;Draw();Note("Назначение добавлено в черновик.");
    }
    static string SearchNames(int code){
        if(code==70)return "Print Screen PrintScreen PrtScr PrtScn принтскрин принскрин скриншот снимок экрана";
        if(code==168)return "выключить звук без звука миксер";
        if(code==171 || code==172)return "трек музыка переключение";
        if(code==169 || code==170)return "громкость звук";
        return "";
    }
    void KeysPage(){
        Head("Раскладка","Выбери клавишу на схеме, затем назначь ей действие справа.");
        for(int i=0;i<4;i++){
            int n=i;
            Place(body,B(Layout.Layers[i],()=>{layer=n;Draw();},layer==i?Ink:Sub,layer==i?Bg:Muted,13),418+106*i,3,100,35);
        }
        Place(body,T("Колёсико",16,Ink,true),1,481);
        for(int i=0;i<3;i++){
            int d=i==0?15:i+95;
            int pos=layer*98+d;
            var text=new[]{"●   Нажатие","↶   Влево","↷   Вправо"}[i]+"    ·    "+Codes.Name(edit.Map[pos]);
            Place(body,B(text,()=>SelectPosition(d),selected==d?Orange:Sub,selected==d?Bg:edit.Map[pos]!=original.Map[pos]?Mint:Ink,13),101+198*i,470,189,42);
        }
        Place(body,T("●   Изменено",13,Mint,true),721,481);
        Place(body,T("Выбери нажатие или направление вращения. Каждое действие настраивается отдельно для текущего слоя.",14,Muted),1,528,831);
        bool knob=selected==15 || selected>=96;
        var side=Side(knob?"Колёсико":"Назначение");
        string source=selected==96?"Влево":selected==97?"Вправо":selected==15?"Нажатие":Codes.Name(example.Map[selected]);
        string target=source+"   →   "+ActionLabel(edit.Map[Index]);
        Place(side,T(target,target.Length>21?14:17,Orange,true),22,53,226,38);
        var reset=Place(side,B("↶",()=>{edit.Map[Index]=original.Map[Index];Draw();},Sub,Ink,19),253,54,46,34);
        reset.ToolTip="Вернуть исходное назначение";
        reset.IsEnabled=edit.Map[Index]!=original.Map[Index];
        var search=Place(side,Entry(query),22,103,278,39);
        var placeholder=Place(side,T("Поиск по всем действиям",14,Muted),35,112);
        placeholder.IsHitTestVisible=false;
        var panel=new WrapPanel{Width=252};
        if(knob){
            int[] quick=selected==15?new[]{70,168,174}:selected==96?new[]{172,75,170}:new[]{171,78,169};
            string[] titles=selected==15?new[]{"Print Screen","Mute","Пауза"}:selected==96?new[]{"Пред. трек","PgUp","Vol−"}:new[]{"След. трек","PgDn","Vol+"};
            for(int i=0;i<3;i++){
                int key=quick[i];
                Place(side,B(titles[i],()=>Assign(key),edit.Map[Index]==key?Orange:"#433129",edit.Map[Index]==key?Bg:"#FFB794",13),
                    new[]{22,140,222}[i],235,i==0?112:76,36);
            }
        }
        var scroll=Place(side,new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},22,knob?285:240,278,knob?250:295);
        var categories=new List<Button>();
        Action filter=()=>{
            panel.Children.Clear();
            placeholder.Visibility=query.Length==0?Visibility.Visible:Visibility.Hidden;
            foreach(var cat in categories){
                bool active=query.Length==0 && (string)cat.Content==group;
                cat.Foreground=Paint(active?Bg:Muted);cat.Background=Paint(active?Ink:Sub);
            }
            foreach(var p in Codes.All){
                if(query.Length==0 ? Codes.Groups[p.Key]!=group : (p.Value+" "+Codes.Groups[p.Key]+" "+SearchNames(p.Key)).IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
                int value=p.Key;
                var b=B(p.Value,()=>Assign(value),
                    value==edit.Map[Index]?Orange:Sub,value==edit.Map[Index]?Bg:Ink,p.Value.Length>6?11:13);
                b.Width=p.Value.Length>4?78:57;b.Height=36;b.Margin=new Thickness(0,0,6,6);
                b.ToolTip=Explain(value);
                panel.Children.Add(b);
            }
            if(panel.Children.Count==0) panel.Children.Add(T("Ничего не найдено",14,Muted));
            scroll.ScrollToTop();
        };
        int j=0;
        foreach(string category in new[]{"Основные","Медиа","Слои","Сочетания","CIDOO","Макросы"}){
            string c=category;
            categories.Add(Place(side,B(c,()=>{group=c;search.Text="";filter();},Sub,Ink,12),22+(j%3)*94,155+(j/3)*36,89,31));
            j++;
        }
        search.TextChanged+=(s,e)=>{query=search.Text;filter();};filter();
    }
    static string Explain(int code){
        if(code==70)return "Print Screen · снимок экрана";
        if(code==1)return "Пропустить на нижний слой";
        if(code==0)return "Отключить клавишу";
        if(code>=0x5220 && code<=0x5223)return "Удерживать для включения слоя "+(code-0x5220);
        if(code>=0x5260 && code<=0x5263)return "Переключать слой "+(code-0x5260);
        if(code==0x7e05)return "Показать заряд на цифровом ряду";
        if(code==0x7e06)return "Блокировка Windows";
        if(code==0x7c16)return "Esc или тильда с Shift";
        return Codes.Name(code)+"   ·   0x"+code.ToString("X4");
    }

    HashSet<int> down=new HashSet<int>(), seen=new HashSet<int>();
    TextBlock count,last;
    void ClearDown(){
        down.Clear();if(tab==3)KeyColors();
    }
    void TestPage(){
        Head("Тест клавиш","Нажимай клавиши по одной или вместе. Вращение ручки не входит в счётчик.");
        Hint("Физическая матрица   /   6 × 16","Тест работает, пока это окно активно. Сочетания Windows и функции самой клавиатуры остаются включёнными.");
        var side=Side("Диагностика");
        Place(side,T("ПРОВЕРЕНО ПОЗИЦИЙ",12,Muted,true),22,79);
        count=Place(side,T(seen.Count+" / 82",39,Mint,true),20,98);
        last=Place(side,T(device==null?"Подключи клавиатуру по USB.":"Ожидание нажатия",15,Ink),22,177,278,56);
        Place(side,T("●   Нажата сейчас",15,Orange),22,254);
        Place(side,T("●   Уже проверена",15,Mint),22,289);
        Place(side,T("●   Осталось проверить",15,Muted),22,324);
        Place(side,T("CIDOO QK75    •    36B0 : 30CC\n81 клавиша и нажатие ручки",14,Muted),22,396,270);
        Place(side,B("Начать заново",()=>{seen.Clear();down.Clear();Draw();}),22,490,278,44);
        if(device!=null)timer.Start();
    }
    bool polling;
    async void Poll(){
        if(busy || polling || tab!=3 || !IsActive || device==null) return;
        polling=true;
        var source=device;
        try {
            var now=await System.Threading.Tasks.Task.Run(()=>source.Pressed());
            if(!IsActive || tab!=3 || source!=device || down.SetEquals(now))return;
            down=now;seen.UnionWith(now.Intersect(caps.Keys));
            count.Text=seen.Count+" / 82";
            last.Text=now.Count==0?"Ожидание нажатия":"Нажато · "+string.Join(" + ",now.Where(caps.ContainsKey).Take(7).Select(id=>Codes.Name(example.Map[id])));
            KeyColors();
        } catch(Exception ex){if(device==source && !busy){Disconnect();ClearDown();last.Text="Тест остановлен";Note(ex.Message,true);}}
        finally{polling=false;}
    }
}
}

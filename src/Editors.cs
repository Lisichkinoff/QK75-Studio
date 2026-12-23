using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace QK {
public partial class Studio {
    string draft;
    int draftSlot=-1;
    void MacroPage(){
        Head("Макросы","Выбери один из 16 слотов. Память в 322 байта делится между всеми макросами.");
        var side=Side("Память клавиатуры");
        System.Collections.Generic.List<byte[]> slots;
        try{slots=Macro.Split(edit.Macros);}
        catch(Exception ex){Place(side,T(ex.Message,15,Orange),22,80,274);return;}
        int used=16+slots.Sum(b=>b.Length);
        Place(side,T(used+"  /  322 байта",17,Mint,true),22,66);
        Place(side,Box(null,Sub),22,102,278,6);
        Place(side,Box(null,Mint),22,102,278*used/322.0,6);
        for(int i=0;i<16;i++){
            int n=i; bool full=slots[i].Length>0;
            Place(side,B("M"+i+(full?"  •":""),()=>{
                if(slot==n)return;
                if(draftSlot>=0 && !Yes("Отменить ввод в M"+slot+" и перейти к другому слоту?"))return;
                draftSlot=-1;slot=n;Draw();
            },i==slot?Orange:Sub,i==slot?Bg:full?Mint:Ink),22+(i%4)*71,135+(i/4)*63,64,54);
        }
        Place(side,T("●   Слот содержит макрос",14,Mint),22,403);
        Place(side,T("Чтобы запустить макрос, назначь его клавише в разделе «Клавиши» → «Макросы».",14,Muted),22,448,270);
        var panel=new Canvas();
        Place(body,Box(panel,Card,0,18),0,94,836,356);
        Place(panel,T("Слот M"+slot,20,Ink,true),22,17);
        var status=Place(panel,T("",13,Muted),165,21,640);
        string decoded=Macro.Decode(slots[slot]);
        var editor=Place(panel,Entry(draftSlot==slot?draft:decoded??""),22,62,792,100);
        editor.TextWrapping=TextWrapping.Wrap;editor.VerticalContentAlignment=VerticalAlignment.Top;
        editor.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;editor.MaxLength=1500;
        var accept=Place(panel,B("В черновик",()=>{},Orange,Bg),630,284,184,44);
        Action validate=()=>{
            try{
                var encoded=Macro.Encode(editor.Text);
                int total=used-slots[slot].Length+encoded.Length;
                accept.IsEnabled=total<=322 && !encoded.SequenceEqual(slots[slot]);
                status.Text=total<=322?"Размер · "+encoded.Length+" байт    /    Останется · "+(322-total):"Не хватает "+(total-322)+" байт";
                status.Foreground=Paint(total<=322?Muted:Orange);
            }catch(FormatException ex){status.Text=ex.Message;status.Foreground=Paint(Orange);accept.IsEnabled=false;}
        };
        editor.TextChanged+=(s,e)=>{draftSlot=editor.Text==decoded?-1:slot;draft=editor.Text;validate();State();};
        validate();
        if(decoded==null && draftSlot!=slot) {
            status.Text="Внешний формат. Исходные данные сохранены. Можно заменить макрос.";
            status.Foreground=Paint(Orange);accept.IsEnabled=false;
        }
        accept.Click+=(s,e)=>{
            if(decoded==null && !Yes("Заменить макрос, созданный в другом редакторе?"))return;
            slots[slot]=Macro.Encode(editor.Text);
            edit.Macros=Macro.Pack(slots);draftSlot=-1;Draw();Note("M"+slot+" добавлен в черновик. Для записи нажми «Применить».");
        };
        int x=22;
        foreach(var key in new[]{"Ctrl+C","Ctrl+V","Ctrl+Shift+S","Alt+Tab","Enter","Tab","Esc"}){
            string token=key;
            int width=token.Length*8+32;
            Place(panel,B(key,()=>{int caret=editor.SelectionStart;editor.SelectedText="{"+token+"}";editor.Focus();editor.Select(caret+token.Length+2,0);},Sub,Ink,13),x,181,width,36);
            x+=width+8;
        }
        Place(panel,T("Пример     {Ctrl+C}{Alt+Tab}{Ctrl+V}    —    скопировать, сменить окно и вставить",14,Muted),22,238,785);
        Place(panel,B("Очистить поле",()=>{editor.Clear();validate();}),22,286,155,40);
        Place(panel,B("Сбросить поле",()=>{draftSlot=-1;Draw();}),187,286,155,40);
        Hint("Текст и сочетания","Вводи латиницу, цифры и знаки ASCII. Результат зависит от раскладки ОС. Для символа { напиши {{. Не храни пароли в макросах. В профилях они доступны без шифрования.");
    }
}
}

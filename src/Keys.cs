using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;

namespace QK {
public static class Layout {
    // CIDOO QK75 VIA definition, matrix position = row * 16 + column.
    public static readonly int[][] Rows={
      new[]{0,1,2,3,4,5,6,7,8,9,10,11,12,46,15},
      new[]{16,17,18,19,20,21,22,23,24,25,26,27,28,29,47},
      new[]{32,33,34,35,36,37,38,39,40,41,42,43,44,45,62},
      new[]{48,49,50,51,52,53,54,55,56,57,58,59,61,63},
      new[]{64,66,67,68,69,70,71,72,73,74,75,77,78,79},
      new[]{80,81,82,85,89,90,93,94,95}
    };
    public static readonly int[] Positions=Rows.SelectMany(x=>x).Concat(new[]{96,97}).ToArray();
    public static readonly string[] Layers={"Windows","Mac","Fn · Win","Fn · Mac"};
    public static readonly string[] Effects=("Выкл.|Один цвет|Буквы и модификаторы|Градиент по вертикали|Градиент по горизонтали|Дыхание|Полоса насыщенности|Полоса яркости|Вертушка · насыщенность|Вертушка · яркость|Спираль · насыщенность|Спираль · яркость|Смена цветов|Волна по горизонтали|Волна по вертикали|К центру|К центру · двойная|Радужный шеврон|Вертушка|Спираль|Двойной маяк|Радужный маяк|Радужные вертушки|Цветение|Капли дождя|Цветные капли|Дыхание цветом|Маятник|Цветовая волна|Поток пикселей|Цифровой дождь|Отклик|Широкий отклик|Широкий мультиотклик|Крест|Несколько крестов|Пересечение|Сеть пересечений|Всплеск|Мультивсплеск|Всплеск одним цветом|Мультивсплеск одним цветом|Звёзды|Звёзды · два тона|Звёзды · насыщенность|Течение").Split('|');
    public static double Width(int id) {
        switch(id) {
            case 29:return 2;
            case 32:case 45:return 1.5;
            case 48:case 77:return 1.75;
            case 61:case 64:return 2.25;
            case 85:return 6.25;
            case 80:case 81:case 82:case 89:case 90:return 1.25;
        }
        return 1;
    }
    public static Profile Example() {
        var p=new Profile();
        var keys=new int[]{
            0x7c16,58,59,60,61,62,63,64,65,66,67,68,69,76,168,
            53,30,31,32,33,34,35,36,37,38,39,45,46,42,74,
            43,20,26,8,21,23,28,24,12,18,19,47,48,49,77,
            57,4,22,7,9,10,11,13,14,15,51,52,40,75,
            225,29,27,6,25,5,17,16,54,55,56,229,82,78,
            224,227,226,44,230,0x5222,80,81,79,170,169
        };
        for(int i=0;i<keys.Length;i++) p.Map[Positions[i]]=keys[i];
        Array.Copy(p.Map,0,p.Map,98,98);
        p.Map[98+90]=0x5223;
        for(int i=196;i<392;i++) if(Positions.Contains(i%98))p.Map[i]=1;
        for(int layer=0;layer<4;layer++)p.Map[layer*98+14]=168;
        p.Light=new byte[]{160,1,128,15,220};
        return p;
    }
}

public static class Codes {
    public static readonly Dictionary<int,string> All=new Dictionary<int,string>();
    public static readonly Dictionary<int,string> Groups=new Dictionary<int,string>();
    static void Add(string group,int start,string names){
        foreach(var name in names.Split('|')){
            if(name!=""){All[start]=name;Groups[start]=group;} start++;
        }
    }
    static Codes(){
        Add("Основные",4,"A|B|C|D|E|F|G|H|I|J|K|L|M|N|O|P|Q|R|S|T|U|V|W|X|Y|Z|1|2|3|4|5|6|7|8|9|0|Enter|Esc|Back|Tab|Space|-|=|[|]|\\||;|'|" + (char)96 + "|,|.|/|Caps");
        Add("Основные",58,"F1|F2|F3|F4|F5|F6|F7|F8|F9|F10|F11|F12|PrtSc|ScrLk|Pause|Ins|Home|PgUp|Del|End|PgDn|→|←|↓|↑");
        Add("Основные",224,"Ctrl|Shift|Alt|Win|RCtrl|RShift|RAlt|RWin");
        Add("Основные",0x7c16,"Esc/~");
        Add("Основные",0,"Нет|Сквозь");
        Add("Медиа",168,"Mute|Vol+|Vol−|Далее|Назад|Стоп|Пауза|Плеер|Eject|Почта|Кальк.|Мой ПК|Поиск|Браузер|Web ←|Web →");
        Add("Медиа",189,"Свет+|Свет−");
        Add("Медиа",193,"Mission|Launch");
        Add("Слои",0x5200,"Win 0|Mac 1");
        Add("Слои",0x5220,"MO 0|MO 1|Fn 2|Fn 3");
        Add("Слои",0x5260,"TG 0|TG 1|TG 2|TG 3");
        Add("CIDOO",0x7e00,"2.4G|BT 1|BT 2|BT 3|USB|Заряд|Win 🔒|NKRO|Тест|Сон 1|Сон 2|Deb.|RGB");
        Add("CIDOO",0x7803,"BL−|BL+");
        Add("CIDOO",0x7820,"Свет|Эфф+|Эфф−|Тон+|Тон−|Нас+|Нас−|Ярк+|Ярк−|Темп+|Темп−");
        Add("Макросы",0x7700,string.Join("|",Enumerable.Range(0,16).Select(i=>"M"+i)));
        foreach(int k in new[]{4,6,9,17,18,19,22,25,27,28,29,43})
            Add("Сочетания",256+k,"Ctrl+"+All[k]);
        Add("Сочетания",0x0808,"Win+E");
        Add("Сочетания",0x080f,"Win+L");
        Add("Сочетания",0x042b,"Alt+Tab");
        Add("Сочетания",0x043d,"Alt+F4");
        Add("Сочетания",0x0a16,"Снимок");
    }
    public static string Name(int code){
        if(code==0x7c03) return "Reset";
        return All.ContainsKey(code)?All[code]:code.ToString("X4");
    }
}

public static class Macro {
    public static List<byte[]> Split(byte[] bytes) {
        var list=new List<byte[]>(); int start=0;
        for(int i=0;i<bytes.Length && list.Count<16;i++)
            if(bytes[i]==0){list.Add(bytes.Skip(start).Take(i-start).ToArray()); start=i+1;}
        if(list.Count!=16 || bytes[321]!=0) throw new InvalidDataException("Память макросов имеет неизвестный формат.");
        return list;
    }
    public static byte[] Pack(List<byte[]> slots) {
        var data=slots.SelectMany(s=>s.Concat(new byte[]{0})).ToArray();
        if(data.Length>322) throw new InvalidDataException("Не хватает памяти. Сократите макрос на "+(data.Length-322)+" байт.");
        Array.Resize(ref data,322);
        return data;
    }
    static byte Key(string name) {
        foreach(var p in Codes.All)
            if(p.Key>=4 && p.Key<=231 && p.Value.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase)) return (byte)p.Key;
        throw new FormatException("Неизвестная клавиша «"+name+"»");
    }
    public static byte[] Encode(string value){
        var b=new List<byte>();
        for(int i=0;i<value.Length;i++){
            char ch=value[i];
            if(ch=='{' && i+1<value.Length && value[i+1]=='{') {b.Add(123); i++; continue;}
            if(ch=='{'){
                int end=value.IndexOf('}',i+1);
                if(end<0) throw new FormatException("Добавьте закрывающую скобку }");
                var keys=value.Substring(i+1,end-i-1).Split('+').Select(Key).ToArray();
                var mods=keys.Take(keys.Length-1).ToArray();
                if(mods.Any(m=>m<224) || mods.Distinct().Count()!=mods.Length) throw new FormatException("Укажите модификаторы перед клавишей, например {Ctrl+Shift+S}.");
                foreach(byte m in mods) b.AddRange(new byte[]{1,2,m});
                b.AddRange(new byte[]{1,1,keys.Last()});
                foreach(byte m in mods.Reverse()) b.AddRange(new byte[]{1,3,m});
                i=end;
            } else {
                if(ch<32 || ch>126) throw new FormatException("Используйте латиницу (ASCII). Перенос строки — {Enter}.");
                b.Add((byte)ch);
            }
        }
        return b.ToArray();
    }
    public static string Decode(byte[] b) {
        var s=new StringBuilder(); var held=new List<string>();
        for(int i=0;i<b.Length;i++){
            if(b[i]>=32 && b[i]<=126) s.Append(b[i]==123?"{{":((char)b[i]).ToString());
            else if(b[i]==1 && i+2<b.Length){
                int type=b[++i]; string key=Codes.Name(b[++i]);
                if(type==2) held.Add(key);
                else if(type==3) held.Remove(key);
                else if(type==1) s.Append("{"+string.Join("+",held.Concat(new[]{key}))+"}");
                else return null;
            } else return null;
        }
        try {return Encode(s.ToString()).SequenceEqual(b)?s.ToString():null;}
        catch(FormatException){return null;}
    }
}
}

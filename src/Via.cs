using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace QK {
public class Profile {
    public string Model = "CIDOO QK75 / 36B0:30CC / VIA 12";
    public int[] Map = new int[4*98]; // 96 matrix cells, then CCW and CW per layer
    public byte[] Light = new byte[5]; // value, effect, speed, hue, saturation
    public byte[] Macros = new byte[322];
    public Profile Copy() {
        return new Profile { Map=(int[])Map.Clone(), Light=(byte[])Light.Clone(), Macros=(byte[])Macros.Clone() };
    }
    public bool Same(Profile p) {
        return Map.SequenceEqual(p.Map) && Light.SequenceEqual(p.Light) && Macros.SequenceEqual(p.Macros);
    }
    public string Changes(Profile p) {
        int count=Map.Where((v,k)=>p.Map[k]!=v).Count();
        var parts=new List<string>();
        if(count>0) parts.Add("Назначения · "+count);
        if(!Light.SequenceEqual(p.Light)) parts.Add("Подсветка");
        if(!Macros.SequenceEqual(p.Macros)) parts.Add("Макросы");
        return string.Join("    /    ",parts);
    }
    public void Validate(Profile baseline) {
        if(Model!=baseline.Model || Map==null || Map.Length!=392 || Light==null || Light.Length!=5 ||
           Light[1]>45 || Macros==null || Macros.Length!=322)
            throw new InvalidDataException("Профиль не подходит к CIDOO QK75.");
        for(int i=0;i<Map.Length;i++) {
            if(Map[i]==baseline.Map[i]) continue;
            bool factoryReset=Map[i]==0x7c03 && i/98>=2 && i%98==85;
            if(!Layout.Positions.Contains(i%98) || !(Codes.All.ContainsKey(Map[i]) || factoryReset))
                throw new InvalidDataException("Недоступное назначение в профиле · "+Map[i].ToString("X4"));
        }
        if(!Macros.SequenceEqual(baseline.Macros)) Macro.Split(Macros);
    }
    public void Save(string path) {
        File.WriteAllText(path,new JavaScriptSerializer().Serialize(this));
    }
    public static Profile Load(string path, Profile current) {
        if(new FileInfo(path).Length>65536) throw new InvalidDataException("Слишком большой файл.");
        var serializer=new JavaScriptSerializer();
        var values=serializer.Deserialize<Dictionary<string,object>>(File.ReadAllText(path));
        if(values==null || !new[]{"Model","Map","Light","Macros"}.All(values.ContainsKey))
            throw new InvalidDataException("Выберите профиль QK75 Studio.");
        var p=serializer.ConvertToType<Profile>(values);
        if(p==null) throw new InvalidDataException("Пустой профиль.");
        p.Validate(current);
        return p;
    }
}

public class Via {
    readonly ILink link;
    public Via(ILink link){this.link=link;}
    static int Word(byte[] b,int at){return b[at]*256+b[at+1];}
    byte[] Query(params byte[] cmd) {
        var b=link.Ask(cmd);
        if(!b.Take(cmd.Length).SequenceEqual(cmd)) throw new IOException("Ответ VIA не соответствует запросу.");
        return b;
    }
    byte[] Buffer(byte id,int size) {
        var result=new byte[size];
        for(int i=0;i<size;i+=28) {
            byte n=(byte)Math.Min(28,size-i);
            var b=Query(id,(byte)(i>>8),(byte)i,n);
            Array.Copy(b,4,result,i,n);
        }
        return result;
    }
    public Profile Read(){
        if(Word(Query(1),1)!=12 || Query(17)[1]!=4 || Query(12)[1]!=16 || Word(Query(13),1)!=322)
            throw new IOException("Другая версия VIA или размер памяти. Запись отключена.");
        var p=new Profile();
        var map=Buffer(18,768);
        for(byte l=0;l<4;l++){
            for(int i=0;i<96;i++) p.Map[l*98+i]=Word(map,192*l+i*2);
            for(byte d=0;d<2;d++) p.Map[l*98+96+d]=Word(Query(20,l,0,d),4);
        }
        for(byte i=1;i<=4;i++){
            var b=Query(8,3,i);
            p.Light[i-1]=b[3];
            if(i==4) p.Light[4]=b[4];
        }
        p.Macros=Buffer(14,322);
        return p;
    }
    public HashSet<int> Pressed() {
        // VIA 12 echoes the first row offset after the command and value ID.
        var b=Query(2,3,0);
        var down=new HashSet<int>();
        for(int row=0;row<6;row++) {
            int bits=Word(b,3+2*row);
            for(int col=0;col<16;col++) if((bits & (1<<col))!=0) down.Add(row*16+col);
        }
        return down;
    }
    void MacroChunk(int offset,byte[] data){
        link.Ask(new byte[]{15,(byte)(offset>>8),(byte)offset,(byte)data.Length}.Concat(data).ToArray());
    }
    public Profile Apply(Profile before, Profile after, Action backup){
        after.Validate(before);
        if(!Read().Same(before)) throw new IOException("Настройки изменились вне приложения. Сохраните черновик и перечитайте клавиатуру.");
        backup();
        if(!before.Macros.SequenceEqual(after.Macros)){
            // QMK ignores a partially written macro buffer while its final byte is nonzero.
            MacroChunk(321,new byte[]{255});
            for(int i=0;i<321;i+=28)
                MacroChunk(i,after.Macros.Skip(i).Take(Math.Min(28,321-i)).ToArray());
            MacroChunk(321,new byte[]{0});
        }
        for(int i=0;i<392;i++){
            int code=after.Map[i];
            if(code==before.Map[i]) continue;
            byte l=(byte)(i/98), k=(byte)(i%98), hi=(byte)(code>>8),lo=(byte)code;
            if(k<96) link.Ask(5,l,(byte)(k/16),(byte)(k%16),hi,lo);
            else link.Ask(21,l,0,(byte)(k-96),hi,lo);
        }
        if(!before.Light.SequenceEqual(after.Light)){
            for(byte i=0;i<3;i++) if(before.Light[i]!=after.Light[i]) link.Ask(7,3,(byte)(i+1),after.Light[i]);
            if(before.Light[3]!=after.Light[3] || before.Light[4]!=after.Light[4]) link.Ask(7,3,4,after.Light[3],after.Light[4]);
            link.Ask(9,3);
        }
        var actual=Read();
        var expected=after.Copy();
        // QMK scales VIA brightness to the LED limit and back with integer arithmetic.
        if(before.Light[0]!=after.Light[0] && Math.Abs(actual.Light[0]-after.Light[0])<=2)
            expected.Light[0]=actual.Light[0];
        if(!expected.Same(actual)) throw new IOException("Проверка после записи не совпала. Перечитайте устройство и проверьте настройки.");
        return actual;
    }
}
}

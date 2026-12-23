using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace QK {
public interface ILink { byte[] Ask(params byte[] command); }

public sealed class Hid : ILink, IDisposable {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int n,ref Guid g,string id,int flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out] char[] paths,int n,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFileW(string path,uint access,int share,IntPtr security,int mode,int flags,IntPtr template);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h,IntPtr overlapped);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr ptr);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr ptr);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr ptr,[Out] ushort[] caps);
    readonly FileStream stream;
    public Hid() {
        Guid g; HidD_GetHidGuid(out g);
        int n;
        if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0) throw new IOException("Список HID недоступен.");
        char[] paths = new char[n];
        if(CM_Get_Device_Interface_ListW(ref g,null,paths,n,0)!=0) throw new IOException("Повторите подключение.");
        var matches = new string(paths).Split('\0').Where(p=>p.ToLowerInvariant().Contains(@"#vid_36b0&pid_30cc&mi_01#")).ToArray();
        if(matches.Length==0) throw new IOException("Подключите QK75 по USB и переведите переключатель в среднее положение.");
        if(matches.Length>1) throw new IOException("Оставьте подключённой одну QK75.");
        var h=CreateFileW(matches[0],0xC0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        try {
            if(h.IsInvalid) throw new IOException("Нет доступа к USB. Закройте VIA и повторите подключение. Код "+Marshal.GetLastWin32Error());
            IntPtr ptr;
            if(!HidD_GetPreparsedData(h,out ptr)) throw new IOException("Нет дескриптора HID.");
            var caps=new ushort[32];
            try {
                if(HidP_GetCaps(ptr,caps)!=0x110000 || caps[0]!=0x61 || caps[1]!=0xff60 || caps[2]!=33 || caps[3]!=33)
                    throw new IOException("Неизвестный интерфейс HID: "+string.Join(" ",caps.Take(4)));
            } finally { HidD_FreePreparsedData(ptr); }
            stream=new FileStream(h,FileAccess.ReadWrite,33,true);
        } catch {h.Dispose();throw;}
    }
    void Wait(IAsyncResult op) {
        if(!op.IsCompleted && !op.AsyncWaitHandle.WaitOne(1200)) {
            CancelIoEx(stream.SafeFileHandle,IntPtr.Zero);
            throw new IOException("Нет ответа VIA. Переподключите USB и закройте другие конфигураторы.");
        }
    }
    public byte[] Ask(params byte[] command) {
        lock(stream) return Exchange(command);
    }
    byte[] Exchange(byte[] command) {
        byte[] report=new byte[33];
        command.CopyTo(report,1);
        var write=stream.BeginWrite(report,0,33,null,null);
        Wait(write); stream.EndWrite(write);
        var read=stream.BeginRead(report,0,33,null,null);
        Wait(read);
        if(stream.EndRead(read)!=33 || report[0]!=0) throw new IOException("Неполный ответ HID.");
        if(report[1]==255) throw new NotSupportedException("Прошивка не поддерживает команду "+command[0].ToString("X2"));
        if(report[1]!=command[0]) throw new IOException("Неверный ответ VIA. Закройте другие конфигураторы.");
        return report.Skip(1).ToArray();
    }
    public void Dispose(){ lock(stream) stream.Dispose(); }
}
}

using System;
using System.Runtime.InteropServices;
using P=System.IntPtr;
// WASAPI, shared mode. The audio engine converts the device format to mono PCM.
class Mic:IDisposable{
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices{void Enum(int flow,int mask,out P list);void Default(int flow,int role,out Device dev);void Find([MarshalAs(UnmanagedType.LPWStr)]string id,out Device dev);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device{void Activate(ref Guid id,int ctx,P props,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format{public ushort tag,channels;public int rate,bytes;public ushort align,bits,extra;}
 [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Client{
  void Initialize(int mode,uint flags,long duration,long periodicity,P format,ref Guid session);
  void Size(out int n);void Latency(out long n);void Padding(out int n);
  void Supported(int mode,P format,out P closest);void Mix(out P p);void Period(out long a,out long b);
  void Start();void Stop();void Reset();void Event(P h);
  void Service(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 }
 [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Capture{
  void Get(out P data,out int frames,out int flags,P pos,P time);
  void Release(int frames);void Next(out int frames);
 }
 MiniFuse asio; public const string First="MiniFuse 2 · Вход 1 (ASIO)"; public const string Second="MiniFuse 2 · Вход 2 (ASIO)"; int channels,rate,phase; double sum; int count; Client client;Capture reader;bool running;
  public static System.Collections.Generic.Dictionary<string,string> Inputs(){
  var list=new System.Collections.Generic.Dictionary<string,string>();
  list.Add("По умолчанию в Windows","");
  using(var keyAsio=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ASIO\MiniFuse ASIO Driver"))if(keyAsio!=null){list.Add(First,"asio1");list.Add(Second,"asio2");} using(var root=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Capture")){
   foreach(string key in root.GetSubKeyNames())using(var d=root.OpenSubKey(key)){
    if(((int)d.GetValue("DeviceState",0)&1)==0)continue;
    using(var p=d.OpenSubKey("Properties")){
     string name=p.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2")+" ("+p.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6")+")";
     while(list.ContainsKey(name))name+=" 2";
     list.Add(name,"{0.0.1.00000000}."+key);
    }
   }
  }
  return list;
 } public Mic(string endpoint,bool capture=true){
  if(endpoint=="asio1"||endpoint=="asio2"){asio=new MiniFuse(endpoint=="asio1"?0:1);if(capture)asio.Start();return;} var devices=(Devices)new Enumerator();Device dev=null;
  try{
   if(endpoint=="")devices.Default(1,1,out dev);else devices.Find(endpoint,out dev);
   Guid id=typeof(Client).GUID;object o;dev.Activate(ref id,23,P.Zero,out o);client=(Client)o;
   P ptr;client.Mix(out ptr);
   try{
    Format f=(Format)Marshal.PtrToStructure(ptr,typeof(Format));
    if(f.bits!=32 || (f.tag!=3 && !(f.tag==65534 && Marshal.ReadInt32(ptr,24)==3)))throw new Exception("Требуется микшер Windows Float32");
    channels=f.channels;rate=f.rate;
    Guid group=Guid.Empty;
    client.Initialize(0,0,5000000,0,ptr,ref group);
   }finally{Marshal.FreeCoTaskMem(ptr);}   id=typeof(Capture).GUID;client.Service(ref id,out o);reader=(Capture)o;
   if(capture){client.Start();running=true;}
  }catch{Dispose();throw;}
  finally{if(dev!=null)Marshal.ReleaseComObject(dev);Marshal.ReleaseComObject(devices);}
 }
 public void Start(){if(asio!=null){asio.Start();return;}client.Start();running=true;} public void Drain(bool stop,Action<float[]> consume){
  if(asio!=null){asio.Drain(stop,consume);return;} if(stop){client.Stop();running=false;}
  int n,flags;P p;
  var a=new System.Collections.Generic.List<float>();
  while(true){
   reader.Next(out n);if(n==0)break;
   reader.Get(out p,out n,out flags,P.Zero,P.Zero);
   try{
    float[] raw=new float[n*channels];if((flags&2)==0)Marshal.Copy(p,raw,0,raw.Length);
    for(int i=0;i<raw.Length;i+=channels){
     for(int j=0;j<channels;j++)sum+=raw[i+j];
     count+=channels;phase+=16000;
     if(phase>=rate){a.Add((float)(sum/count));phase-=rate;sum=0;count=0;}
    }   }finally{reader.Release(n);}
  }
  if(a.Count>0)consume(a.ToArray());
 }
 public void Dispose(){
  if(asio!=null){asio.Dispose();asio=null;return;} if(running)try{client.Stop();}catch(COMException){}
  if(reader!=null)Marshal.ReleaseComObject(reader);
  if(client!=null)Marshal.ReleaseComObject(client);
  reader=null;client=null;running=false;
 }
}





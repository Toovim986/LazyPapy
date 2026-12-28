using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

// The helper owns every change. EOF on the private input pipe also signals a parent crash.
sealed class PlaybackGuard : IDisposable {
 Process helper;
 public async Task<bool> Start(int mode){
  if(mode==0)return true;
  try{
   var start=new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,"--playback-guard"){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
   };
   helper=Process.Start(start);
   helper.StandardInput.WriteLine(mode);helper.StandardInput.Flush();
   var ready=helper.StandardOutput.ReadLineAsync();
   if(await Task.WhenAny(ready,Task.Delay(2500))==ready){
    var answer=await ready;
    if(answer=="OK")return true;
    if(answer=="PARTIAL")return false;
   }
  }catch(Exception){}
  Dispose();return false;
 }
 public void Dispose(){
  var p=helper;helper=null;if(p==null)return;
  try{p.StandardInput.Close();p.WaitForExit(350);}catch(Exception){}finally{p.Dispose();}
 }
 public static void Run(){
  try{
   string cmd=Console.ReadLine();
   if(cmd!="1"&&cmd!="2")return;
   using(var outputs=new PlaybackOutputs()){
    var end=Task.Run(()=>Console.ReadLine());
    bool ok=outputs.Apply(cmd=="2");
    Console.WriteLine(ok?"OK":"PARTIAL");Console.Out.Flush();
    while(!end.Wait(500))outputs.Apply(cmd=="2");
   }
  }catch(Exception){/* Disposal above also runs if the parent closed its pipe. */}
 }
}

// Windows Core Audio, eRender endpoints only. No capture devices or session volumes.
sealed class PlaybackOutputs : IDisposable {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices{void Enum(int flow,int state,out Collection items);}
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Collection{void Count(out int n);void Item(int i,out Device d);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device{
  void Activate(ref Guid iid,int ctx,IntPtr props,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
  void OpenPropertyStore(int mode,out IntPtr props);
  void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
 }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Volume{
  void Register(IntPtr cb);void Unregister(IntPtr cb);void Channels(out int n);
  void SetDb(float v,IntPtr ctx);void SetLevel(float v,IntPtr ctx);
  void GetDb(out float v);void GetLevel(out float v);
  void SetChannelDb(int i,float v,IntPtr ctx);void SetChannel(int i,float v,IntPtr ctx);
  void ChannelDb(int i,out float v);void Channel(int i,out float v);
  void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,IntPtr ctx);
  void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
 }
 sealed class State {public bool muted;public float level,applied;public bool changed;}
 readonly Devices devices=(Devices)new Enumerator();
 readonly Dictionary<string,State> saved=new Dictionary<string,State>();
 static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
 bool Visit(Action<string,Volume> action){
  Collection list=null;bool ok=true;
  try{
   devices.Enum(0,1,out list);int count;list.Count(out count);
   for(int i=0;i<count;i++){
    Device d=null;object raw=null;
    try{
     list.Item(i,out d);string id;d.GetId(out id);
     Guid iid=typeof(Volume).GUID;d.Activate(ref iid,23,IntPtr.Zero,out raw);
     action(id,(Volume)raw);
    }catch(COMException){ok=false;}
    finally{Release(raw);Release(d);}
   }
  }catch(COMException){ok=false;}
  finally{Release(list);}
  return ok;
 }
 public bool Apply(bool silence){
  muteMode=silence;
  return Visit((id,v)=>{
   State s;
   if(saved.TryGetValue(id,out s)){
    if(silence&&s.changed){bool mute;v.GetMute(out mute);if(!mute)v.SetMute(true,IntPtr.Zero);}
    return;
   }
   s=new State();v.GetMute(out s.muted);
   if(!s.muted){
    if(silence)v.SetMute(true,IntPtr.Zero);
    else{
     v.GetLevel(out s.level);s.applied=s.level*.1f;
     v.SetLevel(s.applied,IntPtr.Zero);
    }
    s.changed=true;
   }
   saved.Add(id,s);
   if(!silence&&s.changed)v.GetLevel(out s.applied);
  });
 }
 public void Restore(bool silence){
  Visit((id,v)=>{
   State s;if(!saved.TryGetValue(id,out s)||!s.changed)return;
   if(silence)v.SetMute(false,IntPtr.Zero);
   else{
    float now;v.GetLevel(out now);
    if(Math.Abs(now-s.applied)<.001f)v.SetLevel(s.level,IntPtr.Zero);
   }
   s.changed=false;
  });
 }
 public void Dispose(){
  try{Restore(muteMode);}finally{Release(devices);}
 }
 bool muteMode;
}

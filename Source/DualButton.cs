using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// The Dual Super Button is wired into the Retro Keyboard. It emits
// E0 5B down, 1D down, 1D up, E0 5B up, often within one timer tick.
sealed class DualButton {
 [StructLayout(LayoutKind.Sequential)] struct Device {
  public ushort page,usage; public uint flags; public IntPtr target;
 }
 [StructLayout(LayoutKind.Explicit,Size=48)] struct Packet {
  [FieldOffset(0)]public uint type;
  [FieldOffset(8)]public IntPtr device;
  [FieldOffset(24)]public ushort scan;
  [FieldOffset(26)]public ushort flags;
  [FieldOffset(30)]public ushort vk;
 }
 [DllImport("user32")]static extern bool RegisterRawInputDevices(Device[] devices,int count,int size);
 [DllImport("user32")]static extern uint GetRawInputData(IntPtr h,uint command,out Packet p,ref uint bytes,uint header);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern uint GetRawInputDeviceInfo(IntPtr h,uint command,StringBuilder name,ref uint size);
 bool listening;
 int stage;
 IntPtr source;
 int since;
 public bool Listen(IntPtr handle,bool enable){
  if(enable==listening)return true;
  stage=0;
  var d=new Device{page=1,usage=6,flags=enable?0x100u:1u,target=enable?handle:IntPtr.Zero};
  if(!RegisterRawInputDevices(new[]{d},1,Marshal.SizeOf(typeof(Device))))return false;
  listening=enable;return true;
 }
 public bool Receive(IntPtr handle){
  Packet p;uint size=48;
  uint read=GetRawInputData(handle,0x10000003,out p,ref size,24);
  if(read<40||read>48||p.type!=1)return false;
  if(stage==0 && p.vk!=91)return false;
  if(p.vk==91 && (p.flags&1)==0){
   var name=new StringBuilder(1024);uint len=1024;
   if(GetRawInputDeviceInfo(p.device,0x20000007,name,ref len)==uint.MaxValue ||
     name.ToString().IndexOf("2DC8",StringComparison.OrdinalIgnoreCase)<0)return false;
  }
  return Step(p.device,p.vk,p.scan,p.flags,Environment.TickCount);
 }
 internal bool Step(IntPtr device,int vk,int sc,int flags,int now){
  if(unchecked((uint)(now-since))>4000)stage=0;
  if(vk==91 && sc==91 && (flags&3)==2){
   source=device;since=now;stage=1;return false;
  }
  if(stage==0 || device!=source)return false;
  if(vk==17 && sc==29 && (flags&3)==0 && (stage==1||stage==2)){stage=2;return false;}
  if(vk==17 && sc==29 && (flags&3)==1 && stage==2){stage=3;return false;}
  bool hit=stage==3 && vk==91 && sc==91 && (flags&3)==3;
  stage=0;return hit;
 }
}
partial class App {
 readonly DualButton dual=new DualButton();
 bool remote;
 const string RemoteName="8BitDo · Win + Ctrl";
 string Instructions(){return remote?"Нажмите кнопку 8BitDo для начала диктовки и ещё раз для остановки. Esc отменяет запись.":"Удерживайте "+hot.Text+" или нажмите для старта и ещё раз для остановки. Esc отменяет запись.";}
 void DualPressed(){
  if(assigning){
   if(registered && !remote && !IsAltShift)Input.UnregisterHotKey(Handle,hotId);
   remote=true;key=(int)Keys.F8;mods=0;registered=true;
   EndAssignment();Save();return;
  }
  if(remote && mic!=null && waitingSwitch && (DateTime.UtcNow-enterAt).TotalMilliseconds<=260){Cancel("Отменено",Mood.Idle);return;}
  if(remote)Trigger();
 }
}

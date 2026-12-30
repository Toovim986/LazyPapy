using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using P=System.IntPtr;
static class Input {
 [DllImport("user32")] public static extern bool RegisterHotKey(P h,int id,int mods,int key);
 [DllImport("user32")] public static extern bool UnregisterHotKey(P h,int id);
 [DllImport("user32")] public static extern short GetKeyState(int key);
 [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
 [DllImport("user32")] public static extern P GetForegroundWindow();
 [DllImport("user32")] static extern bool GetGUIThreadInfo(int thread,ref Info info);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(P window,StringBuilder name,int count);
 [DllImport("user32")] static extern int GetWindowLong(P window,int index);
 [DllImport("user32")] static extern bool IsWindowEnabled(P window);
 [StructLayout(LayoutKind.Sequential)] struct Info{public int size,flags;public P active,focus,capture,menu,move,caret;public int x,y,r,b;}
 [StructLayout(LayoutKind.Explicit,Size=40)] struct Key{
  [FieldOffset(0)]public int type;
  [FieldOffset(8)]public ushort code;
  [FieldOffset(10)]public ushort scan;
  [FieldOffset(12)]public int flags;
 }
 [DllImport("user32")] static extern uint SendInput(int count,Key[] keys,int size);
 public sealed class Field {
  public readonly P Window,Focus;
  internal readonly int[] Id;
  internal Field(P window,P focus,int[] id){Window=window;Focus=focus;Id=id;}
 }
 static bool Foreground(P window,out Info info){
  info=new Info{size=Marshal.SizeOf(typeof(Info))};
  const int menuOrMove=2|4|8|16;
  return window!=P.Zero && GetGUIThreadInfo(0,ref info) && info.active==window &&
   (info.flags&menuOrMove)==0 && info.focus!=P.Zero && IsWindowEnabled(info.focus) && GetForegroundWindow()==window;
 }
 static bool ModifierDown(){
  foreach(int k in new[]{16,17,18,91,92})if(GetAsyncKeyState(k)<0)return true;
  return false;
 }
 public static async Task<Field> CaptureField(P window){
  Info info;
  if(!Foreground(window,out info))return null;
  var name=new StringBuilder(256);
  GetClassName(info.focus,name,name.Capacity);
  string cls=name.ToString();
  if(cls.Equals("Edit",StringComparison.OrdinalIgnoreCase) || cls.StartsWith("RichEdit",StringComparison.OrdinalIgnoreCase) ||
     cls.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase)){
   const int GWL_STYLE=-16,ES_READONLY=0x800;
   return (GetWindowLong(info.focus,GWL_STYLE)&ES_READONLY)==0?new Field(window,info.focus,new int[0]):null;
  }
  // Browsers and other custom controls can share an HWND across many different editors.
  // Keep slow or unresponsive accessibility providers off the recording/UI thread.
  const int probeTimeoutMs=600;
  var probe=Task.Run(()=>FocusedEditor(info));
  if(await Task.WhenAny(probe,Task.Delay(probeTimeoutMs))!=probe)return null;
  return await probe;
 }
 static bool Writable(AutomationElement element,bool caret){
  if(!element.Current.IsEnabled)return false;
  var readOnly=element.GetCurrentPropertyValue(ValuePattern.IsReadOnlyProperty,true);
  if(object.Equals(readOnly,true))return false;
  if(element.Current.ControlType==ControlType.Edit)return true;
  // A contenteditable chat composer can be a Group, with no native caret.
  object pattern;
  if(element.TryGetCurrentPattern(TextPattern.Pattern,out pattern)){
   var ranges=((TextPattern)pattern).GetSelection();
   if(ranges.Length>0){
    var locked=ranges[0].GetAttributeValue(TextPattern.IsReadOnlyAttribute);
    if(locked is bool)return !(bool)locked;
   }
  }
  return caret;
 }
 static Field FocusedEditor(Info info){
  bool caret=info.caret==info.focus;
  try{
   var element=AutomationElement.FocusedElement;
   if(element!=null){
    if(!Writable(element,caret))return null;
    return new Field(info.active,info.focus,element.GetRuntimeId());
   }
  }catch(ElementNotAvailableException){return null;}
  catch(Exception){/* A custom editor may expose only the native caret. */}
  return caret?new Field(info.active,info.focus,new int[0]):null;
 }
 public static async Task<bool> Insert(Field field,string value,Func<bool> cancelled){
  if(field==null || string.IsNullOrEmpty(value) || cancelled())return false;
  for(int i=0;i<35 && ModifierDown();i++){
   await Task.Delay(20);
   if(cancelled())return false;
  }
  var keys=new List<Key>(value.Length*2);
  foreach(char c in value.Replace("\r","")){
   var k=new Key{type=1,flags=4,scan=c}; keys.Add(k);k.flags|=2;keys.Add(k);
  }
  if(keys.Count==0)return false;
  var batch=keys.ToArray();
  var current=await CaptureField(field.Window);
  if(current==null || current.Focus!=field.Focus || !current.Id.SequenceEqual(field.Id))return false;
  Info info;
  if(cancelled() || ModifierDown() || !Foreground(field.Window,out info) || info.focus!=field.Focus)return false;
  return SendInput(batch.Length,batch,40)==batch.Length;
 }
}

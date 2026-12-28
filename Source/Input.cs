using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using P=System.IntPtr;
static class Input {
 [DllImport("user32")] public static extern bool RegisterHotKey(P h,int id,int mods,int key);
 [DllImport("user32")] public static extern bool UnregisterHotKey(P h,int id);
 [DllImport("user32")] public static extern short GetKeyState(int key);
 [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
 [DllImport("user32")] public static extern P GetForegroundWindow();
 [DllImport("user32")] static extern bool GetGUIThreadInfo(int thread,ref Info info);
 [StructLayout(LayoutKind.Sequential)] struct Info{public int size,flags;public P active,focus,capture,menu,move,caret;public int x,y,r,b;}
 [StructLayout(LayoutKind.Explicit,Size=40)] struct Key{
  [FieldOffset(0)]public int type;
  [FieldOffset(8)]public ushort code;
  [FieldOffset(10)]public ushort scan;
  [FieldOffset(12)]public int flags;
 }
 [DllImport("user32")] static extern uint SendInput(int count,Key[] keys,int size);
 public static P Focus(){var i=new Info{size=Marshal.SizeOf(typeof(Info))};return GetGUIThreadInfo(0,ref i)?i.focus:P.Zero;}
 public static bool Insert(P window,P focus,string value){
  if(window==P.Zero || focus==P.Zero || string.IsNullOrEmpty(value))return false;
  var keys=new List<Key>();
  foreach(char c in value.Replace("\r","")){
   var k=new Key{type=1,flags=4,scan=c}; keys.Add(k);k.flags|=2;keys.Add(k);
  }
  foreach(int k in new[]{16,17,18,91,92})if(GetAsyncKeyState(k)<0)return false;
  if(GetForegroundWindow()!=window || Focus()!=focus)return false;
  return SendInput(keys.Count,keys.ToArray(),40)==keys.Count;
 }
}


using System;
using System.IO;
using System.Windows.Forms;
partial class App {
 public static void CheckMode(){
  Directory.SetCurrentDirectory(Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LazyPapyTest-"+Guid.NewGuid())).FullName);
  File.WriteAllText("engine.json","{\"Default\":{\"Kind\":1,\"Model\":\"fixture\"}}");
  foreach(int i in new[]{0,1,2,3,4,0,2}){
   using(var f=new App()){
    f.tray.Visible=false;
    f.compactCapture=true;
    f.target=new IntPtr(123);
    f.Resolve();
    f.bubble.SelectOutput(i);
    if(f.mode!=i||f.style.SelectedIndex!=i||f.bubble.StyleName!=styles[i])throw new Exception("Panel mismatch "+i);
    if(File.ReadAllLines("preferences.txt")[7]!=i.ToString())throw new Exception("Save "+i);
    f.mode=-1;f.Resolve();
    if(f.mode!=i)throw new Exception("Next capture "+i);
   }
   using(var next=new App()){
    next.tray.Visible=false;
    next.Resolve();
    if(next.mode!=i)throw new Exception("Restart "+i);
    Console.WriteLine("OK mode "+i);
   }
  }
  File.WriteAllText("engine.json","{\"Default\":{\"Kind\":0}}");
  using(var f=new App()){
   f.tray.Visible=false;
   f.bubble.SelectOutput(0);f.Resolve();
   if(f.mode!=0)throw new Exception("Offline");
   f.style.SelectedIndex=1;f.Resolve();
   if(f.mode!=1||f.bubble.StyleName!=styles[1])throw new Exception("Main");
   Console.WriteLine("OK offline + main");
  }
 }
}
class ModeProbe {
 [STAThread] static void Main(){Application.EnableVisualStyles(); App.CheckMode();Environment.Exit(0);}
}

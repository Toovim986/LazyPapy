// Exercise the real stop, text processing and insertion paths without recording audio.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class Mic:IDisposable {
 public static Dictionary<string,string> Inputs(){return new Dictionary<string,string>{{"Fixture",""}};}
 public Mic(string endpoint,bool capture){System.Threading.Thread.Sleep(60);}
 public void Start(){}
 public void Dispose(){}
 public void Drain(bool stop,Action<float[]> consume){}
}

sealed class Voice:IDisposable {
 public static readonly string[] Languages={"ru","ru,en","en"};
 public void Start(string language){}
 public string Push(float[] data){return "";}
 public string Finish(){return "Проверка ввода 123";}
 public void Reset(){}
 public void Dispose(){}
}

partial class App {
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 static void SelectField(Control field){
  var window=field.FindForm();
  window.Activate();field.Focus();
  Require(field.Focused && Input.GetForegroundWindow()==window.Handle,
          "Test window lost focus. expected="+window.Handle+" active="+Input.GetForegroundWindow()+" focused="+field.Focused);
 }
 async Task StartPhrase(Control start,Control duringOpen=null){
  SelectField(start);
  notifiedPhrase=null;
  Trigger();
  if(duringOpen!=null)SelectField(duringOpen);
  for(int n=0;busy && n<200;n++)await Task.Delay(20);
  Require(!busy && mic!=null,"Capture failed: "+status.Text);
 }
 async Task FinishPhrase(Control field,bool inserted,Control afterStop=null,bool shortcut=false){
  SelectField(field);
  TickAudio();
  Require(field.Focused && Input.GetForegroundWindow()==field.FindForm().Handle,"Unexpected target");
  if(shortcut)Trigger();else bubble.Done();
  if(afterStop!=null)SelectField(afterStop);
  for(int n=0;busy && n<500;n++)await Task.Delay(20);
  await Task.Delay(100);
  Require(!busy && box.TextLength>10,"No transcript: "+status.Text);
  if(inserted)Require(field.Text==box.Text && notifiedPhrase==null,"Insertion failed: "+status.Text);
  else Require(notifiedPhrase==box.Text,"Missing fallback: "+status.Text);
 }
 internal async Task CheckFocus(Form first,string dist){
  tray.Visible=false;remote=true;playbackMode=0;style.SelectedIndex=0;
  Directory.SetCurrentDirectory(dist);
  using(voice=new Voice())
  using(var other=new Form{Text="LazyPapy test B"}){
   var a=new TextBox();var b=new TextBox{Top=35};var c=new TextBox();
   var button=new Button{Top=70,Text="No caret"};
   first.Controls.AddRange(new Control[]{a,b,button});other.Controls.Add(c);
   for(int i=0;i<600 && Input.GetForegroundWindow()!=first.Handle;i++)await Task.Delay(100);
   Require(Input.GetForegroundWindow()==first.Handle,"Activate test window A to start");
   other.Show();
   await StartPhrase(a);
   await FinishPhrase(b,true);
   Require(a.Text=="" && c.Text=="","Original field changed");
   Console.WriteLine("OK switched fields");
   b.Clear();
   await StartPhrase(a, c);
   await FinishPhrase(c,true);
   Require(a.Text=="" && b.Text=="","Original window changed");
   Console.WriteLine("OK switched windows while opening microphone");
   c.Clear();
   await StartPhrase(button);
   await FinishPhrase(c,true,null,true);
   Require(a.Text=="" && b.Text=="","Typed in first window");
   Console.WriteLine("OK started without editor and switched windows during dictation");
   c.Clear();
   await StartPhrase(a);
   SelectField(button);TickAudio();
   await FinishPhrase(a,true);
   Console.WriteLine("OK returned to first field");
   a.Clear();
   await StartPhrase(a);
   await FinishPhrase(button,false);
   Require(a.Text=="" && b.Text=="" && button.Text=="No caret","Typed without caret");
   Console.WriteLine("OK no editor");
   await StartPhrase(a);
   await FinishPhrase(b,false,c);
   Require(a.Text=="" && b.Text=="" && c.Text=="","Typed after focus moved");
   Console.WriteLine("OK changed focus during finalization");
   await StartPhrase(a);
   await FinishPhrase(b,false,a);
   Require(a.Text=="" && b.Text=="","Typed in a different field during finalization");
   Console.WriteLine("OK changed field during finalization");
   b.ReadOnly=true;SelectField(b);
   Require(await Input.CaptureField(first.Handle)==null,"Accepted read-only field");
   Require(await Input.CaptureField(IntPtr.Zero)==null,"Accepted missing window");
   Console.WriteLine("OK read-only and missing targets");
   await StartPhrase(a);
   bubble.Done();
   bubble.Abort();
   for(int n=0;busy && n<500;n++)await Task.Delay(20);
   Require(!busy && a.Text=="" && notifiedPhrase==null && status.Text=="Отменено","Cancel failed");
   Console.WriteLine("OK cancel during finalization");
  }
  processor.Dispose();tray.Dispose();bubble.Dispose();stream.Dispose();
 }
}

class FocusTest {
 [STAThread] static void Main(string[] args){
  Application.EnableVisualStyles();
  string dist=Path.GetFullPath(args[0]);
  Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
  using(var app=new App())using(var first=new Form{Text="LazyPapy test A"}){
   first.Shown+=async (s,e)=>{
    try{await app.CheckFocus(first,dist);}
    catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    finally{first.Close();}
   };
   Application.Run(first);
  }
 }
}

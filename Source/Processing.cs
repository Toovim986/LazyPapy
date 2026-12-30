using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using P=System.IntPtr;

sealed class Processor:IDisposable{
 readonly object gate=new object();
 Process process;
 JavaScriptSerializer json=new JavaScriptSerializer();
 bool disposed;
 public Task<string> Request(object req){
  return Task.Run(()=>{lock(gate){
   if(disposed)throw new ObjectDisposedException("LazyPapy");
   if(process==null||process.HasExited){
    var cfg=new ProcessStartInfo(Path.GetFullPath(@"runtime\python.exe"),"-B engine.py");
    cfg.UseShellExecute=false;cfg.CreateNoWindow=true;cfg.RedirectStandardInput=true;cfg.RedirectStandardOutput=true;
    cfg.WorkingDirectory=Directory.GetCurrentDirectory();
    process=Process.Start(cfg);
   }
   byte[] b=Encoding.UTF8.GetBytes(json.Serialize(req)+"\n");
   var stream=process.StandardInput.BaseStream;stream.Write(b,0,b.Length);stream.Flush();
   string line=process.StandardOutput.ReadLine();
   if(line==null)throw new Exception("Модуль обработки завершился");
   var res=json.Deserialize<Dictionary<string,string>>(line);
   if(res.ContainsKey("error"))throw new Exception(res["error"]);
   return res["value"];
  }});
 }
 public void Dispose(){
  disposed=true;
  if(process!=null && !process.HasExited)try{process.StandardInput.Close();process.WaitForExit(1600);}catch{}
 }
}
partial class App{
 readonly Processor processor=new Processor();
 static readonly string[] outputs={"Оригинал"};
 static readonly string[] styles={"Дословно","Грамотно","Редактор","English","ЦСЯ"};
 readonly ComboBox output=new ComboBox(),style=new ComboBox();
 readonly CheckBox smart=new CheckBox(),profiles=new CheckBox(),second=new CheckBox();
 Button editProfile;
 string lastRaw="",lastLang="ru",speech="ru",lastPreview="";
 int dest,mode,rev;
 bool updatingText,contextual,previewBusy,switchKey,reviewing;
 DateTime nextPreview,enterAt;
 bool waitingSwitch;

 Input.Field reviewTarget;
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(P h,out int pid);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(P h,StringBuilder name,int n);
 static int At(string[] a,int i,int count,int def){
  int value;return i<a.Length && int.TryParse(a[i],out value)&&value>=0&&value<count?value:def;
 }
 void Resolve(){
  dest=output.SelectedIndex;mode=style.SelectedIndex;contextual=smart.Checked;speech=codes[langs.SelectedIndex];
 }
 Task<string> Transform(string t,string lang,int d,int m,bool ai,bool preview){
  return processor.Request(new{text=t,lang=lang,mode=m,provider=(m>=2&&!preview?Params(ForMode(m)):null),preview=preview,dot=dot.Checked});
 }
 void SetOutput(int value){
  if(mic==null||busy)return;
  dest=value;rev++;bubble.dest=value;bubble.converted="";lastPreview="";nextPreview=DateTime.MinValue;bubble.Invalidate();
 }
 void SwitchTick(){
  if(waitingSwitch && (DateTime.UtcNow-enterAt).TotalMilliseconds>320)waitingSwitch=false;
  if(mic==null || busy || previewBusy || DateTime.UtcNow<nextPreview || bubble.line=="Говорите…")return;
  if(bubble.line!=lastPreview){Preview();return;}
  
 }
 
 async void Preview(){
  
  int id=rev;previewBusy=true;lastPreview=bubble.line;nextPreview=DateTime.UtcNow.AddMilliseconds(450);
  try{
   var v=await Transform(lastPreview,speech,dest,mode,false,true);
   if(id==rev&&mic!=null&&bubble.line==lastPreview)bubble.converted=v==lastPreview&&dest==0?"":v;
  }catch{if(id==rev)bubble.converted="Предпросмотр недоступен";}
  finally{previewBusy=false;}
 }
 void EnterKey(){
  if(mic==null||busy)return;
  var now=DateTime.UtcNow;
  bool twice=waitingSwitch && (now-enterAt).TotalMilliseconds<320;
  enterAt=now;waitingSwitch=!twice;
  int next=twice?1:mode==3?4:mode==4?1:3;
  bubble.SelectOutput(next);
 }
 void ReleaseSwitch(){
  Input.UnregisterHotKey(Handle,9);if(switchKey)Input.UnregisterHotKey(Handle,8);switchKey=false;waitingSwitch=false;
 }
 void SetLocked(bool locked,Mood result=Mood.Unsure){wave.mascot.Set(locked?Mood.Think:result);status.SetPhase(locked?Mood.Think:result);box.ReadOnly=locked;wave.live=false;wave.Invalidate();
  engines.Enabled=output.Enabled=style.Enabled=smart.Enabled=profiles.Enabled=second.Enabled=dot.Enabled=editProfile.Enabled=actions.Enabled=!locked;
 }
 void Display(string text,int d){
  updatingText=true;box.Font=d==3?churchFont:bodyFont;
  box.Text=text.Replace("\r\n","\n").Replace("\n","\r\n");
  box.SelectionStart=0;box.ScrollToCaret();updatingText=false;
 }
 async Task<string> FinalizeText(string raw,string lang,int d,int m,bool ai){
  if(string.IsNullOrWhiteSpace(raw))return "";
  lastRaw=raw;lastLang=lang;reviewing=false;
  string result;
  try{result=await Transform(raw,lang,d,m,ai,false);}
  catch{Display(Readable(raw),0);throw;}
  if(string.IsNullOrWhiteSpace(result)){Display(Readable(raw),0);throw new Exception("Пустой результат. Оригинал сохранён.");}
  if(!discardResult||!finishingSpeech)Display(result,d);return result;
 }
 static string Readable(string t){return t.Replace("\ue000","").Replace("\ue001","");}
 async void Repeat(){
  if(busy||mic!=null)return;
  if(lastRaw=="" && box.TextLength==0){status.Text="Сначала запишите или вставьте текст";return;}
  Mood outcome=Mood.Unsure;busy=true;SetLocked(true);status.Text="Обрабатываю…";
  try{
   string raw=lastRaw==""?box.Text:lastRaw;
   string processed=await FinalizeText(raw,lastRaw==""?codes[langs.SelectedIndex]:lastLang,output.SelectedIndex,style.SelectedIndex,smart.Checked);
   if(processed!="")outcome=Mood.Happy;
   BriefStatus("Готово · "+style.Text);
  }catch(Exception ex){status.Text="Ошибка обработки";tip.Text=ex.Message;}
  finally{busy=false;SetLocked(false,outcome);}
 }
 [DllImport("user32")]static extern bool SetForegroundWindow(P h);
 void ReviewInsertFailed(string message){
  OpenPanel();
  if(!copyOnFailure.Checked)status.Text=message;
  else if(TryCopyResult())BriefStatus(copiedStatus);
  else status.Text=clipboardBusy;
 }
 async void Review(){
  if(!reviewing||box.TextLength==0)return;
  var field=reviewTarget;
  if(!SetForegroundWindow(field.Window)){ReviewInsertFailed("Окно недоступно · скопируйте текст");return;}
  Func<bool> cancelled=()=>IsDisposed||exitRequested||busy||!reviewing||reviewTarget!=field;
  await Task.Delay(180);
  if(cancelled())return;
  bool ok=await Input.Insert(field,box.Text,cancelled);
  if(cancelled())return;
  if(ok){reviewing=false;BriefStatus("Текст введён");}
  else ReviewInsertFailed("Поле сменилось · скопируйте текст");
 }
}

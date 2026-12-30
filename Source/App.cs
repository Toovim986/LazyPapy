using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
using System.Text.RegularExpressions;
using P=System.IntPtr;

partial class App:Form {
 Voice voice;
 Mic mic;
 int playbackMode=2;
 readonly PlaybackGuard playback=new PlaybackGuard();
 void EndCapture(){
  var input=mic;mic=null;
  try{if(input!=null)input.Dispose();}finally{playback.Dispose();}
 }
 Bubble bubble=new Bubble();
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer{Interval=25};
 readonly Timer frames=new Timer{Interval=15};
 PromptStatus status;Label tip;
 TranscriptBox box=new TranscriptBox();
 ComboBox langs=new ComboBox();
 CheckBox dot=new CheckBox();
 readonly CheckBox copyOnFailure=new CheckBox();
 Action<string> writeClipboard=Clipboard.SetText;
 ComboBox sources=new ComboBox(); System.Collections.Generic.Dictionary<string,string> inputs=Mic.Inputs(); int key,esc=27;
 bool held,busy,registered,opening,abortOpen; DateTime pressed;
 DateTime started;
 P target; // Initial screen for the recording overlay only.
 readonly string[] codes=Voice.Languages;
 Color ink=PaintKit.Ink,teal=PaintKit.Violet;
 const bool test=false;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [STAThread] static void Main(string[] args){
  if(args.Length==1&&args[0]=="--playback-guard"){PlaybackGuard.Run();return;}
  string root=AppDomain.CurrentDomain.BaseDirectory;
  Directory.SetCurrentDirectory(File.Exists(Path.Combine(root,"discover.py"))?root:Path.Combine(root,"dist"));
  SetProcessDPIAware();Application.EnableVisualStyles();
  
  bool first;
  using(var restore=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\LazyPapy.ShowPanel"+(test?"Test":"")))
  using(var guard=new System.Threading.Mutex(true,"Local\\LazyPapy Core"+(test?"Test":""),out first)){
   if(!first){restore.Set();return;}
   try{
    var app=new App();
    if(args.Contains("--tray"))app.Shown+=(s,e)=>app.ToTray();
    app.timer.Tick+=(s,e)=>{if(restore.WaitOne(0))app.OpenPanel();};
    Application.Run(app);
   }catch(Exception ex){MessageBox.Show(ex.Message,"LazyPapy Core");}
  }
 }
 T Place<T>(T c,int x,int y,int w,int h) where T:Control{
  c.SetBounds(x,y,w,h);Controls.Add(c);return c;
 }
 Label Caption(string text,int x,int y,int w,int h,float size,bool bold){
  return Place(new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)},x,y,w,h);
 }
 Button ActionButton(string name,int x,int y,int w,bool primary,Action click){
  var b=Place(new Soft{primary=primary,FlatStyle=FlatStyle.Flat,Text=name,BackColor=primary?teal:Color.FromArgb(227,239,237),ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand},x,y,w,36);
  b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>click();return b;
 }
 public App(){
  bubble.mascot=wave.mascot;
  Text="LazyPapy Core 1.3.4";Font=new Font("Segoe UI",10);ForeColor=ink;BackColor=Color.FromArgb(247,250,249);
  ClientSize=new Size(514,583);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  Icon=Theme.AppIcon();tray.Icon=Icon;tray.Text=Text;Design();
  ReadEngine();SetupPanel(File.Exists("preferences.txt")?File.ReadAllLines("preferences.txt"):new string[0]);
  status.TextChanged+=(s,e)=>{returnToMode.Stop();status.ForeColor=teal;};
  returnToMode.Tick+=(s,e)=>{returnToMode.Stop();ShowMode();};
  LocationChanged+=(s,e)=>PaintLight(true);
  SizeChanged+=(s,e)=>PaintLight(true);
  VisibleChanged+=(s,e)=>PaintLight(true);
  AutoScroll=false;Shown+=(a,b)=>{var r=Screen.FromControl(this).WorkingArea;if(Height>r.Height||Width>r.Width){AutoScroll=true;Size=new Size(Math.Min(Width+22,r.Width),Math.Min(Height,r.Height));CenterToScreen();}};
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  tray.BalloonTipClicked+=OpenNotification;
  tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)OpenPanel();};
  tray.ContextMenu=new ContextMenu(new[]{new MenuItem("Открыть LazyPapy Core",(s,e)=>OpenPanel()),new MenuItem("Выйти полностью",(s,e)=>ExitFromTray())});
  tray.Visible=true;
  Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized)ToTray();};
  AllowDrop=true;DragEnter+=(a,b)=>{if(b.Data.GetDataPresent(DataFormats.FileDrop))b.Effect=DragDropEffects.Copy;};DragDrop+=async(a,b)=>await ImportWav(((string[])b.Data.GetData(DataFormats.FileDrop))[0]); Shown+=async (s,e)=>{
   try{
    voice=await Task.Run(()=>new Voice());
    if(IsDisposed){voice.Dispose();return;}
    
    record.Enabled=true;Bind();Save();DiscoverAtStartup();
    var refreshModels=new Timer{Interval=10000};
    refreshModels.Tick+=(sender,args)=>{if(Visible)DiscoverAtStartup();};
    VisibleChanged+=(sender,args)=>{if(Visible)DiscoverAtStartup();};
    Disposed+=(sender,args)=>refreshModels.Dispose();
    refreshModels.Start();
    langs.SelectedIndexChanged+=(a,b)=>Save();dot.CheckedChanged+=(a,b)=>Save();
    Application.AddMessageFilter(this);timer.Tick+=(a,b)=>{PollChord();TickAudio();SwitchTick();
     if(pendingNotice!=null&&!busy&&!opening&&mic==null&&!configuring){var phrase=pendingNotice;pendingNotice=null;ShowPhrase(phrase);}};timer.Start();
    frames.Tick+=(a,b)=>{
     if(Visible)PaintLight();
     if(bubble.Visible)bubble.Pulse();
     if(wave.mascot.NeedsFrame){
      if(wave.Visible && WindowState!=FormWindowState.Minimized)wave.Invalidate();
      if(bubble.Visible)bubble.RefreshFace();
     }};frames.Start();box.Focus();
   }catch(Exception ex){status.Text="Ошибка запуска";tip.Text=ex.Message;}
  };
 }
 void BeginStream(){
  stream.Begin();
 }
 async Task ImportWav(string file){
  if(configuring||busy||mic!=null||voice==null)return;
  settingsPanel.Hide();wave.Show();dock.Collapse();Mood outcome=Mood.Unsure;busy=true;SetLocked(true);status.Text="Распознаю WAV…";BeginStream();string lang=codes[langs.SelectedIndex];
  try{
   string result=await Task.Run(()=>{
    using(var r=new BinaryReader(File.OpenRead(file))){
     if(r.ReadUInt32()!=0x46464952)throw new Exception("Нужен WAV");
     r.ReadUInt32();if(r.ReadUInt32()!=0x45564157)throw new Exception("Нужен WAV");
     int ch=0,hz=0;
     while(r.BaseStream.Position+8<=r.BaseStream.Length){
      uint id=r.ReadUInt32();int n=r.ReadInt32();long end=r.BaseStream.Position+n;
      if(n<0||end>r.BaseStream.Length)break;
      if(id==0x20746d66){
       if(r.ReadUInt16()!=1)break;
       ch=r.ReadUInt16();hz=r.ReadInt32();r.ReadInt32();r.ReadInt16();
       if(ch<1||ch>2||hz<16000||hz>192000||r.ReadInt16()!=16)break;
      }
      if(id==0x61746164 && hz>0){
       voice.Start(lang);int phase=0,count=0;double sum=0;
       var a=new System.Collections.Generic.List<float>();
       while(r.BaseStream.Position+ch*2<=end){
        for(int i=0;i<ch;i++)sum+=r.ReadInt16()/32768.0;
        count+=ch;phase+=16000;
        if(phase>=hz){a.Add((float)(sum/count));sum=0;count=0;phase-=hz;}
        if(a.Count==3200){
         string fragment=Readable(voice.Push(a.ToArray()));a.Clear();
         if(fragment.Length>0)BeginInvoke(new Action(()=>stream.UpdateText(fragment)));
        }
       }
       if(a.Count>0)voice.Push(a.ToArray());return voice.Finish();
      }
      r.BaseStream.Position=end+(n&1);
     }
     throw new Exception("Нужен WAV PCM 16 бит, от 16 кГц");
    }
   });
   string processed=await FinalizeText(result,lang,output.SelectedIndex,style.SelectedIndex,smart.Checked);
   if(processed!="")outcome=Mood.Happy;
   if(processed=="")status.Text="Речь не обнаружена";else BriefStatus("Запись распознана");
  }catch(Exception ex){status.Text=ex.Message;}finally{stream.Finish();voice.Reset();busy=false;SetLocked(false,outcome);}
 }
 readonly MiniLayer panelLight=new MiniLayer(false);
 readonly System.Diagnostics.Stopwatch glowTime=System.Diagnostics.Stopwatch.StartNew();
 readonly Timer returnToMode=new Timer{Interval=2300};
 long nextLight;
 bool lightMoving;
 int SelectedMode{get{return Math.Max(0,style.SelectedIndex);}}
 void ShowMode(){
  if(registered&&!assigning&&mic==null&&!opening&&!busy){
   status.Text=Segments.hints[SelectedMode];
   status.ForeColor=bubble.ModeColor(SelectedMode);
  }
 }
 void BriefStatus(string text){
  status.Text=text;returnToMode.Stop();returnToMode.Start();
 }
 void UpdateMode(){
  if(style.SelectedIndex<0)return;
  dock.Highlight=bubble.ModeColor(SelectedMode);dock.Invalidate();
  ShowMode();PaintLight(true);
 }
 void PaintLight(bool force=false){
  if(panelLight.IsDisposed)return;
  if(!Visible||WindowState==FormWindowState.Minimized||SystemInformation.HighContrast){
   if(panelLight.Visible)panelLight.Hide();
   return;
  }
  long now=glowTime.ElapsedMilliseconds;
  if(!force&&(now<nextLight||(!lightMoving&&!PaintKit.Motion&&panelLight.Visible)))return;
  nextLight=now+30;lightMoving=PaintKit.Motion;
  double phase=lightMoving?glowTime.Elapsed.TotalSeconds*Math.PI/2:0;
  float z=Width/526f;
  panelLight.PaintLayer(this,new Rectangle(Left,Bottom,Width,(int)Math.Ceiling(35*z)),z,
   g=>Bubble.DrawGlow(g,phase,SelectedMode));
 }
 bool exitRequested;
 void ToTray(){
  DynamicMenu.Dismiss(this);
  // Keep the stop/cancel controls available for a recording begun in this window.
  if(mic!=null&&!busy&&!bubble.Visible){
   string line=bubble.line,converted=bubble.converted;
   bubble.Pop(target);bubble.line=line;bubble.converted=converted;
  }
  Hide();
  if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
 }
 async void ExitFromTray(){
  if(exitRequested)return;
  exitRequested=true;
  if(opening)abortOpen=true;
  if(finishingSpeech)discardResult=true;
  while(busy&&!IsDisposed)await Task.Delay(50);
  if(!IsDisposed)Close();
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool ShowWindow(P window,int command);
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetWindowPos(P window,P after,int x,int y,int width,int height,uint flags);
 string notifiedPhrase;
 void OpenNotification(object sender,EventArgs args){
  if(IsDisposed||exitRequested||configuring)return;
  string phrase=notifiedPhrase;
  if(string.IsNullOrEmpty(phrase)){OpenPanel();return;}
  if(busy||opening||mic!=null){
   // Do not steal focus from an in-progress dictation.
   pendingNotice=phrase;return;
  }
  ShowPhrase(phrase);
 }
 string pendingNotice;
 void ShowPhrase(string phrase){
  if(exitRequested||IsDisposed)return;
  settingsPanel.Hide();wave.Show();dock.Collapse();
  OpenPanel();
  stream.RevealPhrase(phrase);
 }
 void OpenPanel(){
   if(exitRequested||IsDisposed)return;
   if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
   if(!Screen.AllScreens.Any(s=>Rectangle.Intersect(s.WorkingArea,Bounds).Width>=80&&Rectangle.Intersect(s.WorkingArea,Bounds).Height>=60)){
    var area=Screen.FromPoint(Cursor.Position).WorkingArea;
    Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
   }
   if(!Visible)Show();
   if(WindowState==FormWindowState.Minimized)ShowWindow(Handle,4);
   SetWindowPos(Handle,P.Zero,0,0,0,0,0x0001|0x0002|0x0010);
   Activate();if(box.Visible)box.Focus();
 }
 void Save(){try{File.WriteAllLines("preferences.txt",new[]{codes[langs.SelectedIndex],remote?"DualSuperButton":((Keys)key).ToString(),dot.Checked?"1":"0",sources.Text,"v4",mods.ToString(),output.SelectedIndex.ToString(),style.SelectedIndex.ToString(),smart.Checked?"1":"0",profiles.Checked?"1":"0",second.Checked?"1":"0",PaintKit.Effects?"1":"0","2",wave.mascot.SetIndex.ToString(),playbackMode.ToString(),copyOnFailure.Checked?"1":"0"});}catch{status.Text="Настройки не сохранены";}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x112 && (m.WParam.ToInt64()&0xfff0)==0xf020){ToTray();return;}
  if(m.Msg==0xFF && (remote||assigning) && dual.Receive(m.LParam))DualPressed();
  if(m.Msg==0x312){
   int id=m.WParam.ToInt32();
   if(id==8){EnterKey();return;}
   if(id==9){if(mic!=null&&!busy)Cancel("Отменено",Mood.Idle);return;}
   if(id==2){if(finishingSpeech){discardResult=true;bubble.line="Отменено · результат не будет вставлен";bubble.Invalidate();return;}if(opening)abortOpen=true;else if(mic!=null && !busy)Cancel("Отменено",Mood.Idle);return;}
   if(id==hotId && !remote && !IsAltShift){if(assigning)EndAssignment();else Trigger();}
   return;
  }
  base.WndProc(ref m);
 }
 async Task<Mic> Connect(){
  string endpoint=inputs[sources.Text];
  var ready=Task.Run(()=>new Mic(endpoint,false));
  if(await Task.WhenAny(ready,Task.Delay(4000))!=ready){
   var cleanup=ready.ContinueWith(t=>{if(t.Status==TaskStatus.RanToCompletion)t.Result.Dispose();else GC.KeepAlive(t.Exception);});
   throw new Exception("Нет ответа от микрофона");
  }
  return await ready;
 }
 P DictationTarget(){
  var window=Input.GetForegroundWindow();
  return stream.IsHandleCreated&&window==stream.Handle?Handle:window;
 }
 bool compactCapture;
 async void BeginCapture(bool shortcut){
  busy=true;

  target=DictationTarget();
  compactCapture=shortcut||!Visible;
  settingsPanel.Hide();wave.Show();dock.Collapse();Resolve();SetLocked(true);reviewing=false;rev++;lastPreview="";waitingSwitch=false;
  sources.Enabled=langs.Enabled=hot.Enabled=false;
  status.Text="Подключаю микрофон…";tip.Text="Дождитесь индикатора записи.";
  try{
   opening=true;abortOpen=false;held=!remote;pressed=DateTime.UtcNow;Input.RegisterHotKey(Handle,2,0x4000,esc);if(compactCapture||target!=Handle){
    bubble.StyleName=styles[mode];bubble.Pop(target,true);
   }
   var input=await Connect();
   if(IsDisposed||abortOpen){input.Dispose();if(!IsDisposed)Cancel("Отменено",Mood.Idle);return;}
   bool quiet=await playback.Start(playbackMode);
   if(IsDisposed){input.Dispose();playback.Dispose();return;}
   mic=input;opening=false;if(abortOpen){Cancel("Отменено",Mood.Idle);return;}
   if(compactCapture&&Visible)ToTray();
   mic.Start();
   voice.Start(speech);bubble.meter.Reset();wave.level=0;wave.live=true;wave.mascot.Set(Mood.Listen);status.SetPhase(Mood.Listen);started=DateTime.UtcNow;
   switchKey=second.Checked && style.Items.Count==5 && (remote||key!=13) && Input.RegisterHotKey(Handle,8,0x4000,13);
   if(switchKey && remote)Input.RegisterHotKey(Handle,9,0x400a,13);
   bubble.enterActive=switchKey;bubble.warning=second.Checked&&!switchKey;
   bubble.dest=dest;bubble.StyleName=styles[mode];

   tip.Text=switchKey?"Enter меняет язык. Двойное нажатие возвращает оригинал. Esc отменяет.":"На панели можно сменить обработку. Esc отменяет запись.";status.Text="Слушаю…";record.Text="■";style.Enabled=true;BeginStream();if(!quiet)tip.Text="Не удалось приглушить все выходы Windows.";if(compactCapture||target!=Handle)bubble.Pop(target);else{bubble.line="Говорите…";bubble.converted="";}busy=false;
  }catch(Exception ex){Cancel("Проверьте микрофон");tip.Text="Ошибка "+ex.HResult.ToString("X")+" · Выберите другой вход или перетащите WAV.";}
 } void Feed(float[] data){
  bubble.meter.Push(data);
  string line=voice.Push(data);if(line!=""){bubble.line=Readable(line);stream.UpdateText(bubble.line);bubble.UpdateWords();}
 }
 void TickAudio(){
  if(opening && held && !TriggerHeld()){held=false;if((DateTime.UtcNow-pressed).TotalMilliseconds>=380)abortOpen=true;} if(mic==null)return;
  try{
   var age=DateTime.UtcNow-started;
   if(held && !TriggerHeld()){held=false;if((DateTime.UtcNow-pressed).TotalMilliseconds>=380){Stop();return;}}
   if(age.TotalMinutes>=10){Stop();return;}
   mic.Drain(false,Feed);bubble.meter.Tick();
   float level=bubble.meter.Level;
   if(wave.level!=level){wave.level=level;wave.Invalidate();}
   bubble.clock=age.ToString(@"mm\:ss");status.Text="●   Слушаю     "+bubble.clock;bubble.Invalidate();
  }catch(Exception ex){Cancel(ex.Message);}
 }
 bool TryCopyResult(){
  if(box.TextLength==0)return false;
  try{writeClipboard(box.Text);return true;}
  catch(System.Runtime.InteropServices.ExternalException){return false;}
 }
 const string copiedStatus="Текст скопирован · нажмите Ctrl+V";
 const string clipboardBusy="Буфер обмена занят · фраза в LazyPapy";
 void Cancel(string message,Mood outcome=Mood.Unsure,bool ready=false){RefreshBadge();stream.Finish();record.Text="●";opening=false;ReleaseSwitch();SetLocked(false,outcome);rev++;
  finishingSpeech=false;Input.UnregisterHotKey(Handle,2);
  EndCapture();voice.Reset();bubble.Dismiss();busy=false;
  sources.Enabled=langs.Enabled=hot.Enabled=true;
  if(message==copiedStatus||message=="Фраза готова"||message=="Текст введён"||message=="Отменено")BriefStatus(message);
  else status.Text=message;
  tip.Text="";
  if((!Visible||ready&&compactCapture)&&message!="Отменено"&&message!="Текст введён"){
   notifiedPhrase=ready?box.Text:null;
   string title=ready?(outcome==Mood.Happy?"Фраза готова":message):"LazyPapy Core";
   string body=ready?"Нажмите, чтобы открыть текст в LazyPapy.":message;
   if(message==copiedStatus){title="Текст скопирован";body="Выберите поле и нажмите Ctrl+V для вставки.";}
   tray.ShowBalloonTip(2200,title,body,ToolTipIcon.Info);
  }
 }
 static bool MissingData(string original,string translated){
  return Regex.Matches(original,@"https?://[^\s]+|[\w.+-]+@[\w.-]+|\d+(?:[.:,]\d+)*").Cast<Match>()
    .Any(m=>!translated.Contains(m.Value.TrimEnd('.',',')));
 }
 bool finishingSpeech,discardResult;
 async void Stop(){
  // Select the recipient at stop, before draining audio or waiting for transcription.
  var window=DictationTarget();
  bool own=window==Handle;
  var destination=Input.CaptureField(own?P.Zero:window);
  DynamicMenu.Dismiss(bubble);style.Enabled=false;finishingSpeech=true;status.Text="Обрабатываю…";discardResult=false;busy=true;rev++;ReleaseSwitch();
  try{
   try{mic.Drain(true,Feed);}finally{EndCapture();}
   wave.live=false;wave.mascot.Set(Mood.Think);status.SetPhase(Mood.Think);wave.Invalidate();
   bubble.finishing=true;bubble.line=dest>=2||mode>=2||(contextual&&dest==1)?"Обрабатываю текст…":"Уточняю текст…";bubble.Invalidate();
   string raw=await Task.Run(()=>voice.Finish());
   if(discardResult){Cancel("Отменено",Mood.Idle);return;}
   string result=await FinalizeText(raw,speech,dest,mode,contextual);
   if(discardResult){Cancel("Отменено",Mood.Idle);return;}
   if(result==""){Cancel("Речь не обнаружена");return;}
   if(mode>=2 && MissingData(Readable(raw),result)){
    Cancel("Проверьте текст",Mood.Unsure,true);if(!compactCapture)OpenPanel();tip.Text="Числа, ссылка или адрес могли измениться. Автовставка остановлена.";return;
   }
   var field=await destination;
   if(discardResult){Cancel("Отменено",Mood.Idle);return;}
   if(mode==4){
    reviewTarget=field;reviewing=field!=null;
    Cancel("Черновик ЦСЯ · проверьте текст",Mood.Unsure,true);if(!compactCapture)OpenPanel();
    tip.Text="Экспериментальный перевод. Сверьте смысл и написание перед вставкой.";return;
   }
   bool ok=await Input.Insert(field,result,()=>discardResult);
   if(discardResult){Cancel("Отменено",Mood.Idle);return;}
   if(ok){Cancel("Текст введён",Mood.Happy);return;}
   if(copyOnFailure.Checked){
    if(TryCopyResult())Cancel(copiedStatus,Mood.Happy,true);
    else Cancel(clipboardBusy,Mood.Unsure,true);
   }else Cancel(own?"Фраза готова":"Фраза в LazyPapy Core. Скопируйте её",Mood.Happy,true);
  }catch(Exception ex){Cancel("Не удалось обработать фразу");tip.Text=ex.Message;if(!compactCapture)OpenPanel();}
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(e.CloseReason==CloseReason.UserClosing&&!exitRequested){
   e.Cancel=true;ToTray();return;
  }
  if(e.CloseReason==CloseReason.UserClosing&&busy){e.Cancel=true;return;}
  tray.Visible=false;
  ReleaseSwitch();processor.Dispose();dual.Listen(Handle,false);Application.RemoveMessageFilter(this);timer.Stop();frames.Dispose();Input.UnregisterHotKey(Handle,hotId);Input.UnregisterHotKey(Handle,2);
  modelUpdates.Dispose();returnToMode.Dispose();panelLight.Dispose();
  EndCapture();if(voice!=null)voice.Dispose();tray.Dispose();stream.Dispose();bubble.Dispose();base.OnFormClosing(e);
 }
}

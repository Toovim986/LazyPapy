using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Linq;
partial class Bubble:Form{
 public Mascot mascot;
 public string line="",clock="",converted="";
 public int limit=2;public int dest; public bool finishing,enterActive,warning;
 public Action<int> SelectOutput;public Action Abort;

 float scale=1;
 public readonly SpeechWave meter=new SpeechWave();
 readonly string[] labels={"Дословно","Грамотно","Редактор","English","ЦСЯ"};
 Font small,normal;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000088;return c;}}
 protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=(IntPtr)3;return;}base.WndProc(ref m);}
 public Bubble(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;DoubleBuffered=true;
  BackColor=Color.FromArgb(25,26,30);Cursor=Cursors.Hand;
  using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,(Screen.PrimaryScreen.WorkingArea.Width-12)/526f);
  ClientSize=new Size((int)(526*scale),(int)(68*scale));
  small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);normal=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel);
  index=1;words.Accent=Accent;
  fade.Tick+=(s,e)=>ShowHint();
  VisibleChanged+=(s,e)=>{if(!Visible){HideHint();light.Hide();}};
  MouseDown+=Press;words.Visible=false;words.Enabled=false;Controls.Add(words);
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
 public void RefreshFace(){
  Invalidate(new Rectangle((int)(4*scale),Height-(int)(65*scale),(int)(62*scale),(int)(62*scale)));
 }
 public void Dismiss(){DynamicMenu.Dismiss(this);words.Hide();preview=false;Hide();}
 public void Pop(IntPtr destination,bool connecting=false){
  StartPosition=FormStartPosition.Manual;HideHint();preview=false;LayoutCapsule();
  clock="00:00";finishing=connecting;converted="";
  line=connecting?"Подключаю микрофон…":"Говорите…";
  meter.Reset();
  var screen=destination==IntPtr.Zero?Screen.FromPoint(Cursor.Position):Screen.FromHandle(destination);
  var area=screen.WorkingArea;
  Location=new Point(area.Left+(area.Width-Width)/2,Math.Max(area.Top,area.Bottom-Height-45));
  if(!Visible)Show();
  // HWND_TOPMOST, SWP_NOACTIVATE | SWP_SHOWWINDOW. Keep the insertion caret in its app.
  SetWindowPos(Handle,new IntPtr(-1),Left,Top,Width,Height,0x10|0x40);
  Light();Invalidate();Update();
 }
 public Action Done;
 readonly StreamView words=new StreamView();
 public void UpdateWords(){if(preview)words.UpdateText(line);}

 bool preview;
 void LayoutCapsule(){
  int bottom=Bottom;int height=68+(preview?122:0);
  ClientSize=new Size((int)(526*scale),(int)(height*scale));Top=bottom-Height;
  Theme.Shape(this,(int)(34*scale));
  words.SetBounds((int)(10*scale),(int)(10*scale),(int)(506*scale),(int)(86*scale));
  Theme.Shape(words,(int)(23*scale));
  if(!preview)words.Hide();Invalidate();
 }
 void Press(object sender,MouseEventArgs e){
  int x=(int)(e.X/scale),y=(int)(e.Y/scale);
  if(e.Button==MouseButtons.Right){Abort();return;}
  if(e.Button!=MouseButtons.Left)return;

  if(y<(int)(Height/scale)-69)return;
  if(x>=485){Abort();return;}if(finishing)return;
  if(x>=428){Done();return;}
  if(x>=286){
   HideHint();
   var bounds=RectangleToScreen(new Rectangle((int)(289*scale),Height-(int)(53*scale),(int)(138*scale),(int)(38*scale)));
   DynamicMenu.ShowList(this,bounds,StyleName,labels.Take(limit).ToArray(),Array.IndexOf(labels,StyleName),i=>{if(!finishing)SelectOutput(i);},true);return;
  }else{HideHint();preview=!preview;if(preview){words.Begin();if(line!="Говорите…")UpdateWords();}}
  LayoutCapsule();
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.ScaleTransform(scale,scale);g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.SmoothingMode=SmoothingMode.AntiAlias;
  Frame(g);
  if(preview){
   Draw(g,Tail(converted,56),small,Accent,18,96,490,15,true);
   g.TranslateTransform(0,122);
  }
  mascot.Draw(g,35,34,54);

  if(finishing)Draw(g,line,small,Accent,60,8,220,52,true);
  else{
   meter.Draw(g,Accent);
   Draw(g,clock,normal,Theme.Muted,214,9,65,50,true);
  }
  Stroke(g,C(0x444651),1,286,17,286,51);
  Draw(g,StyleName,modeFont,Accent,294,8,110,50,true);DynamicMenu.Bars(g,406,34,1,0,Accent);
  g.FillEllipse(Brushes.White,437,14,40,40);PaintKit.Fill(g,BackColor,450,27,14,14,3);
  Stroke(g,Theme.Muted,1.6f,495,29,505,39);Stroke(g,Theme.Muted,1.6f,505,29,495,39);
 }
 static string Tail(string t,int n){t=t.Replace("\n"," ");return t.Length>n?"…"+t.Substring(t.Length-n):t;}
 static void Draw(Graphics g,string t,Font f,Color c,int x,int y,int w,int h,bool center){
  using(var b=new SolidBrush(c))using(var format=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(t,f,b,new RectangleF(x,y,w,h),format);
 }
}
partial class App{
 readonly PrivateFontCollection fonts=new PrivateFontCollection();
 Font bodyFont=new Font("Segoe UI",14),churchFont;
 Soft actions;
 void OpenTextActions(){
  string[] items={"Исходник","Обработать снова","Копировать","Очистить"};
  if(reviewing)items=items.Concat(new[]{"Вставить черновик"}).ToArray();
  DynamicMenu.ShowList(actions,actions.RectangleToScreen(actions.ClientRectangle),"Действия с текстом",items,-1,RunTextAction,false);
 }
 void RunTextAction(int index){
  if(busy||mic!=null)return;
  switch(index){
   case 0:
    if(lastRaw==""){status.Text="Нет исходной диктовки";return;}
    Display(Readable(lastRaw),0);reviewing=false;status.Text="Исходная диктовка";break;
   case 1:Repeat();break;
   case 2:
    if(box.TextLength==0){status.Text="Нет текста для копирования";return;}
    try{Clipboard.SetText(box.Text);BriefStatus("Текст скопирован");}
    catch(System.Runtime.InteropServices.ExternalException){status.Text="Буфер обмена занят";}
    break;
   case 3:lastRaw="";box.Clear();reviewing=false;ShowMode();break;
   case 4:Review();break;
  }
 }
 void SetupPanel(string[] settings){
  wave.mascot.SetIndex=At(settings,13,int.MaxValue,2);
  churchFont=bodyFont;second.Checked=settings.ElementAtOrDefault(10)=="1";PaintKit.Effects=settings.ElementAtOrDefault(11)!="0";
  langs.AccessibleName="Язык речи";style.AccessibleName="Обработка";sources.AccessibleName="Микрофон";box.AccessibleName="Текст";
  foreach(var c in new[]{langs,output,style,sources})c.DropDownStyle=ComboBoxStyle.DropDownList;
  langs.Items.AddRange(new[]{"Русский","Русский + English","English"});
  output.Items.AddRange(outputs);style.Items.AddRange(styles);
  var language=Pick(langs,34,400,145);language.bar=true;Place(hot,369,400,160,37);
  dock=Place(new Segments(style),22,325,576,50);
  engines=Place(new Soft{arrow=true,AccessibleName="Движок",AccessibleRole=AccessibleRole.ButtonDropDown},188,400,172,37);engines.Click+=(s,e)=>ChooseEngine();SetEngine();
  // Give the bilingual label extra space only when selected, preserving DPI scaling.
  layoutSelector=()=>{
   float scale=hot.Width/160f;
   language.Width=showSelector?(int)Math.Round((langs.SelectedIndex==1?197:145)*scale):hot.Left-language.Left-(int)Math.Round(9*scale);
   if(!showSelector)return;
   int gap=(int)Math.Round(9*scale);
   engines.SetBounds(language.Right+gap,hot.Top,hot.Left-language.Right-2*gap,hot.Height);
  };
  langs.SelectedIndexChanged+=(s,e)=>layoutSelector();
  modelUpdates.Tick+=(s,e)=>{
   if(!DynamicMenu.IsOpen(engines)){modelUpdates.Stop();return;}
   RenderModels();
  };
  record=ActionButton("●",284,240,52,false,RecordClick);
  record.BringToFront();record.Height=52;record.AccessibleName="Начать запись";record.Enabled=false;
  status.Button=(Soft)record;status.Button.StopScale=0;
  actions=Place(new Soft{arrow=true,bar=true,AccessibleName="Действия с текстом",AccessibleRole=AccessibleRole.ButtonDropDown},539,398,42,41);
  actions.Click+=(s,e)=>OpenTextActions();
  ((Soft)hot).bar=((Soft)engines).bar=true;
  langs.SelectedIndex=Math.Max(0,Array.IndexOf(codes,settings.ElementAtOrDefault(0)));SetupKey(settings);
  output.SelectedIndex=0;style.SelectedIndex=At(settings,7,style.Items.Count,1);
  dot.Checked=settings.ElementAtOrDefault(2)=="1";dot.Text="Без точки в конце";Place(dot,34,190,204,32);
  editProfile=ActionButton("Справка",223,249,168,false,()=>System.Diagnostics.Process.Start("notepad.exe","README.txt"));
  sources.Items.AddRange(inputs.Keys.ToArray());
  sources.SelectedIndex=Math.Max(0,sources.Items.IndexOf(settings.ElementAtOrDefault(3)??""));
  box.Multiline=true;box.Font=bodyFont;box.MaxLength=0;box.BorderStyle=BorderStyle.None;box.BackColor=BackColor;box.ForeColor=ink;
  Place(box,32,274,238,42);
  box.TextChanged+=(a,b)=>{if(!updatingText&&!busy&&mic==null){lastRaw=box.Text;lastLang=codes[langs.SelectedIndex];}
  };
  stream=new TranscriptWindow(this,wave,dock,tip,box);
  EventHandler positionRecord=(s,e)=>record.Top=tip.Visible&&!string.IsNullOrEmpty(tip.Text)?tip.Bottom:status.Bottom+(int)Math.Round(8*dock.Width/576f);
  tip.VisibleChanged+=positionRecord;tip.TextChanged+=positionRecord;
  playbackMode=At(settings,14,3,2);
  Preferences();
  foreach(Control c in Controls)if(c!=dock)c.MouseDown+=(s,e)=>dock.Collapse();
  output.SelectedIndexChanged+=(s,e)=>Save();
  sources.SelectedIndexChanged+=(s,e)=>Save();
  // Both panels use the same selection, including when another app has focus.
  bubble.SelectOutput=i=>{
   if(i>=0&&i<style.Items.Count)style.SelectedIndex=i;
  };
  style.SelectedIndexChanged+=(s,e)=>{
   int i=style.SelectedIndex;
   if(i<0)return; // SetEngine clears the list before rebuilding it.
   mode=i;
   bubble.StyleName=styles[i];
   rev++;lastPreview="";bubble.converted="";bubble.Invalidate();
   Save();RefreshBadge();UpdateMode();
   if(mic==null)tip.Text=i==4?"ЦСЯ — экспериментальный черновик. Проверьте текст перед вставкой.":"";
  };
  UpdateMode();
  bubble.Done=()=>{if(mic!=null&&!busy)Stop();};
  bubble.Abort=()=>{if(opening){abortOpen=true;return;}if(finishingSpeech){discardResult=true;bubble.line="Отменено";bubble.Invalidate();}else if(mic!=null&&!busy)Cancel("Отменено",Mood.Idle);};
  var help=new ToolTip{AutoPopDelay=9000};
  Disposed+=(s,e)=>help.Dispose();
  help.SetToolTip(actions,"Действия с текстом");
  hot.TextChanged+=(s,e)=>help.SetToolTip(record,Instructions());
  help.SetToolTip(record,Instructions());
  help.SetToolTip(hot,"Назначить клавишу или кнопку 8BitDo");
  help.SetToolTip(wave,"Начать или остановить диктовку");
 }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A native edit control keeps selection, keyboard navigation and wrapping in sync.
sealed class TranscriptBox : TextBox {
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 public int LinesWrapped { get{return (int)SendMessage(Handle,0xBA,IntPtr.Zero,IntPtr.Zero);} }
 public int First { get{return (int)SendMessage(Handle,0xCE,IntPtr.Zero,IntPtr.Zero);} }
 public int PageSize=1;
 public int Limit { get{return Math.Max(0,LinesWrapped-PageSize);} }
 public void ScrollTo(int line){
  int delta=Math.Max(0,Math.Min(Limit,line))-First;
  if(delta!=0)SendMessage(Handle,0xB6,IntPtr.Zero,(IntPtr)delta);
  if(Parent!=null)Parent.Invalidate();
 }
 int wheel;
 public void Roll(int delta){
  wheel+=delta;
  int steps=wheel/120;wheel%=120;
  int lines=SystemInformation.MouseWheelScrollLines;
  ScrollTo(First-steps*(lines<0?PageSize:lines));
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x20A){Roll((short)(m.WParam.ToInt64()>>16));return;}
  base.WndProc(ref m);
  if((m.Msg==0x100||m.Msg==0x102||m.Msg==0x115||m.Msg==0x200&&Capture||m.Msg==0xF)&&Parent is TranscriptWindow)
   Parent.Invalidate();
 }
}

sealed class TranscriptCopy : Button {
 readonly Timer reset=new Timer{Interval=1400};
 readonly ToolTip hint=new ToolTip();
 bool hover,pressed;
 int feedback;
 public TranscriptCopy(){
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;
  DoubleBuffered=true;Visible=false;TabStop=false;
  reset.Tick+=(s,e)=>ClearFeedback();
  MouseEnter+=(s,e)=>{hover=true;Invalidate();};
  MouseLeave+=(s,e)=>{hover=pressed=false;Invalidate();};
  MouseDown+=(s,e)=>{pressed=true;Invalidate();};
  MouseUp+=(s,e)=>{pressed=false;Invalidate();};
  ClearFeedback();
 }
 public void ClearFeedback(){
  reset.Stop();feedback=0;AccessibleName="Копировать весь текст";
  hint.SetToolTip(this,AccessibleName);Invalidate();
 }
 public void Copy(string text){
  if(string.IsNullOrEmpty(text))return;
  reset.Stop();
  try{Clipboard.SetText(text);feedback=1;AccessibleName="Скопировано";}
  catch(ExternalException){feedback=-1;AccessibleName="Буфер обмена занят. Повторите попытку.";}
  hint.SetToolTip(this,AccessibleName);reset.Start();Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TranslateTransform(Width*.5f,Height*.5f);
  float z=Width/34f*(pressed?.92f:1f);g.ScaleTransform(z,z);
  using(var fill=new SolidBrush(hover?Color.FromArgb(74,78,87):Color.FromArgb(56,59,66))){
   g.FillEllipse(fill,-16.5f,-16.5f,33,33);
   using(var pen=new Pen(feedback==1?Color.FromArgb(132,232,193):feedback<0?Color.Salmon:PaintKit.Ink,1.45f)){
    pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
    if(feedback==1)g.DrawLines(pen,new[]{new PointF(-6,0),new PointF(-2,4),new PointF(6,-4)});
    else if(feedback<0){g.DrawLine(pen,0,-6,0,1);g.DrawLine(pen,0,5,0,5.4f);}
    else using(var back=PaintKit.Round(-6,-6,8.5f,8.5f,2.1f))
     using(var front=PaintKit.Round(-2.5f,-2.5f,8.5f,8.5f,2.1f)){
      g.DrawPath(pen,back);g.FillPath(fill,front);g.DrawPath(pen,front);
     }
   }
  }
 }
 protected override void Dispose(bool disposing){if(disposing){reset.Dispose();hint.Dispose();}base.Dispose(disposing);}
}

sealed class TranscriptWindow : Form {
 readonly TranscriptCopy copy=new TranscriptCopy();
 int Footer {get{return Px(38);}}
 readonly Soft collapse=new Soft{HeaderIcon=Soft.Symbol.Close,AccessibleName="Свернуть текст в три точки",TabStop=false,Visible=false};
 readonly Spring growth=new Spring(0,420,34);
 readonly Timer resizeTimer=new Timer{Interval=15};
 readonly System.Diagnostics.Stopwatch resizeClock=new System.Diagnostics.Stopwatch();
 readonly Timer idle=new Timer{Interval=4000};
 readonly System.Diagnostics.Stopwatch motion=new System.Diagnostics.Stopwatch();
 float fold,origin,target,compression,initialCompression;
 readonly System.Diagnostics.Stopwatch arrival=new System.Diagnostics.Stopwatch();
 bool pendingPop,fromPill;
 float phase=1;
 void Pop(bool reopen){
  pendingPop=false;fromPill=reopen;phase=0;
  arrival.Restart();resizeClock.Restart();resizeTimer.Start();
  copy.Hide();collapse.Hide();View.Hide();
 }
 void EndPop(){
  arrival.Reset();phase=1;
 }
 void AdvancePop(){
  if(!arrival.IsRunning)return;
  phase=PaintKit.Motion?Math.Min(1,(float)arrival.Elapsed.TotalMilliseconds/ArrivalMs):1;
  if(phase==1){EndPop();WaitForReading();}
 }
 // Exact damped spring up to the first crest. Switch at zero velocity to
 // critical damping so neither edge can cross its resting point again.
 static float Launch(double ms,double crest,double drag,double brake){
  if(ms<=0)return 0;
  if(ms<crest){
   double angle=Math.PI*ms/crest;
   return (float)(1-Math.Exp(-drag*angle)*(Math.Cos(angle)+drag*Math.Sin(angle)));
  }
  double u=(ms-crest)/brake;
  return (float)(1+Math.Exp(-drag*Math.PI-u)*(1+u));
 }
 const float ArrivalMs=500f;
 const float Reveal=.72f;
 int room;
 float Join {get{return Smooth((phase-.38f)/.56f);}}
 float Reach {get{return (float)Math.Sqrt(Join);}}

 Bitmap preview;
 void ReleasePreview(){if(preview!=null){preview.Dispose();preview=null;}}
 void ResetFold(){
  idle.Stop();motion.Reset();fold=origin=target=compression=initialCompression=0;ReleasePreview();Cursor=Cursors.Default;
 }
 void WaitForReading(){
  idle.Stop();
  if(Visible&&!listening&&target==0&&View.TextLength>0)idle.Start();
 }
 void FoldTo(float end){
  idle.Stop();
  if(target==end)return;
  if(end==0&&PaintKit.Motion&&fold==1){
   ResetFold();Pop(true);ResizeBubble();return;
  }
  if(arrival.IsRunning)ReleasePreview();
  EndPop();
  initialCompression=compression;origin=fold;target=end;
  if(PaintKit.Motion){
   if(preview==null){
    preview=new Bitmap(View.Width,View.Height);
    View.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size));
   }
   motion.Restart();
   if(!resizeTimer.Enabled){resizeClock.Restart();resizeTimer.Start();}
  }else fold=end;
  copy.Hide();collapse.Hide();View.Hide();Cursor=end==1?Cursors.Hand:Cursors.Default;
  ResizeBubble();
  if(!PaintKit.Motion)Settle();
 }
 void Settle(){
  motion.Reset();compression=0;ReleasePreview();
  if(target==1&&showingNotice){ClearNotice();ResetFold();Arrange();WaitForReading();return;}
  if(target==0){View.Show();collapse.Show();copy.Show();WaitForReading();}
 }
 static float Smooth(float x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
 void Animate(){
  AdvancePop();
  growth.Step(resizeClock.Elapsed.TotalSeconds);resizeClock.Restart();
  if(motion.IsRunning){
   double ms=motion.Elapsed.TotalMilliseconds;
   bool closing=target==1;
   float spring=closing?Launch(ms,265,1.18,36):Launch(ms,165,.65,26);
   float travel=Math.Min(1,spring);
   fold=origin+(target-origin)*travel;
   // Compress only the pill, keeping the lettering and tail out of the rebound.
   compression=initialCompression*(1-travel)+(closing?(1-origin)*Math.Max(0,spring-1):0);
   if(!PaintKit.Motion||ms>=(closing?530:390)){fold=target;Settle();}
  }
  ResizeBubble();
  if(!growth.Moving&&!motion.IsRunning&&!arrival.IsRunning)resizeTimer.Stop();
 }
 int anchorX,anchorY,bodyWidth,minTop,maxBottom;
 readonly Form host;
 readonly Control wave,dock,tip;
 readonly TranscriptBox result,live=new TranscriptBox{ReadOnly=true,Multiline=true,AccessibleName="Диктовка"};
 bool showingNotice;
 TranscriptBox View {get{return listening||showingNotice?live:result;}}
 void ClearNotice(){
  if(!showingNotice)return;
  showingNotice=false;live.Hide();live.Clear();
 }
 public void RevealPhrase(string phrase){
  if(listening||string.IsNullOrEmpty(phrase))return;
  ClearNotice();copy.ClearFeedback();EndPop();ResetFold();
  // A later edit or dictation stays intact. Only the preview uses the older text.
  if(result.Text!=phrase){
   showingNotice=true;result.Hide();live.Text=phrase;
  }
  pendingPop=true;Arrange();View.ScrollTo(0);WaitForReading();
 }
 bool listening,left,dragging,arranging;
 float scale;
 const int TailLength=24, TipOffset=59, PillOffset=54;
 int tail,peak,track;
 Font face;
 readonly Font original;
 readonly Color paper=Color.FromArgb(38,41,48);
 protected override bool ShowWithoutActivation {get{return true;}}
 public TranscriptWindow(Form host,Control wave,Control dock,Control tip,TranscriptBox box){
  this.host=host;this.wave=wave;this.dock=dock;this.tip=tip;result=box;original=box.Font;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
  AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=paper;
  Controls.Add(live);live.Visible=false;
  Controls.Add(collapse);Controls.Add(copy);
  copy.Click+=(s,e)=>{copy.Copy(View.Text);WaitForReading();};
  copy.MouseEnter+=(s,e)=>idle.Stop();
  copy.MouseLeave+=(s,e)=>WaitForReading();
  collapse.Click+=(s,e)=>FoldTo(1);
  collapse.MouseEnter+=(s,e)=>idle.Stop();
  collapse.MouseLeave+=(s,e)=>WaitForReading();
  resizeTimer.Tick+=(s,e)=>Animate();
  idle.Tick+=(s,e)=>{
   if(dragging||View.Capture||(View.Focused&&View.SelectionLength>0))return;
   FoldTo(1);
  };
  live.MouseMove+=(s,e)=>{if(showingNotice)WaitForReading();};
  result.KeyDown+=(s,e)=>WaitForReading();
  result.MouseDown+=(s,e)=>WaitForReading();
  result.MouseMove+=(s,e)=>WaitForReading();
  result.MouseUp+=(s,e)=>WaitForReading();
  result.MouseWheel+=(s,e)=>WaitForReading();
  VisibleChanged+=(s,e)=>{if(!Visible){ClearNotice();resizeTimer.Stop();EndPop();ResetFold();}else WaitForReading();};
  host.LocationChanged+=RefreshPosition;host.VisibleChanged+=RefreshPosition;host.Resize+=RefreshPosition;
  host.Scroll+=RefreshPosition;wave.VisibleChanged+=RefreshPosition;dock.LocationChanged+=RefreshPosition;dock.SizeChanged+=RefreshPosition;
  result.TextChanged+=(s,e)=>{if(!listening){ClearNotice();ResetFold();Arrange();WaitForReading();}};
  FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;host.Close();}};
 }
 void RefreshPosition(object sender,EventArgs e){Arrange();}
 public void Begin(){
  ClearNotice();copy.ClearFeedback();EndPop();pendingPop=true;ResetFold();listening=true;live.Clear();result.Hide();Arrange();
 }
 public void UpdateText(string text){
  if(!listening||live.Text==text)return;
  int first=live.First;
  bool follow=first>=live.Limit;
  live.Text=text;
  Arrange();
  live.ScrollTo(follow?live.Limit:first);
 }
 public void Finish(){
  if(result.TextLength==0){pendingPop=false;EndPop();}
  if(target==0||result.TextLength==0)ResetFold();
  else ReleasePreview();
  listening=false;live.Hide();live.Clear();Arrange();WaitForReading();
 }
 int Px(float value){return (int)Math.Round(value*scale);}
 void Arrange(){
  if(arranging||IsDisposed||host.IsDisposed||host.Disposing)return;
  arranging=true;
  try{
   scale=dock.Width/576f;
   if(scale<=0)return;
   tip.Visible=!listening&&!showingNotice&&result.TextLength==0;
   if(!listening&&!showingNotice&&result.TextLength==0){
    bool editing=result.Focused;
    if(result.Parent!=host){
     result.Parent=host;result.Font=original;result.BackColor=host.BackColor;
     result.SetBounds(wave.Left-Px(163),wave.Bottom+Px(66),Px(238),Px(42));
    }
    result.Show();Hide();
    if(editing){host.Activate();result.Focus();}
    return;
   }
   if(!host.Visible||host.WindowState==FormWindowState.Minimized||!wave.Visible||View.TextLength==0){Hide();return;}
   var center=wave.PointToScreen(new Point(wave.Width/2,Px(90)));
   var area=Screen.FromPoint(center).WorkingArea;
   int roomRight=area.Right-center.X,roomLeft=center.X-area.Left;
   left=roomRight<Px(528)&&roomLeft>roomRight;
   room=(left?roomLeft:roomRight)-Px(TipOffset+4);
   int w=Math.Min(Px(414+TailLength),(left?roomLeft:roomRight)-Px(66));
   if(w<Px(150)){Hide();return;}
   int y=Math.Max(area.Top+Px(4),center.Y-Px(55));
   int bottom=Math.Min(area.Bottom-Px(5),dock.PointToScreen(Point.Empty).Y-Px(5));
   tail=Px(TailLength);
   var edit=View;
   bool focus=edit.Focused;
   int first=edit.First;
   if(edit.Parent!=this)edit.Parent=this;
   if(face==null||face.Size!=Px(18)){
    var old=face;face=new Font("Segoe UI",Px(18),GraphicsUnit.Pixel);
    live.Font=result.Font=face;if(old!=null)old.Dispose();
   }
   edit.Font=face;edit.BorderStyle=BorderStyle.None;edit.BackColor=paper;edit.ForeColor=PaintKit.Ink;
   if(edit.Width!=w-tail-Px(62)){
    edit.Height=Px(60);
    edit.Width=w-tail-Px(62);
   }
   int line=TextRenderer.MeasureText("Hg",face,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Height;
   int pad=Px(10);
   edit.PageSize=Math.Max(1,Math.Min(edit.LinesWrapped,(bottom-y-2*pad-Footer)/line));
   int h=edit.PageSize*line+2*pad+Footer;
   if(edit.PageSize<4)h+=Math.Max(0,Math.Min(Px(8),bottom-y-h));
   if(edit.LinesWrapped>edit.PageSize)h=Math.Max(h,bottom-y);
   anchorX=center.X+(left?-Px(TipOffset)-w:Px(TipOffset));anchorY=center.Y+Px(18);
   minTop=y;maxBottom=bottom;bodyWidth=w;track=w-Px(20);
   edit.SetBounds((left?0:tail)+Px(24),(h-Footer-edit.PageSize*line)/2,edit.Width,edit.PageSize*line);
   if(!Visible||!PaintKit.Motion)growth.Reset(h);
   growth.t=h;
   if(pendingPop){
    if(PaintKit.Motion)Pop(false);
    pendingPop=false;
   }
   if(growth.Moving&&!resizeTimer.Enabled){resizeClock.Restart();resizeTimer.Start();}
   ResizeBubble();
   collapse.SetBounds(bodyWidth-(left?Px(TailLength):0)-Px(36),Px(8),Px(28),Px(28));
   copy.Visible=collapse.Visible=edit.Visible=phase>=Reveal&&fold==0&&!motion.IsRunning;
   if(!Visible)Show(host);
   if(focus&&!edit.Focused){Activate();edit.Focus();}
   if(listening)edit.ScrollTo(first);
   Invalidate();
  }finally{arranging=false;}
 }
 void ResizeBubble(){
  int h=Math.Min(Math.Max((int)growth.t,maxBottom-minTop),(int)Math.Round(growth.x));
  float squeeze=fold;
  int width=bodyWidth+(int)Math.Round((Px(46)-bodyWidth)*squeeze);
  h+=(int)Math.Round((Px(29)-h)*fold);
  int recoil=Math.Min(Px(9),(int)Math.Round((bodyWidth-Px(46))*compression));
  width-=recoil;
  h+=recoil/3;
  tail=Px(TailLength*(1-fold));
  int y=Math.Min(maxBottom-h,Math.Max(minTop,anchorY+Px(22*squeeze)-h/2));
  peak=Math.Max(Px(21),Math.Min(h-Px(21),anchorY-y));
  if(fold>0)peak=(int)Math.Round(peak+(h*.5-peak)*fold);
  // Keep the compact pill clear of the avatar on either side.
  int inset=Px((PillOffset-TipOffset)*squeeze)+recoil/3;
  if(phase<1){
   float ms=phase*ArrivalMs;
   float front=Launch(ms,148,.51,26);
   float rear=Launch(ms-32,164,.12,22);
   float rise=Launch(ms-18,184,.46,21);
   int seed=Px(fromPill?46:17),start=Px(fromPill?PillOffset-TipOffset:2);
   int firstHeight=Px(fromPill?29:17);
   int full=h;
   float far=start+seed+(bodyWidth-start-seed)*front;
   // Compress the overshoot near a screen edge instead of clipping the rebound.
   if(front>1)far=bodyWidth+(far-bodyWidth)*Math.Min(1,Math.Max(0,room-bodyWidth)/(bodyWidth*.205f));
   width=(int)Math.Round(far);
   tail=(int)Math.Round(start+(Px(TailLength)-start)*rear);
   if(tail<0){inset=tail;width-=tail;tail=0;}
   float lift=Smooth(ms/139f)*(1-Smooth((ms-139)/194f));
   h=Math.Min(maxBottom-minTop,firstHeight+(int)Math.Round((full-firstHeight)*rise));
   h=Math.Max(Px(12),Math.Min(h,width-tail));
   int startY=anchorY+(fromPill?Px(22):0)-firstHeight/2;
   y=(int)Math.Round(startY+(y-startY)*Math.Min(1,rise)-Px(12)*lift);
   y=Math.Min(maxBottom-h,Math.Max(minTop,y));
   peak=Math.Max(Px(21),Math.Min(h-Px(21),anchorY-y));
  }
  SetBounds(anchorX+(left?bodyWidth-width-inset:inset),y,width,h);
  if(fold==0&&phase>=Reveal)copy.SetBounds(bodyWidth-(left?Px(TailLength):0)-Px(49),h-Px(46),Px(34),Px(34));
  if(phase>=Reveal&&target==0&&!motion.IsRunning&&Visible&&!View.Visible){ReleasePreview();View.Show();collapse.Show();copy.Show();}
  using(var shape=Outline()){
   var old=Region;Region=new Region(shape);if(old!=null)old.Dispose();
  }
  Invalidate();
 }
 GraphicsPath Outline(){
  if(phase<1&&Join==0){
   float r0=Math.Min(Px(23),(Height-1)*(.28f+.22f*(1-Smooth(phase/.72f))));
   return PaintKit.Round(left?0:tail,0,Width-tail-1,Height-1,r0);
  }
  if(tail==0){
   float round=(Height-1)*.5f;
   return PaintKit.Round(0,0,Width-1,Height-1,round);
  }
  float x=tail,r=Math.Min(Px(23),Height*(.28f+.17f*fold+.22f*(1-Smooth(phase/.72f)))),b=Height-1,w=Width-1;
  float t=Math.Max(r+1,Math.Min(b-r-1,peak)),d=Math.Min(Px(17),Math.Min(t-r,b-r-t));
  var p=new GraphicsPath();
  p.AddArc(x,0,2*r,2*r,180,90);p.AddArc(w-2*r,0,2*r,2*r,270,90);
  p.AddArc(w-2*r,b-2*r,2*r,2*r,0,90);p.AddArc(x,b-2*r,2*r,2*r,90,90);
  // Tangent joins keep the tip soft without moving its outermost point.
  float point=x*(1-Join);
  float spread=Math.Min(d,Px(16)*Reach)*(1-fold);
  float radius=Math.Min(3.2f*scale,Math.Min(spread*.24f,(x-point)*.22f));
  float dx=radius*.5f,dy=radius*.8660254f;
  float shoulder=point+dx+(x-point)*.32f;
  float rise=dy+(shoulder-point-dx)*.5773503f;
  p.AddLine(x,b-r,x,t+spread);
  p.AddBezier(x,t+spread,x,t+spread*.55f,shoulder,t+rise,point+dx,t+dy);
  if(radius>.001f)p.AddArc(point,t-radius,2*radius,2*radius,120,120);
  p.AddBezier(point+dx,t-dy,shoulder,t-rise,x,t-spread*.55f,x,t-spread);
  p.CloseFigure();
  if(left)using(var m=new Matrix(-1,0,0,1,Width-1,0))p.Transform(m);
  return p;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=Outline())using(var pen=new Pen(Color.FromArgb(157,171,186),4*scale))g.DrawPath(pen,p);
  if(phase<Reveal){
   float ink=Smooth((phase-.24f)/.38f);
   if(ink>0){
    var rect=new Rectangle((left?Width-bodyWidth:tail)+Px(24),
     (Height-Footer-View.Height)/2,View.Width,View.Height);
    var state=g.Save();
    g.SetClip(new Rectangle(Px(9),Px(3),Math.Max(1,Width-Px(18)),Height-Px(6)));
    // Use the actual edit control so the last preview has identical glyphs and line breaks.
    if(preview==null||preview.Size!=View.Size){
     ReleasePreview();preview=new Bitmap(View.Width,View.Height);
    }
    View.DrawToBitmap(preview,new Rectangle(Point.Empty,View.Size));
    g.DrawImageUnscaled(preview,rect.Location);
    if(ink<1)using(var veil=new SolidBrush(Color.FromArgb((int)(255*(1-ink)),paper)))g.FillRectangle(veil,rect);
    float cx=Width-(left?tail:0)-Px(22),closeY=Px(22),arm=4.67f*scale;
    using(var pen=new Pen(PaintKit.Mix(paper,Color.FromArgb(221,226,234),ink),1.52f*scale)){
     pen.StartCap=pen.EndCap=LineCap.Round;
     g.DrawLine(pen,cx-arm,closeY-arm,cx+arm,closeY+arm);
     g.DrawLine(pen,cx-arm,closeY+arm,cx+arm,closeY-arm);
    }
    g.Restore(state);
   }
   return;
  }
  if(fold>0||motion.IsRunning){
   if(preview!=null&&fold<.45f){
    var state=g.Save();
    g.SetClip(new Rectangle(left?0:tail,0,Width-tail,Height));
    int x0=View.Left+(left?Width-bodyWidth:0);
    int y0=(Height-preview.Height-Footer)/2;
    g.DrawImageUnscaled(preview,x0,y0);
    using(var veil=new SolidBrush(Color.FromArgb((int)(255*Smooth(fold/.45f)),paper)))
     g.FillRectangle(veil,x0,y0,preview.Width,preview.Height);
    g.Restore(state);
   }
   for(int i=0;i<3;i++){
    float u=Smooth((fold-.57f-i*.065f)/.30f);
    if(u<=0)continue;
    float bounce=(float)Math.Sin(Math.PI*u);
    float radius=scale*(2.65f*u+1.05f*bounce);
    float cx=(Width+(left?-tail:tail))*.5f+(i-1)*Math.Min(10*scale,Width*.22f);
    float dotY=Height*.5f-3*scale*bounce;
    using(var dot=new SolidBrush(Color.FromArgb((int)(255*u),PaintKit.Ink)))
     g.FillEllipse(dot,cx-radius,dotY-radius,2*radius,2*radius);
   }
   return;
  }
  if(View.Limit==0)return;
  int a=Px(42),x=Width-Px(20)-(left?tail:0);
  float cy=a+TrackLength*Math.Min(1,View.First/(float)View.Limit),r=4*scale;
  using(var pen=new Pen(Color.FromArgb(88,96,109),scale))g.DrawLine(pen,x,a,x,a+TrackLength);
  using(var brush=new SolidBrush(PaintKit.Violet))g.FillEllipse(brush,x-r,cy-r,2*r,2*r);
 }
 int TrackLength {get{return Math.Max(1,Height-Px(42)-Px(56));}}
 void Seek(int y){View.ScrollTo((int)Math.Round((y-Px(42))*View.Limit/(double)TrackLength));}
 protected override void OnMouseDown(MouseEventArgs e){
  if(target==1&&e.Button==MouseButtons.Left){FoldTo(0);return;}
  if(motion.IsRunning||phase<1)return;
  WaitForReading();
  if(e.Button==MouseButtons.Left&&View.Limit>0&&e.Y>=Px(35)&&e.Y<Height-Px(47)&&Math.Abs(e.X-(left?track-tail:track))<Px(15)){Capture=dragging=true;Seek(e.Y);}
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(target==1||motion.IsRunning||phase<1)return;
  WaitForReading();
  Cursor=View.Limit>0&&e.Y>=Px(35)&&e.Y<Height-Px(47)&&Math.Abs(e.X-(left?track-tail:track))<Px(15)?Cursors.Hand:Cursors.Default;
  if(dragging)Seek(e.Y);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){dragging=false;base.OnMouseCaptureChanged(e);}
 protected override void OnMouseWheel(MouseEventArgs e){if(fold==0){WaitForReading();View.Roll(e.Delta);}}
 protected override void Dispose(bool disposing){if(disposing){idle.Dispose();ReleasePreview();resizeTimer.Dispose();if(face!=null)face.Dispose();}base.Dispose(disposing);}
}

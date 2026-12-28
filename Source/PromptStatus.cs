using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// https://designbookmark.com/motion-src/prompt-box/prompt.js (SH, M and H)
// The existing Spring integrator uses motion.js's four substeps and 1/30 s cap.
sealed class PromptStatus : Label {
 readonly Spring open=new Spring(0,380,30),icon=new Spring(0,520,30);
 readonly Timer timer=new Timer{Interval=15};
 readonly Stopwatch clock=new Stopwatch();
 double previous;
 Mood phase=Mood.Idle;
 public Soft Button;
 public PromptStatus(){
  DoubleBuffered=true;TextAlign=ContentAlignment.MiddleCenter;
  timer.Tick+=(s,e)=>Frame();
  VisibleChanged+=(s,e)=>{if(Visible)Run();else timer.Stop();};
 }
 bool Working {get{return phase==Mood.Listen||phase==Mood.Think;}}
 public void SetPhase(Mood value){
  if(phase==value)return;
  phase=value;
  clock.Restart();previous=0;
  open.t=Working||phase==Mood.Happy?1:0;
  icon.t=value==Mood.Listen?1:0;
  if(Button!=null)Button.AccessibleName=value==Mood.Listen?"Остановить запись":"Начать запись";
  Run();
 }
 public void Run(){
  if(!PaintKit.Motion||!Visible){
   if(phase==Mood.Happy)open.t=0;
   timer.Stop();open.Reset(open.t);icon.Reset(icon.t);Sync();return;
  }
  previous=clock.Elapsed.TotalSeconds;
  if(Working||phase==Mood.Happy||open.Moving||icon.Moving)timer.Start();
  Invalidate();
 }
 void Frame(){
  double now=clock.Elapsed.TotalSeconds;
  if(phase==Mood.Happy&&now>=1.6)open.t=0;
  open.Step(now-previous);icon.Step(now-previous);previous=now;
  Sync();
  if(!PaintKit.Motion||(!Working&&!open.Moving&&!icon.Moving&&open.t==0))timer.Stop();
 }
 void Sync(){
  if(Button!=null&&Button.StopScale!=(float)icon.x){Button.StopScale=(float)icon.x;Button.Invalidate();}
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  if(!Working&&open.x<=0){base.OnPaint(e);return;}
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  float z=Height/28f,o=(float)Math.Max(0,Math.Min(1,open.x));
  string label=Text.TrimStart('●',' ');
  float w=g.MeasureString(label,Font,Width,StringFormat.GenericTypographic).Width;
  float cx=Width*.5f,cy=Height*.5f+(Working?(1-o)*8*z:0);
  bool animate=PaintKit.Motion&&Working;
  double time=clock.Elapsed.TotalSeconds;
  float pulse=animate?(float)(.5-.5*Math.Cos(time*2*Math.PI)):0;
  float r=4*z*(1-.45f*pulse)*o;
  Color accent=phase==Mood.Happy?Color.FromArgb(110,222,184):PaintKit.Violet;
  float offset=8*z*o;
  using(var dot=new SolidBrush(Color.FromArgb((int)(255*o*(1-.5f*pulse)),accent)))
   g.FillEllipse(dot,cx-w/2-offset-r,cy-r,2*r,2*r);
  var low=PaintKit.Mix(ForeColor,Color.FromArgb(144,157,175),o);
  var high=PaintKit.Mix(ForeColor,PaintKit.Ink,o);
  if(!animate||w<1){
   using(var b=new SolidBrush(PaintKit.Mix(ForeColor,high,o)))g.DrawString(label,Font,b,cx+offset,cy,Theme.Center);
   return;
  }
  using(var shine=new LinearGradientBrush(new RectangleF(cx+offset-w,0,2*w,1),low,low,0f)){
   shine.InterpolationColors=new ColorBlend{Colors=new[]{low,low,high,low,low},Positions=new[]{0f,.2f,.5f,.8f,1f}};
   shine.TranslateTransform(w-(float)(time/1.4%1)*2*w,0);
   using(var fade=new SolidBrush(Color.FromArgb((int)(255*(1-o)),BackColor))){
    g.DrawString(label,Font,shine,cx+offset,cy,Theme.Center);
    g.FillRectangle(fade,ClientRectangle);
   }
  }
 }
 protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
}

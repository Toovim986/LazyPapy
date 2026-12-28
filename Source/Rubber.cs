using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// DesignBookmark /motion-src/shared/motion.js and /motion-src/shared/tokens.css
class Spring {
 public double x,t,v,k,c;
 public Spring(double value,double stiffness,double damping){Reset(value);Tune(stiffness,damping);}
 public void Reset(double value){x=t=value;v=0;}
 public void Tune(double stiffness,double damping){k=stiffness;c=damping;}
 public void Step(double seconds){
  if(!PaintKit.Motion){Reset(t);return;}
  double h=Math.Min(seconds,1.0/30)/4;
  for(int i=0;i<4;i++){v+=((t-x)*k-c*v)*h;x+=v*h;}
  if(Math.Abs(t-x)<.0005&&Math.Abs(v)<.005)Reset(t);
 }
 public bool Moving{get{return x!=t||v!=0;}}
}
class Segments:Control {
 readonly ComboBox data;
 readonly Spring l=new Spring(0,640,38),r=new Spring(1,150,16),nudge=new Spring(0,300,18),
  wide=new Spring(0,340,21),high=new Spring(0,230,21);
 readonly Spring[] pop=new Spring[5];
 readonly Timer timer=new Timer{Interval=15};
 readonly Stopwatch clock=new Stopwatch();
 bool expanded,pressed,drag;int count,dir,start;
 double last;
 int N{get{return data.Items.Count;}}
 float Z{get{return Width/576f;}}
 float pitch{get{return 540f/Math.Max(1,N);}}
 public Color Highlight=PaintKit.Violet;
 public static readonly string[] hints={
  "Сохраняет речь так, как её распознал Papy",
  "Расставляет знаки препинания, применяет словарь.",
  "Дополнительно исправляет грамматику, повторы и оговорки.",
  "Переводит продиктованный текст на английский.",
  "Переводит на церковнославянский язык русского извода."
 };
 public Segments(ComboBox c){
  data=c;DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.PageTabList;
  for(int i=0;i<5;i++)pop[i]=new Spring(1,520,16);
  data.EnabledChanged+=(s,e)=>{Enabled=data.Enabled;if(!Enabled)Collapse();};
  data.SelectedIndexChanged+=(s,e)=>Changed();
  timer.Tick+=(s,e)=>Frame();
  LostFocus+=(s,e)=>Collapse();
  MouseCaptureChanged+=(s,e)=>{if(pressed){pressed=drag=false;nudge.t=0;Changed();}};
 }
 void Animate(){if(!timer.Enabled){clock.Restart();timer.Start();}Invalidate();}
 void Changed(){
  int i=data.SelectedIndex;if(i<0)return;
  AccessibleName="Обработка · "+data.Items[i];double center=(i+.5)*pitch;
  if(count!=N||!Visible){count=N;l.Reset(center-pitch/2+2);r.Reset(center+pitch/2-2);}
  else{MovePill(center,drag?dir:Math.Sign(center-(l.x+r.x)/2),false);pop[i].v-=3.2;}
  if(expanded){high.Tune(260,20);high.t=i==4?78:60;}
  Animate();
 }
 void MovePill(double center,int direction,bool held){
  if(direction==0){l.Tune(600,44);r.Tune(600,44);}
  else{
   (direction>0?r:l).Tune(held?1100:640,held?56:38);
   (direction>0?l:r).Tune(held?320:150,held?26:16);
  }
  l.t=center-pitch/2+2;r.t=center+pitch/2-2;Animate();
 }
 public void Collapse(){if(expanded)Toggle();}
 void Toggle(){
  expanded=!expanded;BringToFront();
  wide.Tune(expanded?340:420*.72,expanded?21:30*.66);high.Tune(expanded?230:420,expanded?21:30);
  wide.t=expanded?1:0;high.t=expanded?(data.SelectedIndex==4?78:60):0;
  if(data.SelectedIndex>=0)pop[data.SelectedIndex].v-=2.4;Animate();
 }
 void Frame(){
  double dt=clock.Elapsed.TotalSeconds;clock.Restart();
  bool moving=false;
  foreach(var s in new[]{l,r,nudge,wide,high}){s.Step(dt);moving|=s.Moving;}
  foreach(var s in pop){s.Step(dt);moving|=s.Moving;}
  int h=(int)Math.Round((50+Math.Max(0,high.x))*Z);
  if(Height!=h)SetBounds(Left,Bottom-h,Width,h);
  Invalidate();if(!moving)timer.Stop();
 }
 double Local(int x){return x/Z-18-nudge.x;}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||N<1)return;
  Focus();if(e.Y<Height-50*Z){Collapse();return;}
  pressed=true;drag=false;Capture=true;dir=0;start=e.X;last=Local(start);
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);if(!pressed||(!drag&&Math.Abs(e.X-start)<=4*Z))return;
  drag=true;double x=Local(e.X),delta=x-last;last=x;if(Math.Abs(delta)>.5)dir=Math.Sign(delta);
  double edge=Math.Max(pitch/2,Math.Min(540-pitch/2,x)),over=x-edge;
  double give=Math.Sign(over)*46*(1-1/(1+Math.Abs(over)*.55/46));
  nudge.t=give*.35;MovePill(edge+give,dir,true);
 }
 protected override void OnMouseUp(MouseEventArgs e){
  base.OnMouseUp(e);if(!pressed)return;pressed=false;Capture=false;nudge.t=0;
  int i=(int)Math.Floor(drag?(l.t+r.t)/2/pitch+dir*.18:Local(e.X)/pitch);
  i=Math.Max(0,Math.Min(N-1,i));
  if(i!=data.SelectedIndex)data.SelectedIndex=i;else if(drag)Changed();else Toggle();
  drag=false;
 }
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
 protected override bool ProcessCmdKey(ref Message m,Keys k){
  if(k==Keys.Escape&&expanded){Collapse();return true;}
  if(k==Keys.Enter){Toggle();return true;}return base.ProcessCmdKey(ref m,k);
 }
 protected override void OnKeyDown(KeyEventArgs e){
  int i=data.SelectedIndex;
  switch(e.KeyCode){case Keys.Space:Toggle();return;case Keys.Left:i--;break;case Keys.Right:i++;break;case Keys.Home:i=0;break;case Keys.End:i=N-1;break;default:base.OnKeyDown(e);return;}
  data.SelectedIndex=Math.Max(0,Math.Min(N-1,i));e.Handled=true;
 }
 protected override void Dispose(bool d){if(d)timer.Dispose();base.Dispose(d);}
 protected override void OnPaint(PaintEventArgs e){
  int idx=data.SelectedIndex;if(idx<0||N==0)return;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(Z,Z);
  float h=Height/Z;g.TranslateTransform(18+(float)nudge.x,h-50);
  float w=(float)Math.Min(575,552+18*wide.x-Math.Min(6,Math.Max(-6,high.v/20)));
  PaintKit.Fill(g,Color.FromArgb(37,39,44),270-w/2,50-h,w,h,25);
  if(h>85){using(var f=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel))
   g.DrawString(hints[idx],f,Brushes.White,new RectangleF(16,54-h,510,h-56),Theme.Center);}
  float x=(float)Math.Min(l.x,r.x),width=(float)Math.Max(24,Math.Abs(r.x-l.x));
  float height=(float)(40*Math.Max(.66,Math.Min(1.1,Math.Sqrt((pitch-4)/width))));
  using(var path=PaintKit.Round(x,25-height/2,width,height,height/2))
  using(var b=new SolidBrush(Enabled?Highlight:Color.SlateGray))
  using(var f=PaintKit.ButtonTitle()){
   g.FillPath(b,path);
   for(int layer=0;layer<2;layer++){
    if(layer==1)g.SetClip(path);
    for(int i=0;i<N;i++){var save=g.Save();g.TranslateTransform((i+.5f)*pitch,25);
     float p=(float)pop[i].x;g.ScaleTransform(p,p);g.DrawString(data.Items[i].ToString(),f,layer==0?Brushes.White:Brushes.Black,0,0,Theme.Center);g.Restore(save);}
   }
   g.ResetClip();if(Focused&&ShowFocusCues)g.DrawPath(Pens.White,path);
  }
 }
}

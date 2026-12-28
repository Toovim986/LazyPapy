using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

// Live recognition revisions share their unchanged prefix. Only the visible tail is painted.
class StreamView:Control {
 public Color Accent;
 class Word{
  public string text;public double at;public Spring reveal=new Spring(0,340,26);
  public float x,y,end;
 }
 List<Word> words=new List<Word>();
 Spring width=new Spring(130,260,26),height=new Spring(40,260,26),appear=new Spring(0,300,22),waiting=new Spring(1,300,30);
 Timer timer=new Timer{Interval=15};Stopwatch time=new Stopwatch();
 double previous;string current="";
 readonly Font face=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel);
 public StreamView(){
  DoubleBuffered=true;TabStop=false;AccessibleRole=AccessibleRole.StaticText;
  timer.Tick+=(s,e)=>{
   double now=time.Elapsed.TotalSeconds,dt=now-previous;previous=now;
   width.Step(dt);height.Step(dt);appear.Step(dt);waiting.Step(dt);
   bool moving=words.Count==0||width.Moving||height.Moving||appear.Moving||waiting.Moving;
   foreach(var word in words){
    if(now>=word.at)word.reveal.t=1;
    word.reveal.Step(dt);moving|=word.reveal.Moving||word.reveal.t==0;
   }
   shownLine=0;
   foreach(var word in words)if(word.reveal.t!=0)shownLine=word.y;
   height.t=words.Count==0?40:Math.Min(98,shownLine+60);
   moving|=height.Moving;
   Invalidate();if(!moving)timer.Stop();
  };
  VisibleChanged+=(s,e)=>{if(!Visible)timer.Stop();else timer.Start();};
 }
 public void Begin(){
  current="";shownLine=0;lastCount=0;words.Clear();time.Restart();previous=0;
  appear.Reset(0);appear.t=1;width.Reset(130);height.Reset(40);waiting.Reset(1);
  Visible=true;BringToFront();timer.Start();
 }
 public void UpdateText(string text){
  if(text==current)return;current=text;
  string[] parts=text.Split(new[]{' ','\r','\n','\t'},StringSplitOptions.RemoveEmptyEntries);
  AccessibleName=text;int start=Math.Max(0,parts.Length-36),keep=0;
  if(words.Count>0&&start>0&&parts.Length>36){
   int shift=Math.Min(words.Count,Math.Max(0,parts.Length-lastCount));
   if(shift>0&&lastCount>=36)words.RemoveRange(0,shift);
  }
  lastCount=parts.Length;
  while(keep<words.Count&&keep+start<parts.Length&&words[keep].text==parts[keep+start])keep++;
  words.RemoveRange(keep,words.Count-keep);
  double now=time.Elapsed.TotalSeconds,next=keep==0?now:Math.Max(now,words.Last().at+.07);
  for(int i=start+keep;i<parts.Length;i++){
   var w=new Word{text=parts[i],at=PaintKit.Motion?next:now};
   if(parts.Length-i>7)w.reveal.Reset(1);else next+=.07;
   words.Add(w);
  }
  ArrangeWords();waiting.t=words.Count==0?1:0;width.t=words.Count==0?130:546;
  if(!timer.Enabled)previous=now;timer.Start();
 }
 int lastCount;
 float shownLine;
 void ArrangeWords(){
  float x=0,y=0;using(var g=CreateGraphics()){
   foreach(var word in words){
    float w=g.MeasureString(word.text,face,10000,StringFormat.GenericTypographic).Width;
    if(x>0&&x+w>498){y+=29;x=0;}
    word.end=x+w;word.x=x;word.y=y;x+=w+6;
   }
  }
 }
 protected override void Dispose(bool d){if(d){timer.Dispose();face.Dispose();}base.Dispose(d);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.SmoothingMode=SmoothingMode.AntiAlias;
  g.ScaleTransform(Width/560f,Height/100f);
  float y=shownLine;
  float h=(float)height.x,b=(float)width.x;
  g.TranslateTransform(280,50+(float)(14*(1-appear.x)));
  using(var path=PaintKit.Round(-b/2,-h/2,b,h,20))
  using(var fill=new SolidBrush(Color.FromArgb((int)(24*Math.Min(1,appear.x)),Color.White))){
   g.FillPath(fill,path);g.SetClip(path);
   if(waiting.x>.01){
    int a=(int)(Math.Min(1,waiting.x)*255);
    using(var shine=new LinearGradientBrush(new RectangleF(-120,0,240,1),Color.FromArgb(a,130,142,158),Color.FromArgb(a,130,142,158),0f)){
     shine.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(a,130,142,158),Color.FromArgb(a,255,255,255),Color.FromArgb(a,130,142,158)},Positions=new[]{0f,.5f,1f}};
     if(PaintKit.Motion)shine.TranslateTransform(120-(float)(time.Elapsed.TotalSeconds/1.4%1)*240,0);
     g.DrawString("Слушаю…",face,shine,0,0,Theme.Center);
    }
   }
   float caretX=0,caretY=0,visibility=0;
   foreach(var word in words){
    if(word.reveal.t==0)break;
    float v=(float)Math.Max(0,Math.Min(1,word.reveal.x)),blur=(1-v)*4;
    float top=word.y-Math.Max(0,y-58)-Math.Min(y,58)/2-14+(float)(6*(1-word.reveal.x));
    if(top< -48)continue;
    caretX=Math.Min(258,word.end-251);caretY=top+3;visibility=v;
    int samples=v<.98?9:1;
    using(var brush=new SolidBrush(Color.FromArgb((int)(255*v/samples),Color.White))){
     for(int i=0;i<samples;i++){
      double angle=i*2.39996;float radius=blur*(float)Math.Sqrt(i/9.0);
      g.DrawString(word.text,face,brush,-256+word.x+radius*(float)Math.Cos(angle),top+radius*(float)Math.Sin(angle),StringFormat.GenericTypographic);
     }
    }
   }
   if(visibility>0){
    using(var pen=new Pen(Color.FromArgb((int)(255*visibility),Accent),2))
     g.DrawLine(pen,caretX,caretY,caretX,caretY+22);
   }
  }
 }
}

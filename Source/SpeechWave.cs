using System;
using System.Drawing;

// A scrolling speech envelope shared by both recorder views.
// Each column represents 24 ms of mono 16 kHz audio, independent of UI timer jitter.
sealed class SpeechWave {
 const int Samples=384, Columns=39;
 readonly float[] history=new float[Columns];
 int count;
 double sum,previous,filtered,envelope,reference,floor;
 int quietTicks;
 public float Level{get{return envelope<.015?0:(float)Math.Min(1,envelope/.88);}}
 public SpeechWave(){Reset();}
 public void Reset(){
  Array.Clear(history,0,Columns);
  count=quietTicks=0;sum=previous=filtered=envelope=0;
  reference=.085;floor=.002;
 }
 public void Push(float[] samples){
  quietTicks=0;
  foreach(float sample in samples){
   // Remove DC and low-frequency rumble from the display, never from ASR.
   filtered=.96*(filtered+sample-previous);
   previous=sample;
   sum+=filtered*filtered;
   if(++count==Samples){
    Emit(Math.Sqrt(sum/Samples));
    count=0;sum=0;
   }
  }
 }
 public void Tick(){
  // Don't leave the last loud vowel frozen if the driver stops sending samples.
  if(++quietTicks<4)return;
  count=0;sum=previous=filtered=0;
  Emit(0);
 }
 void Emit(double rms){
  // Track the room more slowly than a syllable. Retain headroom for emphatic speech.
  floor+=(Math.Min(rms,.035)-floor)*(rms<floor?.34:.012);
  double gate=Math.Max(.0018,floor*1.65);
  double signal=Math.Max(0,rms-gate);
  reference=Math.Max(.038,Math.Max(signal,reference*.995));
  double ratio=signal/reference;
  double level=.88*ratio*(1.15-.15*ratio);
  envelope+=(level-envelope)*(level>envelope?.92:.73);
  Array.Copy(history,1,history,0,Columns-1);
  history[Columns-1]=(float)envelope;
 }
 public void Draw(Graphics g,Color accent){
  const float pitch=3.55f;
  var dim=Color.FromArgb(78,90,107);
  var bright=PaintKit.Mix(accent,Color.White,.46f);
  using(var dot=new SolidBrush(dim))
  using(var pen=new Pen(dim,2.25f)){
   pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
   for(int i=0;i<Columns;i++){
    float a=history[i]*.76f+.12f*(history[Math.Max(0,i-1)]+history[Math.Min(Columns-1,i+1)]);
    float x=70+i*pitch;
    float half=20*a;
    var active=PaintKit.Mix(accent,bright,a);
    pen.Color=PaintKit.Mix(dim,active,Math.Min(1,a*2.35f)*(.55f+.45f*i/(Columns-1)));
    if(half<.45f){
     dot.Color=pen.Color;g.FillEllipse(dot,x-1,33,2,2);
    }else g.DrawLine(pen,x,34-half,x,34+half);
   }
  }
 }
}


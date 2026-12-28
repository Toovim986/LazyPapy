using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;

enum Mood { Idle, Listen, Think, Happy, Unsure }

sealed partial class Mascot {
 // Fixed contours from logo/lazypapy.svg, in its 256-unit coordinate system.
 static readonly GraphicsPath face=MakeFace();
 static GraphicsPath MakeFace(){
  var p=new GraphicsPath(FillMode.Alternate);
  p.StartFigure();
  p.AddBezier(43f,94f,43f,48f,78f,11f,128f,11f);
  p.AddBezier(128f,11f,178f,11f,213f,48f,213f,94f);
  p.AddLine(213f,94f,201f,93f);
  p.AddBezier(201f,93f,198f,54f,168f,24f,128f,24f);
  p.AddBezier(128f,24f,88f,24f,58f,54f,55f,93f);
  p.CloseFigure();
  p.StartFigure();
  p.AddBezier(36f,103f,62.667f,99f,87.667f,99f,111f,103f);
  p.AddBezier(111f,103f,120f,105f,121f,108f,128f,108f);
  p.AddBezier(128f,108f,135f,108f,136f,105f,145f,103f);
  p.AddBezier(145f,103f,168.333f,99f,193.333f,99f,220f,103f);
  p.AddLine(220f,103f,219f,116f);
  p.AddBezier(219f,116f,214f,119f,216f,145f,205f,152f);
  p.AddBezier(205f,152f,198f,157f,160f,159f,149f,153f);
  p.AddBezier(149f,153f,140f,148f,138f,133f,135f,125f);
  p.AddBezier(135f,125f,133.667f,121f,131.333f,119f,128f,119f);
  p.AddBezier(128f,119f,124.667f,119f,122.333f,121f,121f,125f);
  p.AddBezier(121f,125f,118f,133f,116f,148f,107f,153f);
  p.AddBezier(107f,153f,96f,159f,58f,157f,51f,152f);
  p.AddBezier(51f,152f,40f,145f,42f,119f,37f,116f);
  p.CloseFigure();
  p.StartFigure();
  p.AddBezier(56f,115f,61f,111f,103f,111f,108f,116f);
  p.AddBezier(108f,116f,112f,120f,106f,140f,102f,143f);
  p.AddBezier(102f,143f,98f,146f,66f,147f,61f,143f);
  p.AddBezier(61f,143f,57f,140f,53f,119f,56f,115f);
  p.CloseFigure();
  p.StartFigure();
  p.AddBezier(200f,115f,195f,111f,153f,111f,148f,116f);
  p.AddBezier(148f,116f,144f,120f,150f,140f,154f,143f);
  p.AddBezier(154f,143f,158f,146f,190f,147f,195f,143f);
  p.AddBezier(195f,143f,199f,140f,203f,119f,200f,115f);
  p.CloseFigure();
  p.StartFigure();
  p.AddBezier(49f,159f,59f,178f,70f,194f,89f,199f);
  p.AddBezier(89f,199f,94f,178f,111f,170f,128f,170f);
  p.AddBezier(128f,170f,145f,170f,162f,178f,167f,199f);
  p.AddBezier(167f,199f,186f,194f,197f,178f,207f,159f);
  p.AddBezier(207f,159f,200f,211f,172f,245f,128f,245f);
  p.AddBezier(128f,245f,84f,245f,56f,211f,49f,159f);
  p.CloseFigure();
  p.StartFigure();
  p.AddBezier(98f,201f,102f,189.667f,112f,184f,128f,184f);
  p.AddBezier(128f,184f,144f,184f,154f,189.667f,158f,201f);
  p.AddBezier(158f,201f,153.333f,211.667f,146.667f,217.333f,138f,218f);
  p.AddLine(138f,218f,141f,207f);
  p.AddBezier(141f,207f,132.333f,209.667f,123.667f,209.667f,115f,207f);
  p.AddLine(115f,207f,118f,218f);
  p.AddBezier(118f,218f,109.333f,217.333f,102.667f,211.667f,98f,201f);
  p.CloseFigure();
  return p;
 }
 readonly Stopwatch clock=Stopwatch.StartNew();
 Mood mood;
 Pose previous;
 public void Set(Mood next){
  CaptureSticker();previous=Current();mood=next;clock.Restart();
 }
 bool wasMoving;
 public bool NeedsFrame {
  get{
   float t=(float)clock.Elapsed.TotalSeconds;
   bool reaction=mood==Mood.Happy||mood==Mood.Unsure;
   bool moving=PaintKit.Motion||reaction&&t<1.9f;
   bool last=wasMoving;wasMoving=moving;return last||moving;
  }
 }
 struct Pose {
  public float tilt,x,y,ear,smile,worry,blink,nod,echo;
 }
 // Quintic interpolation has zero velocity and acceleration at both ends.
 static float Ease(float t){
  t=Math.Max(0,Math.Min(1,t));return t*t*t*(10+t*(6*t-15));
 }
 static float Ramp(float t,float start,float end){return Ease((t-start)/(end-start));}
 static float Blink(float t,float at){
  return Ramp(t,at,at+.115f)-Ramp(t,at+.135f,at+.335f);
 }
 static float Sin(float cycles){return (float)Math.Sin(2*Math.PI*cycles);}
 static float Mix(float a,float b,float k){return a+(b-a)*k;}
 Pose Current(){
  float t=(float)clock.Elapsed.TotalSeconds;
  if(PaintKit.Motion)return Transition(previous,mood,t);
  if(t>1.5f && (mood==Mood.Happy||mood==Mood.Unsure))return new Pose();
  return Sample(mood,.68f);
 }
 // Eyes lead, the head follows, then the ear and its sound mark settle.
 static Pose Transition(Pose from,Mood state,float t){
  Pose p=Sample(state,t);
  float gaze=Ramp(t,0,.32f),head=Ramp(t,.035f,.55f);
  p.x=Mix(from.x,p.x,gaze);p.y=Mix(from.y,p.y,gaze);
  p.blink=Mix(from.blink,p.blink,Ramp(t,0,.22f));
  p.tilt=Mix(from.tilt,p.tilt,head);
  p.nod=Mix(from.nod,p.nod,Ramp(t,0,.28f));
  p.smile=Mix(from.smile,p.smile,Ramp(t,.025f,.39f));
  p.worry=Mix(from.worry,p.worry,Ramp(t,.08f,.48f));
  bool listen=state==Mood.Listen;
  p.ear=Mix(from.ear,p.ear,listen?Ramp(t,.07f,.47f):Ramp(t,0,.34f));
  p.echo=Mix(from.echo,p.echo,listen?Ramp(t,.27f,.61f):Ramp(t,0,.2f));
  return p;
 }
 static Pose Sample(Mood state,float t){
  Pose p=new Pose();
  float u=t%3;
  switch(state){
   case Mood.Listen:
    float perk=Ramp(u,.92f,1.42f)-Ramp(u,1.48f,2.38f);
    p.ear=1+.065f*perk+.055f*(1-Ramp(t,.42f,.77f));
    p.echo=.68f+.32f*Sin((u-.24f)/1.5f);
    p.tilt=-8-2.8f*perk-1.6f*(1-Ramp(t,.48f,.86f));
    p.nod=2*Sin(u/3)-2*perk;p.x=7+2*perk;p.y=-2*perk;
    p.blink=Blink(u,2.32f);break;
   case Mood.Think:
    float look=Ramp(u,.86f,1.29f)-Ramp(u,2.19f,2.62f);
    float follow=Ramp(u,.99f,1.68f)-Ramp(u,2.32f,2.99f);
    p.x=8-17*look;p.y=-7+7*look*(1-look);
    p.tilt=1+9*follow;p.nod=-3+2*Sin(u/3);
    p.blink=Blink(u,2.22f);break;
   case Mood.Happy:
    p.smile=1-Ramp(t,1.23f,1.88f);
    p.nod=5*Ramp(t,0,.23f)-15*Ramp(t,.2f,.58f)
          +13*Ramp(t,.54f,.94f)-3*Ramp(t,.91f,1.33f);
    p.tilt=(8.5f-1.5f*Ramp(t,.52f,.94f))*(1-Ramp(t,1.34f,2));break;
   case Mood.Unsure:
    p.worry=1-Ramp(t,1.24f,1.86f);
    p.tilt=(16-5*Ramp(t,.49f,.95f)+2*Ramp(t,.94f,1.37f))*(1-Ramp(t,1.35f,2.02f));
    p.y=4*p.worry;p.x=-5*p.worry;p.nod=3*p.worry;break;
   default:
    float glance=Ramp(u,1.35f,1.73f)-Ramp(u,1.92f,2.43f);
    p.x=3*glance;p.tilt=1.6f*glance;p.blink=Blink(u,1.78f);break;
  }
  return p;
 }
 public void Draw(Graphics g,float x,float y,float size){
  DrawSticker(g,x,y,size,StickerAt((float)clock.Elapsed.TotalSeconds),SetIndex);
 }
 static void Render(Graphics g,float x,float y,float size,Pose p){
  var saved=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TranslateTransform(x,y);g.ScaleTransform(size/296,size/296);
  g.FillEllipse(Brushes.WhiteSmoke,-148,-148,296,296);
  g.RotateTransform(-7+p.tilt);g.TranslateTransform(-128-13*p.ear,-128+p.nod);
  using(var ink=new SolidBrush(Color.FromArgb(23,25,29)))
  using(var pen=new Pen(ink,8){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   g.FillPath(ink,face);
   if(p.ear>.02f){
    var s=g.Save();g.TranslateTransform(214,129);g.ScaleTransform(p.ear,p.ear);
    g.DrawBezier(pen,3,-14,22,-42,49,-18,28,8);
    g.DrawBezier(pen,28,8,19,21,19,39,-2,31);
    g.DrawBezier(pen,9,9,10,1,24,-6,16,-9);
    if(p.echo>.02f){
     float d=5*p.echo;
     pen.Width=6*p.echo;g.DrawBezier(pen,42+d,-29,50+d,-21,52+d,-8,48+d,1);
    }
    g.Restore(s);
   }
   for(int i=0;i<2;i++){
    float cx=87+84*i+p.x,cy=128+p.y;
    float radius=size<60?8:6.5f;
    // A round dot opens into a single curved lid without cross-fading two eyes.
    float arc=10*p.smile;
    float rx=Mix(radius,4,p.smile),ry=Mix(radius*(1-.82f*p.blink),4,p.smile);
    float baseY=cy+3*p.smile,left=cx-arc,right=cx+arc;
    using(var eye=new GraphicsPath()){
     eye.AddArc(left-rx,baseY-ry,2*rx,2*ry,90,180);
     eye.AddBezier(left,baseY-ry,left+.4f*arc,baseY-ry-1.1f*arc,
                   right-.4f*arc,baseY-ry-1.1f*arc,right,baseY-ry);
     eye.AddArc(right-rx,baseY-ry,2*rx,2*ry,270,180);
     eye.AddBezier(right,baseY+ry,right-.4f*arc,baseY+ry-1.1f*arc,
                   left+.4f*arc,baseY+ry-1.1f*arc,left,baseY+ry);
     g.FillPath(ink,eye);
    }
    if(p.worry>.01f){
     pen.Width=8*p.worry;float a=i==0?1:-1;
     g.DrawLine(pen,cx-13,84+6*a,cx+13,84-6*a);
    }
   }
   float corners=194-6*p.smile+8*p.worry,mid=197+7*p.smile-10*p.worry;
   using(var mouth=new GraphicsPath()){
    mouth.AddBezier(109,corners,119,mid,137,mid,147,corners-3);
    mouth.AddBezier(147,corners-3,140,mid+8,116,mid+8,109,corners);
    g.FillPath(ink,mouth);
   }
  }
  g.Restore(saved);
 }
}

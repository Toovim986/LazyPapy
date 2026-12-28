using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class Mascot {
 const int FrostSet=3;
 const int Plum=0x491e39, Gold=0xffdb72, Ice=0x93cbed;
 static void Crown(Graphics g,float turn){
  using(var cap=Curl(-108,-72,-107,-140,-65,-171,0,-171,65,-171,107,-140,108,-72,55,-51,-55,-51,-108,-72)){
   Velvet(g,cap,0xff463d,0xaa0032,White,7);
   var cut=g.Save();g.SetClip(cap,CombineMode.Intersect);
   g.TranslateTransform(turn,0);
   for(int side=-1;side<=1;side+=2){
    var s=g.Save();g.ScaleTransform(side,1);
    Stroke(g,0x990827,6,new PointF(10,-171),new PointF(46,-163),new PointF(59,-125),new PointF(61,-88));
    Stroke(g,Gold,3,new PointF(13,-171),new PointF(50,-163),new PointF(63,-125),new PointF(65,-88));
    Stroke(g,0xffdfa2,4,new PointF(28,-116),new PointF(45,-115),new PointF(49,-137),new PointF(35,-133));
    Dot(g,Gold,37,-131,4,4);
    Dot(g,0xfff5df,77,-115,4,4);
    g.Restore(s);
   }
   g.TranslateTransform(0,-134);
   using(var thread=new Pen(C(White),4.5f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
    for(int k=0;k<6;k++){
     g.DrawLine(thread,0,0,0,-24);
     g.DrawLines(thread,new[]{new Point(-7,-20),new Point(0,-13),new Point(7,-20)});
     g.RotateTransform(60);
    }
   }
   Dot(g,Gold,0,0,7,7);Dot(g,White,-2,-2,3,3);
   g.Restore(cut);
  }
  using(var brim=Curl(-110,-57,-132,-65,-118,-100,-95,-98,
   -84,-114,-63,-108,-58,-108,-45,-122,-16,-116,-10,-114,
   3,-124,28,-118,37,-112,53,-118,77,-109,80,-103,
   107,-105,127,-85,114,-61,112,-43,95,-40,81,-52,
   64,-44,50,-54,45,-59,32,-53,11,-58,7,-63,
   -10,-54,-29,-57,-36,-60,-56,-46,-68,-53,-75,-51,-93,-36,-109,-42,-110,-57)){
   Velvet(g,brim,0xffffff,0xcaeaff,White,6);
  }
  Stroke(g,0xffffff,8,new PointF(-92,-78),new PointF(-83,-91),new PointF(-69,-93),new PointF(-55,-90));
  Stroke(g,0xffffff,7,new PointF(-37,-94),new PointF(-26,-101),new PointF(-10,-100),new PointF(-6,-94));
 }
 static void WinterBeard(Graphics g){
  using(var b=Curl(-104,-48,-133,-42,-138,-7,-124,5,
    -155,22,-139,64,-122,68,-135,94,-110,121,-87,114,
    -87,138,-58,153,-40,141,-25,176,17,185,39,144,
    60,154,91,137,90,115,117,118,132,90,122,68,
    150,54,149,20,124,5,137,-13,122,-52,99,-48,
    70,-99,-74,-100,-104,-48)){
   Velvet(g,b,0xffffff,0x8bc4ed,White,7);
  }
  using(var inner=Curl(-104,38,-116,64,-96,100,-73,93,
   -83,121,-49,136,-26,121,-28,139,-2,155,17,128,
   35,142,68,124,66,103,88,111,113,83,104,40,67,0,-61,3,-104,38))
   Shade(g,inner,0xfffefa,0xc3e6ff,0);
  for(int side=-1;side<=1;side+=2){
   var s=g.Save();g.ScaleTransform(side,1);
   Stroke(g,White,9,new PointF(47,97),new PointF(79,98),new PointF(66,69),new PointF(55,83));
   Stroke(g,White,9,new PointF(104,75),new PointF(124,59),new PointF(103,45),new PointF(96,58));
   g.Restore(s);
  }
  Stroke(g,White,8,new PointF(-20,114),new PointF(-6,132),new PointF(25,118),new PointF(10,106));
 }
 static void WinterFace(Graphics g,StickerPose p){
  float gaze=p.eyeX*.77f,shut=Math.Max(p.smile,p.lid);
  using(var faceShape=Curl(-101,-46,-118,2,-105,55,-47,64,-16,75,27,73,53,61,
    101,48,116,-7,98,-49,68,-96,-66,-96,-101,-46))
   Shade(g,faceShape,0xffe6ae,0xff906e,0);
  for(int i=-1;i<=1;i+=2){
   float x=i*47+gaze,y=1+p.eyeY*.68f;
   Dot(g,0xff6a69,i*76,22,25,16);
   for(int j=-1;j<=1;j++)Dot(g,0xffbe94,i*76+j*9,19+(j==0?4:0),3,3);
   if(p.blush>.01f)Dot(g,0xff4558,i*76,27,24*p.blush,11*p.blush);
   float lift=-32-3*p.attentive-3*p.smile+5*i*(p.curious+p.thought);
   float inner=lift-14*p.doubt;
   Stroke(g,0xaf5946,17,new PointF(i*21,inner+4),new PointF(i*33,lift-10),new PointF(i*59,lift-10+15*p.doubt),new PointF(i*74,lift+5));
   Stroke(g,White,15,new PointF(i*21,inner+1),new PointF(i*33,lift-14),new PointF(i*59,lift-14+15*p.doubt),new PointF(i*74,lift+2));
   if(shut<.99f){
    Dot(g,Plum,x,y,10+2*p.attentive,15*(1-shut));
    Dot(g,White,x-3,y-5*(1-shut),3.7f*(1-shut),3.7f*(1-shut));
   }
   if(shut>.02f)Stroke(g,Plum,8*shut,new PointF(x-14,y+3),new PointF(x-9,y-11*p.smile),new PointF(x+9,y-11*p.smile),new PointF(x+14,y+3));
  }
  float gy=1+p.glasses*.55f;
  Stroke(g,Plum,6,new PointF(-24,gy),new PointF(-13,gy-10),new PointF(13,gy-10),new PointF(24,gy));
  for(int i=-1;i<=1;i+=2){
   float x=i*46;
   using(var lens=new SolidBrush(Color.FromArgb(40,215,252,255)))
    g.FillEllipse(lens,x-30,gy-30,60,60);
   using(var pen=new Pen(C(Plum),8))g.DrawEllipse(pen,x-30,gy-30,60,60);
   using(var pen=new Pen(C(Gold),4))g.DrawEllipse(pen,x-30,gy-30,60,60);
   using(var pen=new Pen(Brushes.White,3))g.DrawArc(pen,x-23,gy-23,46,46,22,43);
  }
  float my=84+6*p.doubt;
  float curve=10-29*p.doubt-11*p.thought;
  Stroke(g,Plum,9,new PointF(-19+15*p.attentive,my),new PointF(-9,my+curve),new PointF(9,my+curve),new PointF(19-15*p.attentive,my));
  if(p.attentive>.01f)Dot(g,Plum,0,my,11*p.attentive,12*p.attentive);
  if(p.smile>.01f){
   Dot(g,Plum,0,my+1,28*p.smile,20*p.smile);
   Dot(g,0xff6185,1,my+10,17*p.smile,9*p.smile);
   Dot(g,White,0,my-9,19*p.smile,5*p.smile);
  }
  for(int side=-1;side<=1;side+=2){
   var s=g.Save();g.ScaleTransform(side,1);
   using(var tuft=Curl(-3,39,27,10,75,76,103,30,101,64,69,81,27,62,10,57,-4,52,-3,39)){
    Velvet(g,tuft,0xffffff,0xe2f4ff,0x8ebce0,3);
   }
   g.Restore(s);
  }
  Dot(g,0xbd2843,0,29,30,23);Dot(g,0xff4751,0,25,29,21);Dot(g,0xffada0,-8,17,10,5);
  if(p.tear>.02f){
   Dot(g,0x329bde,70,37,11*p.tear,16*p.tear);
   Dot(g,White,67,32,4*p.tear,5*p.tear);
  }
 }
 static void DrawFrost(Graphics g,StickerPose p){
  var s=g.Save();g.ScaleTransform(.735f,.735f);g.TranslateTransform(-8*p.ear,5+p.lift);
  g.RotateTransform(p.roll);g.ScaleTransform(1+p.squash*.65f,1-p.squash);
  var view=new View(p);
  // Let the side curls cover the ear root as it comes into view.
  float offset=33*Ramp(p.ear,0,.8f);
  var earSpace=g.Save();g.TranslateTransform(130,3);g.ScaleTransform(.82f,.82f);g.TranslateTransform(-130,-3);
  DrawEars(g,p,view,true,offset);
  ListeningDetail(g,p,view,offset,true);
  g.Restore(earSpace);
  WinterBeard(g);
  var f=g.Save();
  PointF pos=view.P(0,0,64);
  g.TranslateTransform(pos.X,pos.Y*.44f);g.ScaleTransform((float)Math.Cos(p.yaw*Math.PI/180),1);
  WinterFace(g,p);g.Restore(f);
  g.TranslateTransform(0,-7);Crown(g,pos.X*.68f);
  g.Restore(s);Accents(g,p);
 }
}

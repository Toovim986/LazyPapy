using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class Mascot {
 const int LembSet=4;
 const int WoolInk=0x251e32;
 static void Wool(Graphics g,GraphicsPath path,int light,int dark){
  using(var pen=new Pen(C(White),16){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
  Velvet(g,path,light,dark,WoolInk,8);
 }
 static void LembEar(Graphics g,int side,StickerPose p){
  float perk=side==1?p.ear:0;
  var s=g.Save();g.ScaleTransform(side,1);g.TranslateTransform(73+17*p.doubt,-51);
  g.RotateTransform(32*p.doubt-30*perk-15*p.smile+7*p.curious);
  g.ScaleTransform(1+.06f*perk,1+.32f*perk);
  using(var ear=Curl(-11,0,18,-10,35,15,62,7,92,0,86,48,50,54,23,60,-6,39,-11,0))
   Wool(g,ear,0xffffff,0xdee6ff);
  using(var inside=Curl(9,18,29,17,42,30,65,21,59,45,19,51,9,18))
   Shade(g,inside,0xffb5bc,0xf18199,0);
  if(side==1&&p.echo>.02f){
   using(var pen=new Pen(C(0x67e4ff),7*p.echo){StartCap=LineCap.Round,EndCap=LineCap.Round}){
    g.DrawArc(pen,46,-7,51,61,-42,75);
    g.DrawArc(pen,44,-18,68,85,-39,70);
   }
  }
  g.Restore(s);
 }
 static void LembHorn(Graphics g,int side,float shift){
  var s=g.Save();g.TranslateTransform(shift,0);g.ScaleTransform(side,1);
  using(var horn=Curl(21,-72,30,-115,65,-146,89,-116,105,-96,70,-101,60,-55,44,-57,32,-64,21,-72))
   Wool(g,horn,0xffdc9e,0xc98e62);
  for(int n=0;n<2;n++){
   int x=54+11*n,y=-92-13*n;
   Stroke(g,0xb17b55,5,new PointF(x,y),new PointF(x+3,y),new PointF(x+6,y+2),new PointF(x+8,y+5));
  }
  g.Restore(s);
 }
 static void LembFace(Graphics g,StickerPose p){
  float shut=Math.Max(p.smile,p.lid);
  for(int i=-1;i<=1;i+=2){
   float cx=51*i+p.eyeX*.82f,cy=26+p.eyeY*.78f;
   Dot(g,0xffc2bf,65*i,47,21,18);
   if(p.blush>.01f){
    Dot(g,0xff8397,65*i,47,23*p.blush,17*p.blush);
    for(int k=-1;k<=1;k++)Dot(g,0xffc3bc,65*i+k*9*p.blush,47,2*p.blush,6*p.blush);
   }
   float brow=Math.Max(Math.Max(p.doubt,p.thought),Math.Max(p.attentive,p.curious));
   if(brow>.01f){
    float by=-5-4*p.attentive+(3*i-2)*p.curious-4*p.thought;
    Stroke(g,WoolInk,6*brow,new PointF(i*33,by-11*p.doubt),new PointF(i*43,by-6),
     new PointF(i*52,by-7+10*p.doubt),new PointF(i*65,by+4*p.doubt));
   }
   if(shut<.999f){
    Dot(g,WoolInk,cx,cy,15+2*p.attentive,17*(1-shut));
    Dot(g,White,cx-5,cy-6*(1-shut),4.8f*(1-shut),4.8f*(1-shut));
    Dot(g,White,cx+6,cy+6*(1-shut),2.3f*(1-shut),2.3f*(1-shut));
   }
   if(shut>.01f)Stroke(g,WoolInk,9*shut,new PointF(cx-15,cy+3),new PointF(cx-9,cy-17*p.smile),
    new PointF(cx+9,cy-17*p.smile),new PointF(cx+15,cy+3));
   if(i==1&&p.tear>.02f){
    Dot(g,0x3e95de,cx+8,cy+23,10*p.tear,15*p.tear);
    Dot(g,0x79eaff,cx+8,cy+23,8*p.tear,13*p.tear);
    Dot(g,White,cx+6,cy+19,3*p.tear,4*p.tear);
   }
  }
  using(var nose=Curl(-10,36,-9,30,9,30,10,36,11,41,3,47,0,47,-4,47,-12,41,-10,36))
   using(var ink=new SolidBrush(C(WoolInk)))g.FillPath(ink,nose);
  float mouth=48+4*p.doubt,open=Math.Max(p.smile,p.attentive*.53f);
  if(open>.01f){
   Dot(g,WoolInk,0,48+13*open,24*open,18*open);
   Dot(g,0xff748c,0,48+21*open,14*open,8*open);
  }
  for(int i=-1;i<=1;i+=2){
   float bend=10-11*p.thought-12*p.doubt;
   Stroke(g,WoolInk,6,new PointF(0,45),new PointF(5*i,mouth+bend-6*open),
    new PointF(14*i,mouth+bend-6*open),new PointF(18*i,mouth+12*p.doubt));
  }
 }
 static void DrawLemb(Graphics g,StickerPose p){
  var s=g.Save();g.ScaleTransform(.88f,.88f);g.TranslateTransform(-11*p.ear,p.lift);
  g.RotateTransform(p.roll);g.ScaleTransform(1+.65f*p.squash,1-p.squash);
  PointF pos=new View(p).P(0,0,68);
  LembEar(g,-1,p);LembEar(g,1,p);
  LembHorn(g,-1,pos.X*.45f);LembHorn(g,1,pos.X*.45f);
  using(var head=Curl(-104,31,-100,-27,-100,-75,-34,-87,-20,-104,-5,-100,0,-94,
    15,-105,35,-94,44,-85,91,-74,96,-44,104,30,114,100,58,115,0,115,-64,115,-115,99,-104,31))
   Wool(g,head,0xfffefa,0xe5edff);
  var face=g.Save();g.TranslateTransform(pos.X*.74f,pos.Y*.75f);
  g.ScaleTransform((float)Math.Cos(p.yaw*Math.PI/180),1);
  LembFace(g,p);g.Restore(face);
  g.TranslateTransform(pos.X*.61f,pos.Y*.48f-9);
  using(var tuft=Curl(-50,-61,-52,-45,-39,-25,-19,-31,-10,-15,21,-19,23,-31,
    40,-23,54,-38,46,-52,36,-77,-34,-87,-50,-61)){
   Shade(g,tuft,0xfffefb,0xf5f8ff,0);
   Stroke(g,WoolInk,8,new PointF(-50,-61),new PointF(-52,-45),new PointF(-39,-25),new PointF(-19,-31));
   Stroke(g,WoolInk,8,new PointF(-19,-31),new PointF(-10,-15),new PointF(21,-19),new PointF(23,-31));
   Stroke(g,WoolInk,8,new PointF(23,-31),new PointF(36,-23),new PointF(49,-33),new PointF(45,-42));
  }
  g.Restore(s);Accents(g,p);
 }
}

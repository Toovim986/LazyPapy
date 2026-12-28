using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Team portraits use the same cue timing as the original expressive set.
sealed partial class Mascot {
 const int Baron=5,Lens=6,Pilot=7,Spark=8,Breeze=9;
 static readonly int[] iris={0x905637,0x538da5,0x4a7582,0x67a888,0x57a4d3};
 static readonly int[] hair={0x221b2c,0x644843,0x573832,0x783330,0xa5724e};
 static void Patch(Graphics g,int top,int bottom,float edge,params float[] path){
  using(var a=Curl(path))Shade(g,a,top,bottom,edge);
 }
 static void Ink(Graphics g,int color,float w,float a,float b,float c,float d,float e,float f,float h,float i){
  Stroke(g,color,w,new PointF(a,b),new PointF(c,d),new PointF(e,f),new PointF(h,i));
 }
 static void Border(Graphics g,GraphicsPath p,int top,int bottom,float edge,float earY,StickerPose pose){
  using(var pen=new Pen(C(White),18){LineJoin=LineJoin.Round})g.DrawPath(pen,p);
  ListeningEar(g,edge,earY,pose,false);
  Shade(g,p,top,bottom,6);
 }
 static void BackHair(Graphics g,int id,float edge,float earY,StickerPose pose){
  if(id==Spark){
   using(var mass=Curl(-108,-56,-120,-82,-96,-113,-68,-111,-56,-142,-21,-138,1,-127,
    25,-143,60,-133,70,-111,104,-113,125,-84,113,-49,
    139,-43,146,-7,128,12,159,36,140,68,130,73,
    147,110,112,132,90,120,68,150,29,141,12,118,
    -17,136,-43,152,-73,124,-105,142,-139,122,-130,89,
    -157,68,-147,35,-133,20,-154,-10,-135,-48,-108,-56))
    Border(g,mass,0xcd6838,0x53203a,edge,earY,pose);
  }else if(id==Breeze){
   using(var mass=Curl(-109,2,-111,-98,-72,-132,-7,-130,87,-136,109,-63,106,-3,
    103,62,144,82,117,131,117,107,99,111,88,124,
    59,150,37,133,0,124,-55,114,-83,162,-117,120,-141,88,-109,53,-109,2))
    Border(g,mass,0xffdb99,0xb07453,edge,earY,pose);
  }else if(id==Lens){
   using(var mass=Curl(-114,12,-114,-76,-85,-129,9,-126,101,-137,119,-45,103,23,
    129,50,148,104,104,127,72,151,-86,149,-113,111,-133,83,-136,48,-114,12))
    Border(g,mass,0x493543,0x151631,edge,earY,pose);
   Ink(g,0x565473,10,104,52,128,88,99,109,66,119);
  }
 }
 static void HairEdge(Graphics g,GraphicsPath p,int light,int dark,bool shortHair=false){
  var state=g.Save();
  using(var inside=new GraphicsPath()){
   inside.AddEllipse(-94,-96,188,193);
   g.SetClip(inside,CombineMode.Exclude);
   if(shortHair)using(var temples=new GraphicsPath()){
    temples.AddEllipse(-106,-11,212,51);g.SetClip(temples,CombineMode.Exclude);
   }
   using(var pen=new Pen(C(White),18){LineJoin=LineJoin.Round})g.DrawPath(pen,p);
  }
  g.Restore(state);Shade(g,p,light,dark,6);
 }
 static void CrewHair(Graphics g,int id,float sway){
  if(id==Baron){
   using(var cap=Curl(-96,1,-103,-33,-123,-84,-79,-115,-56,-135,-13,-145,8,-112,
    39,-135,87,-124,98,-84,105,-56,99,-44,124,-49,
    115,-33,103,-32,98,-32,108,-13,95,0,90,7,
    92,-47,64,-89,28,-80,1,-71,-25,-89,-53,-69,-86,-48,-88,-17,-96,1))
    HairEdge(g,cap,0x513443,0x1b1628,true);
   Ink(g,0x976158,7,-90,-77,-78,-111,-33,-124,-15,-108);
   Ink(g,0x7d4d4d,5,23,-104,58,-132,82,-93,83,-78);
   Ink(g,0x2a192a,5,-4,-84,-24,-110,-65,-92,-77,-71);
   Patch(g,0x382333,0x221828,0,4,-78,-3,-111,14,-126,27,-126,16,-112,11,-93,4,-78);
  }else if(id==Pilot){
   using(var cap=Curl(-98,5,-107,-34,-119,-80,-91,-96,
    -89,-115,-53,-128,-27,-122,-45,-133,-57,-132,-64,-131,
    -26,-152,10,-127,42,-124,88,-120,113,-76,95,-38,
    107,-25,93,-5,90,6,89,-40,79,-62,61,-63,
    64,-55,55,-32,43,-25,44,-59,-16,-68,-45,-82,-79,-77,-86,-32,-98,5))
    HairEdge(g,cap,0x976142,0x432839,true);
   Ink(g,0xd19359,7,-55,-106,-20,-121,21,-92,34,-74);
   Ink(g,0x583039,5,-38,-92,-10,-93,32,-71,38,-56);
   Ink(g,0xc58249,5,26,-109,60,-101,70,-92,77,-78);
   Ink(g,0x352134,4,-96,-47,-94,-62,-90,-65,-88,-66);
  }else if(id==Lens){
   Patch(g,0x633f3a,0x36253a,5,18,-99,91,-153,111,-58,94,-11,75,-37,86,-75,18,-82);
   using(var fringe=Curl(37,-85,-2,-93,-58,-59,-76,-10,-92,36,-103,84,-48,137,
    -83,133,-110,109,-116,84,-121,95,-122,100,-119,107,-148,78,-126,25,-118,-20,
    -112,-97,-44,-143,21,-122,38,-116,47,-97,37,-85))
    HairEdge(g,fringe,0x8c6752,0xffe6a3);
   Patch(g,0xfff1c0,0xe6b77c,0,20,-102,-53,-97,-82,-38,-97,17,-116,79,-89,96,-76,114,-122,88,-123,29,-107,-13,-84,-83,-42,-120,20,-102);
   Ink(g,White,5,-45,-86,-72,-64,-78,-42,-85,-19);
  }else if(id==Spark){
   for(int i=-1;i<=1;i+=2){
    var s=g.Save();g.ScaleTransform(i,1);
    Ink(g,0x632039,30,0,-94,62,-141,105,-73,80,-44);
    Ink(g,0xc85b32,21,0,-96,62,-145,97,-70,77,-44);
    Ink(g,0xffb05c,5,11,-102,42,-121,78,-98,79,-79);
    for(int j=0;j<3;j++){
     float x=81+8*j,y=-54+j*56+7*i;
     var lockState=g.Save();g.TranslateTransform(x,y);g.RotateTransform((j-1)*21+8*i+sway);
     g.ScaleTransform(1-j*.07f,1+j*.08f);g.TranslateTransform(-x,-y);
     Dot(g,0x803031,x+14,y+16,27,28);
     Ink(g,0x572138,26,x,y,x+64,y-36,x+36,y+58,x+3,y+41);
     Ink(g,0xbf4f2f,17,x,y,x+64,y-36,x+36,y+58,x+3,y+41);
     Ink(g,0xff9c51,5,x+11,y-7,x+44,y-23,x+41,y+24,x+18,y+28);
     Ink(g,0x883030,13,x+3,y+39,x-19,y+26,x-5,y+6,x+9,y+13);g.Restore(lockState);
    }
    g.Restore(s);
   }
   Ink(g,0x6a2431,14,-4,-94,-61,-108,-17,-47,-57+sway,-43);
   Ink(g,0xf8964d,5,-14,-97,-42,-92,-26,-55,-48+sway,-45);
  }else{
   for(int i=-1;i<=1;i+=2){
    var s=g.Save();g.ScaleTransform(i,1);
    Patch(g,0xffefb9,0xc78b54,4,-5,-92,29,-154,121,-94,104,5,
     98,54,151,95,102,135,118,90,67,61,73,4,80,-42,37,-56,-5,-92);
    Ink(g,0xfff3c9,7,19,-102,64,-98,92,-42,88,-3);
    Ink(g,0xffdf8f,5,91,21,89,61,119,79,113,102);
    Ink(g,0xb77b50,4,46,-82,66,-61,81,-45,81,-19);
    g.Restore(s);
   }
  }
 }
 static void CrewEyes(Graphics g,StickerPose p,int id,int side,float wink){
  float gaze=p.eyeX*.61f,cy=2+p.eyeY*.64f,cx=side*42+gaze;
  float close=Math.Max(Math.Max(p.smile,p.lid),side<0?wink:0);
  float brow=-33-8*p.attentive-8*p.smile+side*(p.thought*8+p.curious*8);
  if(id==Baron&&side==1)brow-=6+8*p.curious;
  if(id==Pilot)brow-=3;
  float inner=brow-16*p.doubt+(id==Pilot?11:0);
  Ink(g,hair[id-Baron],id==Baron?12:id==Breeze?6:9,side*18,inner,side*31,brow-7,side*52,brow-9+11*p.doubt,side*64,brow+4*p.doubt);
  float open=1-close,w=id==Lens?21:19,h=(id==Pilot?13:17)*open;
  if(open>.025f){
   Dot(g,White,side*42,cy,w+3,h+1);
   Dot(g,iris[id-Baron],cx,cy,13,16*open);
   Dot(g,Night,cx,cy,9.5f,13*open);
   Dot(g,White,cx-3,cy-5*open,4*open,4*open);
   if(id==Spark||id==Lens||id==Breeze)
    Ink(g,Night,4,side*22,cy,side*29,cy-20*open,side*55,cy-18*open,side*66,cy-7*open);
  }
  if(close>.015f)Ink(g,Night,8*close,side*26,cy+4,side*35,cy-13*p.smile,side*50,cy-13*p.smile,side*58,cy+3);
 }
 static void CrewFace(Graphics g,StickerPose p,int id,float wink){
  for(int side=-1;side<=1;side+=2){
   Dot(g,0xf48e79,side*59,28,15,6);
   if(p.blush>.01f)Dot(g,0xff6176,side*57,29,19*p.blush,10*p.blush);
   CrewEyes(g,p,id,side,wink);
   if(id==Spark||id==Breeze){
    for(int k=0;k<3;k++)Dot(g,0xc36a50,side*(49+8*k),23+5*(k%2),2,2);
   }
  }
  if(id==Lens){
   float y=4+p.glasses;
   Ink(g,Night,5,-10,y,-4,y-8,4,y-8,10,y);
   using(var rim=new Pen(C(Night),5))
   using(var gleam=new Pen(C(White),3))
    for(int i=-1;i<=1;i+=2){
     g.DrawEllipse(rim,43*i-34,y-34,68,68);g.DrawArc(gleam,43*i-29,y-29,58,58,26,47);
    }
  }
  float my=(id==Baron?59:53)+6*p.doubt,smile=p.smile;
  float arc=(id==Pilot?2:id==Lens?0:9)+11*smile-21*p.doubt-6*p.thought;
  float lift=id==Baron?6:0;
  if(id==Spark||id==Breeze||id==Lens)
   Ink(g,0xd75666,10,-17,my+1,-7,my+arc+1,8,my+arc+1,17,my+1);
  Ink(g,0x572236,6,-21,my,-8,my+arc,8,my+arc,21,my-lift);
  if(smile>.01f){
   Dot(g,0x4c2036,0,my+4,26*smile,17*smile);
   Dot(g,0xff7983,0,my+12,14*smile,7*smile);
   Dot(g,White,0,my-3,19*smile,5*smile);
  }
  if(id==Baron){
   Patch(g,0x4b2932,0x281b2b,0,-38,46,-23,25,-4,30,0,34,8,28,28,31,37,46,16,40,-15,43,-38,46);
   Ink(g,0x613338,4,-9,80,-2,84,5,84,10,80);
  }
  Dot(g,0xdc7161,0,22,id==Baron?14:10,7);Dot(g,0xffad81,-2,19,id==Baron?12:9,6);
  if(p.tear>.02f){
   Dot(g,0x387fbf,58,31,10*p.tear,15*p.tear);
   Dot(g,0x69dcff,58,31,8*p.tear,13*p.tear);
   Dot(g,White,55,27,3*p.tear,4*p.tear);
  }
 }
 // The same shell as Fenelonov, exposed by sliding it behind the silhouette.
 static void ListeningEar(Graphics g,float edge,float y,StickerPose p,bool shortHair){
  float turn=Ramp(p.ear,.08f,.86f);
  if(!shortHair&&turn==0)return;
  float x=edge+Mix(shortHair?-11:-36,-4,turn);
  var center=new PointF(x,y-3*turn);
  float e=.24f*p.ear;
  EarShell(g,center,20+13*e,25+16*e);
  if(turn>.01f)EarFold(g,center,.8f*turn);
 }
 static void SoundRings(Graphics g,float edge,float y,StickerPose p){
  if(p.echo<.01f)return;
  float show=Ramp(p.attentive,0,.8f);
  for(int n=0;n<2;n++){
   float r=30+16*n+(5+3*n)*p.echo;
   float width=(5.4f+2.6f*p.echo)*show;
   if(width<.1f)continue;
   using(var pen=new Pen(C(0x71e9ff),width){StartCap=LineCap.Round,EndCap=LineCap.Round})
    g.DrawArc(pen,edge+1-r,y-r,2*r,2*r,-39,78);
  }
 }
 static void DrawTeam(Graphics g,StickerPose p,int id){
  float wink=0;
  switch(id){
   case Baron:p.roll+=7*p.curious;p.yaw+=6*p.thought;break;
   case Lens:p.glasses+=6*p.curious+4*p.thought;p.roll*=.76f;break;
   case Pilot:p.pitch+=12*p.curious+6*p.echo;p.roll*=.58f;p.lift*=.7f;break;
   case Spark:p.roll*=1.24f;p.lift*=1.12f;break;
   case Breeze:wink=Ramp(p.curious,.48f,1);p.roll-=6*wink;break;
  }
  var s=g.Save();float scale=id==Spark?.815f:.865f;
  g.ScaleTransform(scale,scale);g.TranslateTransform((id==Spark?-22:-11)*p.attentive,p.lift+6);
  g.RotateTransform(p.roll);g.ScaleTransform(1+.6f*p.squash,1-p.squash);
  bool shortHair=id==Baron||id==Pilot;
  float edge=id==Spark?136:id==Breeze?108:id==Lens?107:94;
  float earY=id==Spark?6:9;
  float show=Ramp(p.attentive,.06f,.94f);
  BackHair(g,id,edge,earY,p);
  float jaw=id==Pilot?91:id==Baron?86:69;
  using(var head=Curl(-94,7,-105,-75,-60,-102,0,-103,69,-106,103,-55,94,5,
    jaw,66,55,98,0,103,-55,100,-jaw,70,-94,7)){
   if(id==Baron||id==Pilot){
    var clip=g.Save();g.SetClip(new RectangleF(-130,-33,260,170),CombineMode.Intersect);
    using(var pen=new Pen(C(White),18))g.DrawPath(pen,head);
    g.Restore(clip);
   }
   // Paint beneath the jaw and front locks, above the outer sticker border.
   if(shortHair){
    if(show<1)EarShell(g,new PointF(-83+28*show,10),20,25);
    ListeningEar(g,edge,earY,p,true);
   }
   Shade(g,head,id==Baron?0xffcca2:0xffe6c6,id==Baron?0xe1896b:0xf59a7f,6);
  }
  if(id==Pilot){
   Patch(g,0xd18c71,0x936457,0,-89,22,-80,75,-33,54,-32,74,-12,88,16,88,31,74,40,58,77,65,88,20,
    81,70,43,99,0,100,-54,95,-81,62,-89,22);
   for(int k=-3;k<=3;k++){
    float y=93-1.6f*k*k;Ink(g,0x734841,2.7f,k*15,y,k*15,y-2,k*15+2,y-3,k*15+2,y-5);
   }
  }
  if(id==Lens){
   Ink(g,0x514c6a,5,-58,103,-42,118,-19,126,-6,128);
   Ink(g,0x514c6a,5,18,126,52,109,91,97,96,72);
  }
  PointF pos=new View(p).P(0,0,65);
  var f=g.Save();g.TranslateTransform(pos.X*.61f,pos.Y*.72f);g.ScaleTransform((float)Math.Cos(p.yaw*Math.PI/180),1);
  CrewFace(g,p,id,wink);g.Restore(f);
  var hairSpace=g.Save();g.TranslateTransform(pos.X*.22f,pos.Y*.15f);
  CrewHair(g,id,p.lift*.38f+p.roll*.25f);g.Restore(hairSpace);
  SoundRings(g,edge+(shortHair?6:id==Breeze?4:8),earY,p);
  g.Restore(s);Accents(g,p);
 }
}


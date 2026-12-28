using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class Mascot {

 StickerPose outgoing;
 float outgoingTime;
 Mood outgoingMood;
 bool interrupted=true;
 struct StickerPose {
  public bool bold;
  public float blush,flash,tear,thought,phase,attentive,curious;
  public float yaw,pitch,roll,lift,squash,eyeX,eyeY,lid,ear,smile,doubt,accent,echo,glasses;
  public void Cross(StickerPose a,float t){
   float quick=Ramp(t,0,.26f),body=Ramp(t,0,.44f),late=Ramp(t,.045f,.51f);
   blush=Mix(a.blush,blush,quick);flash=Mix(a.flash,flash,quick);
   tear=Mix(a.tear,tear,quick);thought=Mix(a.thought,thought,quick);
   phase=Mix(a.phase,phase,quick);attentive=Mix(a.attentive,attentive,body);
   curious=Mix(a.curious,curious,body);
   eyeX=Mix(a.eyeX,eyeX,quick);eyeY=Mix(a.eyeY,eyeY,quick);lid=Mix(a.lid,lid,quick);
   yaw=Mix(a.yaw,yaw,body);pitch=Mix(a.pitch,pitch,body);roll=Mix(a.roll,roll,body);
   lift=Mix(a.lift,lift,quick);squash=Mix(a.squash,squash,quick);
   ear=Mix(a.ear,ear,late);glasses=Mix(a.glasses,glasses,late);
   smile=Mix(a.smile,smile,quick);doubt=Mix(a.doubt,doubt,body);
   accent=Mix(a.accent,accent,quick);echo=Mix(a.echo,echo,late);
  }
 }
 void CaptureSticker(){
  float t=(float)clock.Elapsed.TotalSeconds;
  outgoing=StickerAt(t);interrupted=t<.51f;outgoingTime=t;outgoingMood=mood;
 }
 StickerPose StickerAt(float t){
  if(!PaintKit.Motion)return Animate((mood==Mood.Happy||mood==Mood.Unsure)&&t>1.8f?Mood.Idle:mood,.76f);
  StickerPose p=Animate(mood,t);
  if(t<.51f)p.Cross(interrupted?outgoing:Animate(outgoingMood,outgoingTime+t),t);
  return p;
 }
 static float Beat(float t,float a,float b,float c){return Ramp(t,a,b)-Ramp(t,b,c);}
 static StickerPose Choreography(Mood m,float t){
  float u=t%3,breath=Sin(u/3),peek=Beat(u,.48f,1.04f,1.91f);
  StickerPose p=new StickerPose{roll=-5+1.6f*breath,lift=-3*breath,yaw=7*peek,
   pitch=2*Sin(u/3+.15f),eyeX=5*Beat(u,.31f,.71f,1.8f),lid=Blink(u,2.14f)};
  if(m==Mood.Idle)return p;
  if(m==Mood.Listen){
   float perk=Beat(u,.83f,1.26f,1.99f),after=Beat(u,1.17f,1.58f,2.34f);
   p.yaw=-20-6*perk+2*breath;p.pitch=-4+6*after;
   p.roll=-12-5*perk+3*after;p.lift=-3*breath+4*after;
   p.eyeX=7-4*after;p.eyeY=-3+3*perk;p.ear=.84f+.24f*perk+.19f*Beat(t,.32f,.56f,.92f);
   p.echo=.5f+.5f*Sin(2*u/3-.17f);p.glasses=2*after;
   p.lid=Blink(u,2.26f);
  }else if(m==Mood.Think){
   float eyes=Ramp(u,.83f,1.19f)-Ramp(u,2.22f,2.58f);
   float turn=Ramp(u,.96f,1.6f)-Ramp(u,2.35f,2.99f);
   p.yaw=16-34*turn;p.pitch=-13+5*Sin(u/3);
   p.roll=-10+16*turn;p.eyeX=8-16*eyes;p.eyeY=-7;
   p.lift=-4*breath;p.glasses=2*Sin(u/3-.07f);p.lid=Blink(u,2.27f);
  }else if(m==Mood.Happy){
   float dip=Beat(t,0,.24f,.52f),hop=Beat(t,.21f,.57f,1.01f);
   float land=Beat(t,.75f,1.02f,1.36f),settle=Beat(t,1.03f,1.31f,1.8f);
   p.smile=1-Ramp(t,1.36f,2.02f);p.lid*=1-p.smile;
   p.lift+=9*dip-19*hop+7*land-3*settle;p.squash=.09f*dip-.05f*hop+.065f*land;
   p.pitch+=14*dip-12*hop+12*land-4*settle;p.roll+=13*hop-5*land;
   p.glasses=5*Beat(t,.4f,.77f,1.06f)-4*Beat(t,.9f,1.15f,1.48f);
   p.accent=Beat(t,.32f,.69f,1.39f);
  }else{
   float side=Ramp(t,.53f,1.11f),release=1-Ramp(t,1.52f,2.34f);
   p.doubt=release;p.yaw+=(18-34*side)*release;p.roll+=(-8+26*side)*release;
   p.eyeX+=(7-15*Ramp(t,.42f,.75f))*release;p.eyeY=4*release;
   p.pitch+=8*release;p.lid+=Blink(t,.63f);p.glasses=5*Beat(t,.65f,1.2f,2.15f);
   p.accent=Beat(t,.84f,1.23f,1.95f);
  }
  return p;
 }

 // Orthographic projection. Each contour has its own depth above the skull.
 struct View {
  readonly float sy,cy,sp,cp;
  public View(StickerPose p){
   double y=p.yaw*Math.PI/180,x=p.pitch*Math.PI/180;
   sy=(float)Math.Sin(y);cy=(float)Math.Cos(y);sp=(float)Math.Sin(x);cp=(float)Math.Cos(x);
  }
  public PointF P(float x,float y,float z){
   return new PointF(x*cy+z*sy,y*cp+(z*cy-x*sy)*sp);
  }
  public GraphicsPath Surface(GraphicsPath flat,float depth,float curve){
   var pts=flat.PathPoints;
   for(int i=0;i<pts.Length;i++){
    float x=pts[i].X,y=pts[i].Y;
    pts[i]=P(x,y,depth-curve*x*x-.003f*y*y);
   }
   return new GraphicsPath(pts,flat.PathTypes);
  }
 }
 static Color C(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 const int Night=0x202039,White=0xfffdfb;
 static void Dot(Graphics g,int color,float x,float y,float w,float h){
  using(var b=new SolidBrush(C(color)))g.FillEllipse(b,x-w,y-h,w*2,h*2);
 }
 static void Stroke(Graphics g,int color,float width,PointF a,PointF b,PointF c,PointF d){
  using(var pen=new Pen(C(color),width){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawBezier(pen,a,b,c,d);
 }
 static void Shade(Graphics g,GraphicsPath path,int light,int dark,float edge){
  var bounds=path.GetBounds();bounds.Inflate(2,2);
  using(var b=new LinearGradientBrush(bounds,C(light),C(dark),68))g.FillPath(b,path);
  if(edge>0)using(var pen=new Pen(C(Night),edge){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
 }
 // Closed cubic contours. The first pair is the start, then three pairs per segment.
 static GraphicsPath Curl(params float[] coords){
  var path=new GraphicsPath();
  for(int i=2;i<coords.Length;i+=6)
   path.AddBezier(coords[i-2],coords[i-1],coords[i],coords[i+1],coords[i+2],coords[i+3],coords[i+4],coords[i+5]);
  path.CloseFigure();return path;
 }
 static void Velvet(Graphics g,GraphicsPath path,int light,int dark,int border,float width){
  Shade(g,path,light,dark,0);
  using(var pen=new Pen(C(border),width){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
 }
 // The skull occludes the inner edge of each ear. Longer hair hides the resting ear.
 static void EarShell(Graphics g,PointF a,float w,float h){
   Dot(g,White,a.X,a.Y,w+8,h+8);Dot(g,Night,a.X,a.Y,w+3,h+3);
   Dot(g,0xffb285,a.X,a.Y,w-3,h-3);
   Dot(g,0xe57965,a.X,a.Y,w*.53f,h*.52f);
   Stroke(g,0xffc494,7,new PointF(a.X-7,a.Y+10),new PointF(a.X-3,a.Y-9),new PointF(a.X+12,a.Y+5),new PointF(a.X+5,a.Y-7));
 }
 static void EarFold(Graphics g,PointF center,float a){
   float ex=center.X,ey=center.Y;
   Stroke(g,0xb95a50,6*a,new PointF(ex-2,ey+15),new PointF(ex-1,ey-9),
    new PointF(ex+26,ey+1),new PointF(ex+6,ey-19));
 }
 static void DrawEars(Graphics g,StickerPose p,View v,bool tucked,float offset){
  for(int side=-1;side<=1;side+=2){
   float e=side==1?p.ear:0;
   float reveal=tucked?Ramp(e,0,.68f):1;
   if(reveal<.001f)continue;
   var origin=g.Save();
   if(tucked){
    g.TranslateTransform(85+offset,8);g.ScaleTransform(reveal,reveal);g.TranslateTransform(-85,-8);
   }
   PointF a=v.P(side*(98+20*e),9-6*e,0);
   float w=22+13*e,h=28+16*e;
   EarShell(g,a,w,h);
   g.Restore(origin);
  }
 }
 static void ListeningDetail(Graphics g,StickerPose p,View v,float offset,bool tucked=false){
  var origin=g.Save();g.TranslateTransform(offset,0);
  float reveal=tucked?Ramp(p.ear,0,.68f):1;
  if(p.ear>.02f&&reveal>.001f){
   var fold=g.Save();
   if(tucked){g.TranslateTransform(85,8);g.ScaleTransform(reveal,reveal);g.TranslateTransform(-85,-8);}
   float a=p.ear;
   PointF center=v.P(98+20*a,9-6*a,0);
   EarFold(g,center,a);
   g.Restore(fold);
  }
  if(p.bold&&p.echo>.025f){
   using(var pen=new Pen(C(0x56e5ff),8*p.echo){StartCap=LineCap.Round,EndCap=LineCap.Round}){
    g.DrawArc(pen,88,-35,68,76,-36,72);
    g.DrawArc(pen,87,-48,85,103,-36,72);
   }
  }else if(p.echo>.025f){
    using(var pen=new Pen(C(0x75e4ff),6*p.echo){StartCap=LineCap.Round,EndCap=LineCap.Round})
     g.DrawArc(pen,87+8*p.echo,-34,70,78,-32,64);
  }
  g.Restore(origin);
 }
 static void DrawSticker(Graphics g,float x,float y,float size,StickerPose p,int set=2){
  var save=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x,y);
  g.ScaleTransform(size/310,size/310);var headSpace=g.Save();
  if(set>=Baron&&set<=Breeze){DrawTeam(g,p,set);g.Restore(save);return;}
  if(set==LembSet){DrawLemb(g,p);g.Restore(save);return;}
  if(set==FrostSet){DrawFrost(g,p);g.Restore(save);return;}
  if(p.bold)g.ScaleTransform(.94f,.94f);
  g.TranslateTransform(-10*p.ear,p.lift);
  g.RotateTransform(p.roll);g.ScaleTransform(1+p.squash*.65f,1-p.squash);
  View v=new View(p);
  DrawEars(g,p,v,false,0);
  Dot(g,White,0,1,110,124);
  using(var head=new GraphicsPath()){
   head.AddEllipse(-99,-109,198,219);
   Shade(g,head,0xffe6be,0xe78a6c,7);
  }
  Dot(g,0xffedce,-32,-79,19,6);
  // Beard wraps around the jaw, with the upper lip following the chin.
  for(int side=-1;side<=1;side+=2){
   PointF cheek=v.P(side*58,31,66);
   Dot(g,0xf69079,cheek.X,cheek.Y,15,7);
   if(p.blush>.01f){
    float cy=cheek.Y+4;
    Dot(g,0xff5469,cheek.X,cy,16*p.blush,9*p.blush);
    for(int k=-1;k<=1;k++)Dot(g,0xffab99,cheek.X+8*k*p.blush,cy,2*p.blush,5*p.blush);
   }
  }
  using(var beard=new GraphicsPath()){

   PointF lip=v.P(0,27,83);
   float lx=lip.X*.85f,ly=lip.Y+26;
   beard.AddBezier(-98,9,-88,44,lx-58,ly,lx-41,ly);
   beard.AddBezier(lx-41,ly,lx-33,ly-37,lx+33,ly-37,lx+41,ly);
   beard.AddBezier(lx+41,ly,lx+58,ly,87,44,98,9);
   beard.AddBezier(98,9,97,89,44,114,0,114);
   beard.AddBezier(0,114,-58,114,-96,77,-98,9);
   Shade(g,beard,0x474568,0x191a32,6);
  }
  for(int i=-1;i<=1;i+=2){
   Stroke(g,Night,9,v.P(i*76,-9,80),v.P(i*85,-10,64),v.P(i*94,-8,39),v.P(i*97,-6,16));
   float brow=-46-10*p.smile+9*i*p.doubt;
   if(p.bold){
    brow=-47-9*p.smile-11*p.attentive+(7*i-5)*p.curious+(5*i+2)*p.thought;
    Stroke(g,Night,10,v.P(i*18,brow-20*p.doubt,89),v.P(i*31,brow-11,86),
     v.P(i*51,brow-9+13*p.doubt,80),v.P(i*64,brow+8*p.doubt,72));
   }else Stroke(g,Night,8,v.P(i*20,brow-7*p.doubt,89),v.P(i*31,brow-8,86),
    v.P(i*49,brow-8,80),v.P(i*62,brow+4*p.doubt,72));
  }
  PointF mouth=v.P(0,61,83);
  Dot(g,0xffbe94,mouth.X,mouth.Y,30,17+5*p.smile);
  float my=mouth.Y-4*p.smile+6*p.doubt,mx=mouth.X;
  float bend=6+11*p.smile-15*p.doubt;
  if(p.bold){
   float width=17+2*p.doubt+4*p.smile-10*p.thought-15*p.attentive;
   float curve=8-29*p.doubt-8*p.thought-6*p.attentive;
   Stroke(g,Night,9,new PointF(mx-width,my),new PointF(mx-width*.52f,my+curve),
    new PointF(mx+width*.52f,my+curve),new PointF(mx+width,my));
   if(p.attentive>.02f)Dot(g,Night,mx,my,10*p.attentive,11*p.attentive);
   if(p.smile>.01f){
    Dot(g,Night,mx,my+3,24*p.smile,17*p.smile);
    Dot(g,0xff6288,mx,my+11,14*p.smile,7*p.smile);
    Dot(g,White,mx,my-5,17*p.smile,5*p.smile);
   }
  }else{
  Stroke(g,Night,8,new PointF(mx-16,my-2),new PointF(mx-7,my+bend),new PointF(mx+9,my+bend),new PointF(mx+16,my-3));
  if(p.smile>.01f){
   Dot(g,Night,mx,my+4,19*p.smile,11*p.smile);
   Dot(g,0xf58089,mx,my+10,9*p.smile,4*p.smile);
   Dot(g,White,mx,my-1,13*p.smile,3*p.smile);
  }
  }
  float gy=p.glasses-3;
  Stroke(g,Night,11,v.P(-19,gy-5,106),v.P(-8,gy-15,110),v.P(8,gy-15,110),v.P(19,gy-5,106));
  for(int i=-1;i<=1;i+=2){
   using(var flat=PaintKit.Round(i*45-36,gy-24,72,53,16))
   using(var lens=v.Surface(flat,107,.0055f)){
    Shade(g,lens,0xffffff,0xc0e4fa,10);
    var clip=g.Save();g.SetClip(lens,CombineMode.Intersect);
    PointF eye=v.P(i*45+p.eyeX,gy+3+p.eyeY,92);
    float shut=Math.Max(p.lid,p.smile);
    if(p.bold){
     float wide=12+2*p.attentive+2*p.doubt;
     Dot(g,Night,eye.X,eye.Y,wide*(1-p.smile)+.1f,14*(1-.92f*shut));
     if(shut<.9f){
      Dot(g,White,eye.X-4,eye.Y-5,4*(1-shut),4*(1-shut));
      Dot(g,White,eye.X+5,eye.Y+4,2.4f*(1-shut),2.4f*(1-shut));
     }
     if(p.smile>.01f)Stroke(g,Night,10*p.smile,new PointF(eye.X-15,eye.Y+6),
      new PointF(eye.X-9,eye.Y-14),new PointF(eye.X+9,eye.Y-14),new PointF(eye.X+15,eye.Y+6));
    }else{
    Dot(g,Night,eye.X,eye.Y,10*(1-p.smile)+.1f,13*(1-.91f*shut));
    if(shut<.85f)Dot(g,White,eye.X-3,eye.Y-5,3*(1-shut),3*(1-shut));
    if(p.smile>.01f)Stroke(g,Night,8*p.smile,new PointF(eye.X-11,eye.Y+4),
     new PointF(eye.X-7,eye.Y-10),new PointF(eye.X+7,eye.Y-10),new PointF(eye.X+11,eye.Y+4));
    }
    g.Restore(clip);
    if(i==1&&p.tear>.02f){
     float tx=eye.X+12,ty=eye.Y+17+13*p.tear;
     Dot(g,0x3575c9,tx,ty,10*p.tear,15*p.tear);
     Dot(g,0x72e2ff,tx,ty,8*p.tear,13*p.tear);
     Dot(g,White,tx-2,ty-3,3*p.tear,4*p.tear);
    }
   }
  }
  PointF nose=v.P(0,23,119);
  Dot(g,0xb95951,nose.X,nose.Y+3,14,10);
  Dot(g,0xff996f,nose.X,nose.Y,14,10);
  Dot(g,0xffd5a5,nose.X-4,nose.Y-4,5,2.5f);
  ListeningDetail(g,p,v,0);
  if(!p.bold&&p.accent>.025f){
   if(p.smile>.1f){
    Star(g,97,-86,23*p.accent);Star(g,-115,-48,14*p.accent);
   }else if(p.doubt>.1f){
    var question=g.Save();g.TranslateTransform(84,-89);g.ScaleTransform(p.accent,p.accent);
    Stroke(g,0xffda73,8,new PointF(-11,-10),new PointF(-9,-32),new PointF(26,-15),new PointF(6,-2));
    Stroke(g,0xffda73,8,new PointF(6,-2),new PointF(1,1),new PointF(0,1),new PointF(0,5));
    Dot(g,0xffda73,0,17,4.6f,4.6f);g.Restore(question);
   }
  }
  g.Restore(headSpace);
  if(p.bold)Accents(g,p);
  g.Restore(save);
 }
 static void Star(Graphics g,float x,float y,float r){
  var pts=new PointF[8];
  for(int i=0;i<8;i++){
   double a=i*Math.PI/4;float l=i%2==0?r:r*.35f;
   pts[i]=new PointF(x+l*(float)Math.Cos(a),y+l*(float)Math.Sin(a));
  }
  using(var b=new SolidBrush(C(0xffdc67)))g.FillPolygon(b,pts);
 }
}


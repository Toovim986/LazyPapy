using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed partial class Mascot {
 // IDs 0 and 1 are retired. Keep the saved IDs independent of picker positions.
 public static readonly string[] SetNames={"Fenelonov","Grandfather Frost","Lamb","Наиль","Аня","Ваня","Вика","Настя"};
 static readonly int[] SetIds={2,FrostSet,LembSet,Baron,Lens,Pilot,Spark,Breeze};
 int selected;
 public int SetIndex {
  get{return SetIds[selected];}
  set{selected=Math.Max(0,Array.IndexOf(SetIds,value));}
 }
 public int SelectedRow {
  get{return selected;}
  set{SetIndex=SetIds[value];}
 }

 public static void Portrait(Graphics g,int row,float x,float y,float size){
  DrawSticker(g,x,y,size,Expressive(Mood.Idle,0),SetIds[row]);
 }

 StickerPose Animate(Mood state,float t){
  return Expressive(state,t);
 }
 static StickerPose Expressive(Mood state,float t){
  StickerPose p=Choreography(state,t);
  p.bold=true;
  float u=t%3,breath=Sin(u/3);
  if(state==Mood.Unsure){
   // Flinch, shake twice, then drop the gaze and let the glasses slip.
   float sad=1-Ramp(t,2.13f,2.85f);
   float shake=Beat(t,.21f,.54f,1.94f)*Sin((t-.18f)*1.57f);
   float sink=Ramp(t,.19f,.81f)*sad;
   p.doubt=sad;p.accent=0;
   p.yaw=Mix(p.yaw,23*shake-8*sink,sad);
   p.roll=Mix(p.roll,8*shake+10*sink,sad);
   p.pitch=Mix(p.pitch,11*sink-8*Beat(t,.04f,.23f,.51f),sad);
   p.lift=Mix(p.lift,16*sink-7*Beat(t,0,.24f,.51f),sad);
   p.eyeX=Mix(p.eyeX,-7+5*shake,sad);p.eyeY=7*sink;
   p.lid=Mix(p.lid,Blink(t,.23f)+Beat(t,.81f,1.01f,1.41f),sad);
   p.glasses=4*sink+2*shake;p.squash=.055f*sink;
   p.flash=Beat(t,.17f,.44f,.98f)+Beat(t,.94f,1.23f,1.85f);
   p.tear=Beat(t,1.17f,1.7f,2.46f);
   p.blush=Ramp(t,.2f,.75f)*sad;
  }else if(state==Mood.Happy){
   float rebound=Beat(t,.97f,1.36f,1.92f);
   p.smile=1-Ramp(t,1.75f,2.47f);
   p.lift-=6*Beat(t,.27f,.58f,1.03f)+11*rebound;
   p.roll+=8*Beat(t,.29f,.63f,1.03f)-10*rebound;
   p.accent+=.85f*Beat(t,1.05f,1.48f,2.19f);
   p.blush=.65f*p.smile;
  }else if(state==Mood.Think){
   p.thought=1;p.phase=breath;p.eyeY=-9;
   p.pitch-=4;p.roll*=1.32f;p.lift+=9;
   p.eyeX*=1.28f;p.glasses+=3;
  }else if(state==Mood.Listen){
   float perk=Beat(u,.54f,.94f,1.52f)+.75f*Beat(u,1.55f,1.86f,2.58f);
   p.ear=.87f+.34f*perk;p.roll-=5*perk;
   p.echo=.38f+.62f*perk;p.eyeX=10;p.eyeY=-2-3*perk;
   p.lift+=6*perk;p.attentive=1;
  }else{
   float curious=Beat(u,.34f,.93f,1.97f);
   p.roll-=8*curious;p.yaw*=1.7f;p.eyeX*=1.8f;
   p.lift-=4*curious;p.curious=curious;
   p.lid+=Blink(u,2.52f);
  }
  return p;
 }
 static void Bolt(Graphics g,float x,float y,float scale,float angle){
  if(scale<.025f)return;
  var save=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale);
  var points=new[]{new Point(-14,-18),new Point(5,-18),new Point(1,-5),new Point(14,-5),
                   new Point(-5,21),new Point(-1,4),new Point(-13,4)};
  using(var pen=new Pen(C(White),5){LineJoin=LineJoin.Round})g.DrawPolygon(pen,points);
  using(var b=new SolidBrush(C(0xff344a)))g.FillPolygon(b,points);
  g.Restore(save);
 }
 static void Accents(Graphics g,StickerPose p){
  Bolt(g,-69,-109,p.flash,-26);
  Bolt(g,0,-122,p.flash*.76f,8);
  Bolt(g,72,-104,p.flash,27);
  if(p.thought>.02f){
   var s=g.Save();g.TranslateTransform(85,-111+4*p.phase);g.ScaleTransform(p.thought,p.thought);
   Dot(g,White,-36,31,5,5);Dot(g,White,-25,19,9,9);
   Dot(g,White,0,0,45,24);
   for(int i=-1;i<=1;i++){
    float r=5+3*(1-Math.Min(1,Math.Abs(p.phase-i)));
    Dot(g,Night,19*i,0,r,r);
   }
   g.Restore(s);
  }
  if(p.accent>.02f){
   Star(g,-107,-94,29*p.accent);Star(g,111,-66,31*p.accent);
   Star(g,76,-120,16*p.accent);Star(g,-115,57,15*p.accent);
  }
 }
}

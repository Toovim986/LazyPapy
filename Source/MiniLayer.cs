using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A click-through, non-activating surface outside the recorder's rounded region.
sealed class MiniLayer:Form{
 [StructLayout(LayoutKind.Sequential,Pack=1)]
 struct BlendInfo{public byte operation,flags,opacity,alpha;}
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr window,IntPtr screen,ref Point at,ref Size size,IntPtr source,ref Point origin,int key,ref BlendInfo blend,int flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;if(pin)p.ExStyle|=8;return p;}}
 readonly bool pin;
 public MiniLayer(bool topmost=true){
  pin=topmost;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
 }
 public void PaintLayer(Form owner,Rectangle box,float scale,Action<Graphics> draw){
  using(var image=new Bitmap(box.Width,box.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(image)){
    g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    draw(g);
   }
   IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
   if(dc==IntPtr.Zero)return;
   IntPtr bitmap=IntPtr.Zero,old=IntPtr.Zero;
   try{
    bitmap=image.GetHbitmap(Color.FromArgb(0));
    old=SelectObject(dc,bitmap);
    var at=box.Location;var size=box.Size;var origin=Point.Empty;
    var blend=new BlendInfo{opacity=255,alpha=1};
    if(UpdateLayeredWindow(Handle,IntPtr.Zero,ref at,ref size,dc,ref origin,0,ref blend,2)){
     if(!Visible)Show(owner);
    }else Hide();
   }finally{
    if(old!=IntPtr.Zero)SelectObject(dc,old);
    if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
    DeleteDC(dc);
   }
  }
 }
}

partial class Bubble{
 static Color C(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static int[] accents={0x92caff,0x74e4c1,0xc0a1ff,0xffc682,0xffa0bb};
 static int[] glows={0x3177ff,0x00ad95,0x8248ff,0xf57428,0xd63174};
 static Color ink=C(0xf5f6fa);

 static void Stroke(Graphics g,Color c,float width,params float[] a){
  using(var p=new Pen(c,width)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   for(int i=2;i<a.Length;i+=2)g.DrawLine(p,a[i-2],a[i-1],a[i],a[i+1]);
  }
 }
 static void Glow(Graphics g,float x,float y,float w,float h,Color c,int opacity){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-w/2,y-h/2,w,h);
   using(var b=new PathGradientBrush(path)){
    b.CenterColor=Color.FromArgb(opacity,c);b.SurroundColors=new[]{Color.FromArgb(0,c)};
    b.Blend=new Blend{Positions=new float[]{0,.25f,.5f,.75f,1},Factors=new float[]{0,.06f,.34f,.78f,1}};
    g.FillPath(b,path);
   }
  }
 }

 readonly MiniLayer light=new MiniLayer(),hint=new MiniLayer();
 readonly Timer fade=new Timer{Interval=16};
 readonly System.Diagnostics.Stopwatch age=new System.Diagnostics.Stopwatch();
 readonly Font modeFont=PaintKit.ButtonTitle();
 int index;
 public Color ModeColor(int i){return C(accents[i>=0&&i<accents.Length?i:index]);}
 Color Accent{get{return ModeColor(index);}}
 public string StyleName{
  get{return labels[index];}
  set{
   index=Math.Max(0,Array.IndexOf(labels,value));
   words.Accent=Accent;words.Invalidate();Invalidate();
   if(Visible&&!finishing){
    Light();age.Restart();ShowHint();fade.Start();
   }
  }
 }
 // Drive the glow from elapsed time, independent of the microphone level and UI frame rate.
 readonly System.Diagnostics.Stopwatch breath=new System.Diagnostics.Stopwatch();
 long nextGlow;
 bool animated;
 public void Pulse(){
  if(!Visible||breath.ElapsedMilliseconds<nextGlow)return;
  if(!animated&&!PaintKit.Motion&&light.Visible!=SystemInformation.HighContrast)return;
  Light();
 }
 void Light(){
  if(!Visible)return;
  if(!breath.IsRunning)breath.Start();
  nextGlow=breath.ElapsedMilliseconds+30;
  animated=PaintKit.Motion;
  if(SystemInformation.HighContrast){light.Hide();return;}
  double phase=animated?breath.Elapsed.TotalSeconds*Math.PI/2:0;
  light.PaintLayer(this,new Rectangle(Left,Bottom,Width,(int)Math.Ceiling(35*scale)),scale,g=>DrawGlow(g,phase,index));
 }
 public static void DrawGlow(Graphics g,double phase,int index){
  Color accent=C(accents[index]);
  float pulse=(float)Math.Sin(phase),drift=(float)Math.Sin(phase*.5);
  float size=1+.045f*pulse;
  // Both panels draw in 526 units. The larger corner radius is 526/13
  // (main panel); leave another two units for the outline and DPI rounding.
  const float center=263,halfSpan=center-43;
  float span=halfSpan*size/1.045f;
  float highlight=26+10*drift;
  Glow(g,center,-2,2*span,68*size,C(glows[index]),50+(int)Math.Round(7*pulse));
  Glow(g,center+highlight,0,2*(span-highlight),35*size,accent,44+(int)Math.Round(8*pulse));
  Glow(g,center+6*drift,0,2*(span-7),14*size,accent,25+(int)Math.Round(3*pulse));
 }
 void HideHint(){fade.Stop();age.Reset();hint.Hide();}
 void ShowHint(){
  long t=age.ElapsedMilliseconds;
  const int duration=2000;
  const float height=40;
  if(!Visible||finishing||t>=duration){HideHint();return;}
  if(t>180&&t<duration-200&&hint.Visible)return;
  float v=PaintKit.Motion?Math.Min(1,Math.Min(t/170f,(duration-t)/200f)):1;
  v=v*v*(3-2*v);
  int y=Top-(int)((height+14-7*(1-v))*scale);
  if(y<Screen.FromControl(this).WorkingArea.Top){HideHint();return;}
  hint.PaintLayer(this,new Rectangle(Left,y,Width,(int)Math.Ceiling((height+2)*scale)),scale,g=>{
   int alpha=(int)(255*v);
   float w=index==2||index==4?474:396;
   using(var p=PaintKit.Round(263-w/2,1,w,height,20))
   using(var b=new SolidBrush(Color.FromArgb(alpha,C(0x22232a))))
   using(var pen=new Pen(Color.FromArgb(alpha,PaintKit.Mix(C(0x30313a),Accent,.27f)),1)){
    g.FillPath(b,p);g.DrawPath(pen,p);
   }
   using(var font=new Font("Segoe UI",14.4f,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(Color.FromArgb(alpha,PaintKit.Mix(Accent,ink,.55f))))
    g.DrawString(Segments.hints[index],font,brush,new RectangleF(263-w/2+12,1,w-24,height),Theme.Center);
  });
 }
 void Frame(Graphics g){
  float h=Height/scale;
  using(var p=PaintKit.Round(.5f,.5f,Width/scale-1,h-1,33.5f))
  using(var br=new LinearGradientBrush(new PointF(0,-2),new PointF(0,h+2),C(0x3a3b42),PaintKit.Mix(C(0x373942),Accent,.42f)))
  using(var pen=new Pen(br,1)){
   g.DrawPath(pen,p);
  }
  if(preview)Stroke(g,C(0x34363e),1,26,111,500,111);
 }
 protected override void Dispose(bool disposing){
  if(disposing){fade.Dispose();hint.Dispose();light.Dispose();modeFont.Dispose();small.Dispose();normal.Dispose();}
  base.Dispose(disposing);
 }
}


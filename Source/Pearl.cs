using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
static class Theme{
 public static readonly StringFormat Center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
 public static readonly Color Track=Color.FromArgb(38,40,45),Muted=Color.FromArgb(168,175,187);
 public static void Shape(Control c,int radius){
  if(c.Width<2||c.Height<2)return;
  using(var p=PaintKit.Round(0,0,c.Width,c.Height,radius)){var old=c.Region;c.Region=new Region(p);if(old!=null)old.Dispose();}
 }
 static readonly Bitmap brand=LoadBrand();
 // Reuse the transparent SVG export as an alpha mask for the wordmark color.
 static readonly Bitmap headerMark=LoadMark();
 static Bitmap LoadMark(){
  using(var stream=typeof(Theme).Assembly.GetManifestResourceStream("LazyPapy.Brand")){
   if(stream==null)return null;
   using(var mask=new Bitmap(stream)){
    var mark=new Bitmap(mask.Width,mask.Height);
    using(var g=Graphics.FromImage(mark))
    using(var attr=new System.Drawing.Imaging.ImageAttributes()){
     var ink=PaintKit.Ink;
     var m=new System.Drawing.Imaging.ColorMatrix();
     m.Matrix00=m.Matrix11=m.Matrix22=0;
     m.Matrix40=ink.R/255f;m.Matrix41=ink.G/255f;m.Matrix42=ink.B/255f;
     attr.SetColorMatrix(m);
     g.DrawImage(mask,new Rectangle(Point.Empty,mark.Size),0,0,mask.Width,mask.Height,GraphicsUnit.Pixel,attr);
    }
    return mark;
   }
  }
 }
 public static void HeaderLogo(Graphics g,float x,float y,float size){
  if(headerMark==null){Logo(g,x,y,size);return;}
  var state=g.Save();
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.DrawImage(headerMark,x-size/2,y-size/2,size,size);
  g.Restore(state);
 }
 static Bitmap LoadBrand(){
  using(var stream=typeof(Theme).Assembly.GetManifestResourceStream("LazyPapy.ico"))
  using(var icon=new Icon(stream,128,128))return icon.ToBitmap();
 }
 public static void Logo(Graphics g,float x,float y,float size){
  var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.FillEllipse(Brushes.WhiteSmoke,x-size/2,y-size/2,size,size);
  g.DrawImage(brand,x-size*.44f,y-size*.44f,size*.88f,size*.88f);
  g.Restore(state);
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 public static Icon AppIcon(){
  using(var bmp=new Bitmap(64,64)){
   using(var g=Graphics.FromImage(bmp))Logo(g,32,32,63);
   var handle=bmp.GetHicon();
   try{using(var icon=Icon.FromHandle(handle))return (Icon)icon.Clone();}
   finally{DestroyIcon(handle);}
  }
 }

}
class Wave:Control {
 public readonly Mascot mascot=new Mascot();
 public bool live;public float level;
 static readonly Bitmap orb=MakeOrb();
 public Wave(){DoubleBuffered=true;TabStop=false;Cursor=Cursors.Hand;AccessibleName="Начать или остановить диктовку";}
 static Bitmap MakeOrb(){
  var img=new Bitmap(240,240);
  var pal=new[]{0x10121f,0x141721,0x38456b,0x87bfff,0xffecdf,0xb9aadb,0x4d446a,0x211c30,0x111520,0x375979,0x8acbff,0xdedffb,0xffe6c6,0x615e84,0x142034};
  for(int j=0;j<240;j++)for(int i=0;i<240;i++){
   double x=(i-119.5)/120,y=(j-119.5)/120,d=x*x+y*y;
   if(d>1)continue;
   double z=Math.Sqrt(1-d),u=x*z,v=y*z;
   double a=2.3*u-1.6*v+1.3*z+Math.Sin(4*u+3*v+z)*.7;
   double t=7+6.9*Math.Sin(1.7*a+Math.Sin(5*v-3*u)+.25*Math.Cos(5*z));
   int n=(int)t;Color c=PaintKit.Mix(Color.FromArgb(pal[n]),Color.FromArgb(pal[n+1]),(float)(t-n));
   double rim=Math.Exp(-Math.Pow((z-.25)*11,2))*.76+.22*(1-z);
   double light=Math.Exp(-35*((x+.34)*(x+.34)+(y+.76)*(y+.76)))+.75*Math.Exp(-95*((x-.54)*(x-.54)+(y-.51)*(y-.51)));
   c=PaintKit.Mix(c,Color.FromArgb(162,213,255),(float)rim);
   img.SetPixel(i,j,PaintKit.Mix(c,Color.White,(float)Math.Min(1,light)));
  }
  return img;
 }
 public static void Pearl(Graphics g,float x,float y,float size,float angle){
  var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.DrawImage(orb,-size/2,-size/2,size,size);g.Restore(s);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.ScaleTransform(Width/230f,Height/168f);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var glow=new GraphicsPath()){
   glow.AddEllipse(31,8,168,168);
   using(var b=new PathGradientBrush(glow){CenterColor=Color.FromArgb(154,94,165,251),SurroundColors=new[]{Color.Transparent}})g.FillPath(b,glow);
  }
  int lit=live?(int)Math.Round(Math.Min(1,level)*37):0;
  for(int i=0;i<=36;i++){
   double t=i*Math.PI/36;float x=-(float)Math.Cos(t),y=-(float)Math.Sin(t);
   using(var p=new Pen(i<lit?PaintKit.Violet:Color.FromArgb(93,100,113),1.7f))
    g.DrawLine(p,115+74*x,90+74*y,115+83*x,90+83*y);
  }
  mascot.Draw(g,115,90,148);
 }
}


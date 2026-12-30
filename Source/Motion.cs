using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Diagnostics;
static class PaintKit {
 public const float TitleSize=16;
 public static Font ButtonTitle(float scale=1){return new Font("Segoe UI Semibold",TitleSize*scale,GraphicsUnit.Pixel);}
 public static Color Paper=Color.FromArgb(25,26,30), Ink=Color.FromArgb(245,246,250), Violet=Color.FromArgb(139,201,255);
 public static bool Effects=true; public static bool Motion{get{return Effects&&!SystemInformation.HighContrast;}}
 public static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float a=Math.Min(2*r,Math.Min(w,h));
  p.AddArc(x,y,a,a,180,90);p.AddArc(x+w-a,y,a,a,270,90);p.AddArc(x+w-a,y+h-a,a,a,0,90);p.AddArc(x,y+h-a,a,a,90,90);p.CloseFigure();return p;
 }
 public static void Fill(Graphics g,Color c,float x,float y,float w,float h,float r){
  using(var p=Round(x,y,w,h,r))using(var b=new SolidBrush(c))g.FillPath(b,p);
 }
 public static Color Mix(Color a,Color b,float t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}

}
sealed class Soft:Button{
 Timer anim=new Timer{Interval=15};float over,depth;bool hover,down;
 public bool primary,arrow,bar;
 public int AvatarRow=-1;
 public float StopScale=-1;
 public enum Symbol {None,Settings,Minimize,Close}
 public Symbol HeaderIcon;
 void DrawHeader(Graphics g){
  float scale=Height/36f*(1-.09f*depth);
  g.TranslateTransform(Width/2f,Height/2f);
  g.ScaleTransform(scale,scale);
  var highlight=HeaderIcon==Symbol.Close?Color.FromArgb(255,111,120):PaintKit.Violet;
  var color=Focused&&ShowFocusCues?PaintKit.Violet:PaintKit.Mix(Color.FromArgb(221,226,234),highlight,over);
  using(var pen=new Pen(color,1.95f)){
   pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   if(HeaderIcon==Symbol.Minimize)g.DrawLine(pen,-7,-.5f,7,-.5f);
   else if(HeaderIcon==Symbol.Close){
    g.DrawLine(pen,-6,-6,6,6);g.DrawLine(pen,-6,6,6,-6);
   }else{
    var teeth=new PointF[24];int[] offsets={-10,10,18,42};
    for(int i=0;i<24;i++){
     double angle=(60*(i/4)+offsets[i%4])*Math.PI/180;
     float radius=i%4<2?8.2f:6.25f;
     teeth[i]=new PointF(radius*(float)Math.Sin(angle),radius*(float)Math.Cos(angle));
    }
    g.DrawPolygon(pen,teeth);g.DrawEllipse(pen,-2.5f,-2.5f,5,5);
   }
  }
 }
 Font title;
 public Soft(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;
  anim.Tick+=(s,e)=>{over+=((hover?1:0)-over)*.29f;depth+=((down?1:0)-depth)*.45f;
   if(Math.Abs(over-(hover?1:0))<.02 && Math.Abs(depth-(down?1:0))<.02){anim.Stop();over=hover?1:0;depth=down?1:0;}Invalidate();};
  MouseEnter+=(s,e)=>{hover=true;Go();};MouseLeave+=(s,e)=>{hover=down=false;Go();};
  MouseDown+=(s,e)=>{down=true;Go();};MouseUp+=(s,e)=>{down=false;Go();};
  GotFocus+=(s,e)=>Invalidate();LostFocus+=(s,e)=>Invalidate();
 }
 void Go(){if(PaintKit.Motion)anim.Start();else{over=hover?1:0;depth=down?1:0;Invalidate();}}
 protected override void Dispose(bool d){if(d){anim.Dispose();if(title!=null)title.Dispose();}base.Dispose(d);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(bar?Color.FromArgb(13,14,17):Parent.BackColor);float z=g.DpiX/96f;
  if(HeaderIcon!=Symbol.None){DrawHeader(g);return;}
  if(StopScale>=0){
   float size=Math.Min(Width,Height),m=Math.Max(0,Math.Min(1.16f,StopScale));
   float diameter=size*(.35f-.08f*m+.025f*over-.03f*depth);
   var red=Color.FromArgb(255,77,88);
   var ring=Focused&&ShowFocusCues?PaintKit.Violet:PaintKit.Mix(Color.FromArgb(115,119,130),red,Math.Min(1,.56f*over+.75f*m));
   g.TranslateTransform(Width/2f,Height/2f);
   float r=size/2-2*z-depth*z;
   using(var pen=new Pen(ring,1.6f*z))g.DrawEllipse(pen,-r,-r,2*r,2*r);
   PaintKit.Fill(g,Enabled?red:Theme.Muted,-diameter/2,-diameter/2,diameter,diameter,diameter*(.5f-.32f*m));
   return;
  }
  bool active=primary||BackColor==PaintKit.Violet;
  int off=(int)Math.Round(depth*2*z);
  var bg=PaintKit.Mix(active?PaintKit.Violet:Theme.Track,active?Color.White:Color.FromArgb(54,60,72),over);
  PaintKit.Fill(g,Focused&&ShowFocusCues?PaintKit.Violet:active?PaintKit.Violet:Color.FromArgb(57,60,68),0,off,Width,Height-off,Height/2f);
  PaintKit.Fill(g,bg,1,1+off,Width-2,Height-3-off,Height/2f);
  var fg=!Enabled?Color.Gray:active?Color.Black:PaintKit.Ink;
  int left=arrow?(int)(16*z):3;
  if(AvatarRow>=0){
   Mascot.Portrait(g,AvatarRow,22*z,(Height+off)/2f,Height-2*z);
   left=(int)(43*z);
  }
  if(title==null||title.Size!=PaintKit.TitleSize*z){
   if(title!=null)title.Dispose();
   title=PaintKit.ButtonTitle(z);
  }
  TextRenderer.DrawText(g,Text,title,new Rectangle(left,off,Width-left-(arrow?(int)(38*z):3),Height-2-off),fg,(arrow?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter)|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
  if(arrow)DynamicMenu.Bars(g,Width-21*z,Height/2f+off,z,0,Enabled?PaintKit.Violet:fg);
 }
}
partial class App{
 Wave wave=new Wave();
 Soft Pick(ComboBox c,int x,int y,int w){
  return Place(DynamicMenu.Selector(c),x,y,w,37);
 }
 Segments dock;
 TranscriptWindow stream;
 Panel settingsPanel;
 Button record;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ReleaseCapture();
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 void DragWindow(object sender,MouseEventArgs e){
  dock.Collapse();if(e.Button==MouseButtons.Left&&e.Y<70*ClientSize.Width/620){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}
 }
 void HeaderButton(Soft.Symbol icon,int x,string label,Action action){
  var button=(Soft)ActionButton("",x,16,38,false,action);
  button.HeaderIcon=icon;button.AccessibleName=label;
 }
 void Design(){
  BackColor=PaintKit.Paper;DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;ClientSize=new Size(620,470);
  Resize+=(s,e)=>Theme.Shape(this,Width/13);Theme.Shape(this,47);
  Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float z=dock==null?1:dock.Width/576f;
   g.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);g.ScaleTransform(z,z);
   Theme.HeaderLogo(g,44,33,38);
   PaintKit.Fill(g,Color.FromArgb(13,14,17),21,386,578,64,32);
   using(var p=PaintKit.Round(1,1,618,468,47))using(var pen=new Pen(Color.FromArgb(73,76,82)))g.DrawPath(pen,p);
  };
  MouseDown+=DragWindow;
  Caption("LazyPapy",68,13,124,40,16,true).MouseDown+=DragWindow;
  badge=Caption("",194,16,128,27,9,false);
  HeaderButton(Soft.Symbol.Settings,460,"Настройки",()=>{if(mic!=null||busy)return;settingsPanel.Visible=!settingsPanel.Visible;settingsPanel.BringToFront();wave.Visible=!settingsPanel.Visible;});
  HeaderButton(Soft.Symbol.Minimize,506,"В трей",ToTray);
  HeaderButton(Soft.Symbol.Close,552,"Скрыть в трей",ToTray);
  Place(wave,195,40,230,168);
  status=Place(new PromptStatus{Text="Загрузка модели…",Font=new Font("Segoe UI",12),ForeColor=teal},24,204,572,28);
  tip=Caption("",32,230,556,36,9.5f,false);tip.TextAlign=ContentAlignment.MiddleCenter;tip.ForeColor=Theme.Muted;tip.AutoEllipsis=true;
  wave.Click+=(s,e)=>RecordClick();
 }
 void RecordClick(){if(voice!=null&&!assigning)Trigger(false);}
 void Preferences(){
  settingsPanel=Place(new Panel{BackColor=PaintKit.Paper,Visible=false},16,58,588,260);
  var p=settingsPanel;
  var title=Caption("Микрофон",33,61,320,24,12,true);
  var pick=Pick(sources,33,87,548);
  dot.Top=128;editProfile.Top=271;
  var dict=ActionButton("Словарь",33,271,168,false,()=>System.Diagnostics.Process.Start("notepad.exe","dictionary.txt"));
  var done=ActionButton("Готово",413,271,168,true,()=>{p.Hide();wave.Show();box.Focus();});
  var effect=Place(new CheckBox{Text="Анимация",Checked=PaintKit.Effects},246,128,108,32);
  var sets=Mascot.SetNames;
  var stickerPicker=Place(new Soft{Text=sets[wave.mascot.SelectedRow],AvatarRow=wave.mascot.SelectedRow,arrow=true,AccessibleName="Выбрать аватар",AccessibleRole=AccessibleRole.ButtonDropDown},356,127,225,34);
  stickerPicker.Click+=(s,e)=>DynamicMenu.Open(stickerPicker,sets,wave.mascot.SelectedRow,i=>{
   wave.mascot.SelectedRow=i;stickerPicker.AvatarRow=i;stickerPicker.Text=sets[i];wave.Invalidate();Save();
  });
  effect.CheckedChanged+=(s,e)=>{PaintKit.Effects=effect.Checked;status.Run();Save();};
  second.Text="Enter меняет язык при диктовке с ИИ";Place(second,33,165,355,32);
  var advanced=ActionButton("Модели и API",397,163,184,false,()=>Manage(engine));
  copyOnFailure.Text="Заменять содержимое буфера обмена, если вставка не удалась";
  Place(copyOnFailure,33,199,548,30);
  copyOnFailure.CheckedChanged+=(s,e)=>Save();
  var audioTitle=Caption("Звук при диктовке",33,230,246,34,11,false);
  string[] modes={"Без изменений","Приглушить до 10%","Полная тишина"};
  var audio=Place(new Soft{Text=modes[playbackMode],arrow=true,AccessibleName="Звук при диктовке"},298,230,283,34);
  audio.Click+=(s,e)=>DynamicMenu.Open(audio,modes,playbackMode,i=>{
   playbackMode=i;audio.Text=modes[i];Save();
  });
  second.CheckedChanged+=(s,e)=>Save();
  foreach(var c in new Control[]{title,pick,dict,done,editProfile,dot,effect,stickerPicker,second,advanced,copyOnFailure,audioTitle,audio}){int x=c.Left-p.Left,y=c.Top-p.Top;c.Parent=p;c.Location=new Point(x,y);}
 }
}

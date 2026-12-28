using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// Native Dynamic Menu. DesignBookmark /motion-src/dynamic-menu/menu.js
// Spring.Step shares the four substeps and 1/30 s cap with Rubber Dock.
sealed partial class DynamicMenu : Form, IMessageFilter {
 static DynamicMenu current;
 // The icon follows the right edge. Critically damp both edges and rotation
 // so the cross settles only once, while the list still springs into view.
 readonly Spring leftEdge,rightEdge,heightSpring,toggle=new Spring(0,480,44);
 Spring[] rows;
 readonly Timer frame=new Timer{Interval=15};
 readonly Stopwatch watch=new Stopwatch();
 readonly Control trigger;
 readonly Form host;
 Rectangle anchor;
 readonly Rectangle screen;
 string[] items;
 string caption;
 readonly Font itemFont,detailFont;
 string[] details=new string[0];
 int recommended=-1;
 int fullLeft;
 readonly Bubble recorder;
 readonly Bitmap[] portraits;
 Color Accent(int i){return recorder==null?PaintKit.Violet:recorder.ModeColor(i);}
 Action<int> select;
 readonly int head,row,pad;
 int selected,visibleCount,fullWidth,actionRow=-1;
 Action action;
 readonly float z;
 readonly bool above,passive;
 int first,index,hover=-1;
 bool opening,finished;
 double elapsed;
 ToolTip hint=new ToolTip{InitialDelay=380};
 public static void Bars(Graphics g,float x,float y,float scale,double progress,Color color){
  float t=(float)Math.Max(0,Math.Min(1,progress));
  float turn=t*t*(3-2*t);
  using(var pen=new Pen(color,2f*scale){StartCap=LineCap.Round,EndCap=LineCap.Round})
   for(int sign=-1;sign<=1;sign+=2){
    var state=g.Save();
    g.TranslateTransform(x,y+sign*4f*(1-t)*scale);g.RotateTransform(-sign*45*turn);
    g.DrawLine(pen,-8*scale,0,8*scale,0);g.Restore(state);
   }
 }
 public static Soft Selector(ComboBox data){
  var b=new Soft{arrow=true,Text=data.Text,AccessibleName=data.AccessibleName,AccessibleRole=AccessibleRole.ButtonDropDown};
  data.SelectedIndexChanged+=(s,e)=>b.Text=data.Text;
  data.EnabledChanged+=(s,e)=>b.Enabled=data.Enabled;
  b.Click+=(s,e)=>Open(b,data.Items.Cast<object>().Select(o=>o.ToString()).ToArray(),data.SelectedIndex,i=>data.SelectedIndex=i);
  return b;
 }
 public static void Open(Soft b,string[] values,int chosen,Action<int> callback){
  ShowList(b,b.RectangleToScreen(b.ClientRectangle),b.Text,values,chosen,callback,false);
 }
 public static void ShowList(Control source,Rectangle bounds,string label,string[] values,int chosen,Action<int> callback,bool noFocus){
  if(current!=null)current.Finish();
  if(values.Length==0||!source.Visible)return;
  var menu=new DynamicMenu(source,bounds,label,values,chosen,callback,noFocus);
  current=menu;
  menu.SetOpen(true);
  if(noFocus)menu.Show();else menu.Show(menu.host);
  Application.AddMessageFilter(menu);
 }
 public static void Dismiss(Control source){
  if(current!=null&&(current.trigger==source||current.host==source))current.Finish();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;if(passive)cp.ExStyle|=8;return cp;}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x21){m.Result=(IntPtr)3;return;}base.WndProc(ref m);
 }
 DynamicMenu(Control source,Rectangle bounds,string label,string[] values,int chosen,Action<int> callback,bool noFocus){
  trigger=source;host=source.FindForm();passive=noFocus;anchor=bounds;items=values;caption=label;select=callback;
  recorder=source as Bubble;selected=chosen;index=Math.Max(0,chosen);
  StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
  AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=Theme.Track;ForeColor=PaintKit.Ink;Font=source.Font;
  Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.List;AccessibleName=label;
  using(var g=source.CreateGraphics())z=g.DpiX/96f;
  head=bounds.Height;row=Px(48);pad=Px(10);
  if(source is Soft&&((Soft)source).AvatarRow>=0)portraits=new Bitmap[values.Length];
  itemFont=PaintKit.ButtonTitle(z);
  detailFont=new Font("Segoe UI",13*z,GraphicsUnit.Pixel);
  Font=itemFont;
  screen=Screen.FromRectangle(anchor).WorkingArea;
  MeasureWidth();
  int up=anchor.Top-screen.Top,down=screen.Bottom-anchor.Bottom,need=2*pad+row*items.Length;
  above=(passive&&up>=down)||(up>=need&&anchor.Top>host.Top+host.Height/2)||(down<need&&up>down);
  visibleCount=Math.Max(1,Math.Min(items.Length,Math.Min(8,((above?up:down)-4*pad)/row)));
  first=Math.Max(0,Math.Min(index-visibleCount/2,items.Length-visibleCount));
  rows=Enumerable.Range(0,visibleCount).Select(i=>new Spring(0,260,22)).ToArray();
  leftEdge=new Spring(anchor.Left,400,40);rightEdge=new Spring(anchor.Right,400,40);
  heightSpring=new Spring(head,240,22);
  Bounds=anchor;
  trigger.VisibleChanged+=Abort;trigger.EnabledChanged+=Abort;host.LocationChanged+=Abort;host.Resize+=Abort;
  if(!passive)host.Deactivate+=Abort;host.FormClosed+=OwnerClosed;
  frame.Tick+=(s,e)=>Advance();
 }
 void MeasureWidth(){
  int preferred=items.Take(100).Max(s=>TextRenderer.MeasureText(s,itemFont).Width)+Px(68);
  if(trigger.AccessibleName=="Движок")preferred=Math.Max(preferred,Px(494));
  fullWidth=Math.Min(screen.Width-2*pad,Math.Max(anchor.Width,Math.Max(Px(300),Math.Min(Px(590),preferred))));
  // Interpolate to one fixed endpoint, including when a long menu outgrows its owner.
  int left=Math.Max(screen.Left,host.Left+pad),right=Math.Min(screen.Right,host.Right-pad);
  if(right-left<fullWidth){left=screen.Left;right=screen.Right;}
  fullLeft=Math.Max(left,Math.Min(right-fullWidth,anchor.Left+(anchor.Width-fullWidth)/2));
 }
 public static bool IsOpen(Control source){return current!=null&&current.trigger==source&&current.opening;}
 public static void LiveList(Soft source,string[] values,int chosen,Action<int> callback,int special,Action invoke,string[] notes,int best){
  if(!IsOpen(source))Open(source,values,chosen,callback);
  if(!IsOpen(source))return;
  var m=current;
  m.details=notes;m.recommended=best;
  int previous=m.actionRow;m.actionRow=special;m.action=invoke;m.select=callback;m.selected=chosen;m.caption=source.Text;
  if(m.items.Length==values.Length&&previous==special&&m.items.Select((v,i)=>i==special||v==values[i]).All(v=>v)){
   m.items=values;m.Invalidate();return;
  }
  m.items=values;m.MeasureWidth();
  var bounds=m.anchor;var area=m.screen;
  int space=m.above?bounds.Top-area.Top:area.Bottom-bounds.Bottom;
  m.visibleCount=Math.Max(1,Math.Min(values.Length,Math.Min(8,(space-4*m.pad)/m.row)));
  m.first=Math.Min(m.first,values.Length-m.visibleCount);
  m.index=Math.Max(0,chosen);m.hover=-1;m.hint.SetToolTip(m,null);
  int old=m.rows.Length;
  var springs=m.rows;Array.Resize(ref springs,m.visibleCount);m.rows=springs;
  for(int i=old;i<m.visibleCount;i++)m.rows[i]=new Spring(0,260,22);
  m.SetOpen(true);
 }
 int Px(float n){return Math.Max(1,(int)Math.Round(z*n));}
 void OwnerClosed(object s,FormClosedEventArgs e){Finish();}
 void Abort(object s,EventArgs e){Finish();}
 void SetOpen(bool value){
  if(finished)return;
  opening=value;elapsed=0;
  leftEdge.t=value?fullLeft:anchor.Left;
  rightEdge.t=value?fullLeft+fullWidth:anchor.Right;
  heightSpring.t=value?head+pad+Px(4)+visibleCount*row:head;
  toggle.t=value?1:0;
  watch.Restart();frame.Start();Advance();
 }
 void Advance(){
  if(finished)return;
  double dt=Math.Min(1.0/30,watch.Elapsed.TotalSeconds);watch.Restart();elapsed+=dt;
  leftEdge.Step(dt);rightEdge.Step(dt);heightSpring.Step(dt);toggle.Step(dt);
  bool moving=leftEdge.Moving||rightEdge.Moving||heightSpring.Moving||toggle.Moving;
  for(int i=0;i<rows.Length;i++){
   int order=above?rows.Length-1-i:i;
   double delay=opening?.08+order*.05:(rows.Length-1-order)*.03;
   if(elapsed>=delay||!PaintKit.Motion)rows[i].t=opening?1:0;else moving=true;
   rows[i].Step(dt);moving|=rows[i].Moving;
  }
  int h=Math.Max(head,(int)Math.Round(heightSpring.x));
  int x=(int)Math.Round(leftEdge.x);
  int w=Math.Min(screen.Width,(int)Math.Round(rightEdge.x)-x);
  x=Math.Max(screen.Left,Math.Min(screen.Right-w,x));
  var next=new Rectangle(x,above?anchor.Bottom-h:anchor.Top,w,h);
  if(next!=Bounds||Region==null||toggle.Moving){
   Bounds=next;
   Theme.Shape(this,Math.Max(1,(int)(head*.5-4*z*Math.Max(0,Math.Min(1,toggle.x)))));
  }
  Invalidate();
  if(!opening&&elapsed>.28&&next==anchor&&toggle.x<.002){Finish();return;}
  if(!moving){frame.Stop();if(!opening)Finish();}
 }
 void Finish(){
  if(finished)return;finished=true;
  if(current==this)current=null;
  Dispose();
 }
 protected override void Dispose(bool disposing){
  if(disposing){
   finished=true;if(current==this)current=null;
   Application.RemoveMessageFilter(this);
   if(portraits!=null)foreach(var image in portraits)if(image!=null)image.Dispose();
   frame.Dispose();hint.Dispose();itemFont.Dispose();detailFont.Dispose();
   trigger.VisibleChanged-=Abort;trigger.EnabledChanged-=Abort;host.LocationChanged-=Abort;host.Resize-=Abort;
   host.Deactivate-=Abort;host.FormClosed-=OwnerClosed;
  }
  base.Dispose(disposing);
 }
 void Commit(int value){
  if(!opening||value<0||value>=items.Length)return;
  if(value==actionRow){if(action!=null)action();return;}
  index=selectedIndex=value;hover=-1;
  SetOpen(false);
  select(value);
  // A bilingual selection resizes its button synchronously. Keep the current
  // position and velocity, then land on the newly laid out button.
  if(!finished&&!passive&&!trigger.IsDisposed){
   anchor=trigger.RectangleToScreen(trigger.ClientRectangle);
   leftEdge.t=anchor.Left;rightEdge.t=anchor.Right;
  }
 }
 int selectedIndex=-1;
 int TopRow{get{return above?Height-head-Px(4)-visibleCount*row:head+Px(4);}}
 int RowY(int i){return TopRow+i*row+(int)Math.Round(18*z*(1-rows[i].x));}
 int Hit(int y){
  if(above?y>=Height-head:y<head)return -1;
  for(int i=visibleCount-1;i>=0;i--){
   int top=RowY(i);
   if(rows[i].x>.15&&y>=top&&y<top+row)return first+i;
  }
  return -1;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  int next=Hit(e.Y);if(hover==next)return;hover=next;
  hint.SetToolTip(this,next>=0&&TextRenderer.MeasureText(items[next],itemFont).Width>Width-Px(68)?items[next]:null);
  Invalidate();
 }
 protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  if(above?e.Y>=Height-head:e.Y<head){SetOpen(!opening);return;}
  Commit(Hit(e.Y));
 }
 void ScrollRows(int by){
  first=Math.Max(0,Math.Min(items.Length-visibleCount,first+by));
  hover=-1;Invalidate();
 }
 void MoveIndex(int next){
  index=Math.Max(0,Math.Min(items.Length-1,next));
  first=Math.Max(0,Math.Min(index,Math.Max(first,index-visibleCount+1)));
  hover=-1;AccessibleName=items[index];Invalidate();
 }
 public bool PreFilterMessage(ref Message m){
  if(finished)return false;
  if(m.Msg==0x201||m.Msg==0x204||m.Msg==0x207||m.Msg==0xa1){
   if(opening&&m.HWnd!=Handle&&!Bounds.Contains(Cursor.Position))SetOpen(false);
   return false;
  }
  if(m.Msg==0x20a&&Bounds.Contains(Cursor.Position)){ScrollRows(-Math.Sign((short)(m.WParam.ToInt64()>>16)));return true;}
  if(passive||!opening||m.Msg!=0x100)return false;
  switch((Keys)m.WParam.ToInt32()){
   case Keys.Up:MoveIndex(index-1);break;
   case Keys.Down:MoveIndex(index+1);break;
   case Keys.Home:MoveIndex(0);break;
   case Keys.End:MoveIndex(items.Length-1);break;
   case Keys.Enter:case Keys.Space:Commit(index);break;
   case Keys.Escape:SetOpen(false);break;
   case Keys.Tab:Finish();return false;
   default:return false;
  }
  return true;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int hy=above?Height-head:0;
  var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding;
  int choice=selectedIndex<0?selected:selectedIndex;
  Color accent=Accent(choice);
  string title=selectedIndex>=0&&selected>=0?items[selectedIndex]:caption;
  int inset=Px(16);
  if(portraits!=null){
   Mascot.Portrait(g,choice,22*z,hy+head/2f,head-2*z);
   inset=Px(43);
  }
  if(Width>inset+Px(38))TextRenderer.DrawText(g,title,Font,new Rectangle(inset,hy,Width-inset-Px(38),head),passive?accent:ForeColor,flags);
  Bars(g,(float)(rightEdge.x-Left)-21*z,hy+head/2f,z,toggle.x,accent);
  if(Height<=head||Width<=Px(62))return;
  g.SetClip(new Rectangle(0,above?0:head,Width,Height-head));
  for(int i=0;i<visibleCount;i++){
   int j=first+i;
   float v=(float)Math.Max(0,Math.Min(1,rows[i].x));
   int y=RowY(i);
   bool active=j==choice;
   var tint=Accent(j);
   bool focus=j==(hover>=0?hover:index);
   var bg=PaintKit.Mix(BackColor,active?PaintKit.Mix(BackColor,tint,focus?.23f:.15f):Color.FromArgb(57,60,67),v);
   if(active||focus)PaintKit.Fill(g,bg,pad,y+1,Width-pad*2,row-2,Px(14));
   var fg=PaintKit.Mix(BackColor,j==actionRow?(action==null?Theme.Muted:tint):active||passive?tint:ForeColor,v);
   bool detail=j<details.Length;
   var clipped=flags|TextFormatFlags.PreserveGraphicsClipping;
   int reserve=0;
   if(detail){
    if(j==recommended&&Width>Px(310)){
     const string tag="Рекомендуется";
     int w=TextRenderer.MeasureText(g,tag,detailFont,Size.Empty,TextFormatFlags.NoPadding).Width+Px(36);
     reserve=w+Px(12);
     int h=Px(24);
     var area=new Rectangle(Width-Px(44)-w,y+(row-h)/2,w,h);
     var mint=Color.FromArgb(116,228,193);
     PaintKit.Fill(g,PaintKit.Mix(bg,mint,.14f*v),area.X,area.Y,w,area.Height,area.Height/2f);
     TextRenderer.DrawText(g,tag,detailFont,area,PaintKit.Mix(bg,mint,v),clipped|TextFormatFlags.HorizontalCenter);
    }
   }
   int labelX=Px(18);
   if(portraits!=null){
    if(v<=0)continue;
    if(portraits[j]==null){
     portraits[j]=new Bitmap(row,row);
     using(var canvas=Graphics.FromImage(portraits[j]))Mascot.Portrait(canvas,j,row/2f,row/2f,row-2*z);
    }
    int size=(int)Math.Round(row*v);
    if(size>0)g.DrawImage(portraits[j],pad+(row-size)/2,y+(row-size)/2,size,size);
    labelX=Px(64);
   }
   int room=Width-labelX-Px(44)-reserve;
   if(room>0){
    TextRenderer.DrawText(g,items[j],itemFont,new Rectangle(labelX,y+(detail?Px(3):0),room,detail?Px(22):row),fg,clipped);
    if(detail)TextRenderer.DrawText(g,details[j],detailFont,new Rectangle(Px(18),y+Px(24),room,Px(19)),PaintKit.Mix(BackColor,Color.FromArgb(188,195,207),v),clipped);
   }
   if(active)using(var pen=new Pen(fg,2*z){StartCap=LineCap.Round,EndCap=LineCap.Round}){
    float x=Width-Px(29),cy=y+row/2f;
    g.DrawLines(pen,new[]{new PointF(x-5*z,cy),new PointF(x-1*z,cy+4*z),new PointF(x+6*z,cy-4*z)});
   }
  }
  if(visibleCount<items.Length){
   float unit=(float)(visibleCount*row)/items.Length;
   PaintKit.Fill(g,Theme.Muted,Width-Px(6),TopRow+unit*first,Px(3),unit*visibleCount,Px(2));
  }
 }
}


using System;
using System.Drawing;
using System.Windows.Forms;

partial class App {
 readonly Button hot=new Soft();
 bool assigning;
 int hotId=1, mods;
 const int NoRepeat=0x4000;

 static bool Allowed(Keys k){
  int value=(int)k;
  return Enum.IsDefined(typeof(Keys),k) && value>=8 && value<=254 && k!=Keys.Escape && k!=Keys.LWin && k!=Keys.RWin &&
   k!=Keys.ControlKey && k!=Keys.Menu && k!=Keys.ShiftKey &&
   (value<160 || value>165) && k!=Keys.Packet && k!=Keys.ProcessKey;
 }
 static string Title(int code,int mask){
  if(code==LeftAlt && mask==WithShift)return "Левый Alt + Shift";
  var k=(Keys)code;
  string label=k.ToString();
  if(code>=48 && code<=57)label=((char)code).ToString();
  if(k==Keys.Oemtilde)label="Ё / ~";
  if(k==Keys.Space)label="Пробел";
  if(k==Keys.Return)label="Enter";
  if(k==Keys.Back)label="Backspace";
  if(k==Keys.Capital)label="Caps Lock";
  return ((mask&2)!=0?"Ctrl+":"")+((mask&1)!=0?"Alt+":"")+((mask&4)!=0?"Shift+":"")+label;
 }
 void SetupKey(string[] settings){
  remote=settings.Length>1 && settings[1]=="DualSuperButton";
  Keys saved;
  if(settings.Length<2 || !Enum.TryParse(settings[1],out saved) || !Allowed(saved))saved=Keys.F8;
  key=(int)saved;
  if(settings.Length>5)int.TryParse(settings[5],out mods);
  mods&=7;if(settings.Length>1 && settings[1]=="LMenu" && mods==WithShift)key=LeftAlt;
  hot.FlatStyle=FlatStyle.Flat;hot.FlatAppearance.BorderSize=0;
  hot.Cursor=Cursors.Hand;hot.AccessibleName="Назначить клавишу";
  hot.AutoEllipsis=true;hot.Enabled=false;
  DrawKey();
  hot.Click+=(s,e)=>{
   if(assigning){EndAssignment();return;}
   if(busy || mic!=null)return;
   hot.Focus();dual.Listen(Handle,true);altShiftPending=false;assigning=true;DrawKey();
   status.Text="Нажмите клавишу или 8BitDo";
   tip.Text="Можно добавить Ctrl, Alt или Shift. Esc отменяет выбор.\r\nКлавиша будет действовать во всех приложениях.";
  };
  hot.Leave+=(s,e)=>EndAssignment();
  Deactivate+=(s,e)=>EndAssignment();
 }
 void DrawKey(){
  hot.Text=assigning?"Жду нажатия…":remote?RemoteName:Title(key,mods);
  hot.BackColor=assigning?teal:Color.FromArgb(220,237,233);
  hot.ForeColor=assigning?Color.White:teal;
 }
 void Bind(){
  registered=remote?dual.Listen(Handle,true):IsAltShift || Input.RegisterHotKey(Handle,hotId,NoRepeat|mods,key);
  hot.Enabled=true;ShowKey();
 }
 void ShowKey(){
  DrawKey();
  if(registered)ShowMode();else status.Text="Клавиша занята. Выберите другую";
  tip.Text="";
  tray.Text="LazyPapy · "+(registered?hot.Text:"клавиша занята");
 }
 void EndAssignment(){
  if(!assigning)return;
  dual.Listen(Handle,remote);assigning=false;altShiftPending=false;waitForRelease=true;ShowKey();
 }
 void Assign(Keys data){
  var k=data&Keys.KeyCode;
  if(k==Keys.Escape){EndAssignment();return;}
  if(!Allowed(k))return;
  int mask=((data&Keys.Alt)!=0?1:0)|((data&Keys.Control)!=0?2:0)|((data&Keys.Shift)!=0?4:0);
  if(registered && !remote && key==(int)k && mods==mask){EndAssignment();return;}
  // Reserve the new binding first. A conflict must leave the working key intact.
  int next=hotId==1?3:1;
  if(!Input.RegisterHotKey(Handle,next,NoRepeat|mask,(int)k)){
   status.Text="Клавиша недоступна";
   tip.Text="Нажмите другую клавишу или Esc для отмены.";
   return;
  }
  if(registered && !remote && !IsAltShift)Input.UnregisterHotKey(Handle,hotId);
  remote=false;hotId=next;registered=true;key=(int)k;mods=mask;
  EndAssignment();Save();
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys data){
  if(assigning){Assign(data);return true;}
  return base.ProcessCmdKey(ref msg,data);
 }
}

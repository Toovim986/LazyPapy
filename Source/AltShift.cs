using System.Windows.Forms;

partial class App : IMessageFilter {
 const int LeftAlt=(int)Keys.LMenu;
 const int WithShift=4;
 bool altShiftPending, chordDown, waitForRelease;
 bool IsAltShift {get{return key==LeftAlt && mods==WithShift;}}
 static bool Down(Keys k){return Input.GetAsyncKeyState((int)k)<0;}
 bool TriggerHeld(){return IsAltShift ? Down(Keys.LMenu)&&Down(Keys.ShiftKey) : Input.GetAsyncKeyState(key)<0;}

 // Only observe the two modifiers while assigning or when this binding is selected.
 void PollChord(){
  if(!assigning && !IsAltShift)return;
  UpdateChord(Down(Keys.LMenu),Down(Keys.ShiftKey),Down(Keys.ControlKey)||Down(Keys.RMenu));
 }
 void UpdateChord(bool leftAlt,bool shift,bool extra){
  bool both=leftAlt && shift;
  if(assigning){
   if(both && !extra){
    altShiftPending=true;
    hot.Text="Левый Alt + Shift";
    tip.Text="Отпустите клавиши для сохранения или нажмите ещё одну клавишу для сочетания.";
   }else if(!both && altShiftPending){
    SelectAltShift();
   }
   return;
  }
  if(!IsAltShift)return;
  if(!leftAlt && !shift){chordDown=false;waitForRelease=false;return;}
  if(!both || chordDown || waitForRelease)return;
  chordDown=true;
  if(extra)return;
  Trigger();
 }
 void SelectAltShift(){
  if(registered && !IsAltShift)Input.UnregisterHotKey(Handle,hotId);
  remote=false;key=LeftAlt;mods=WithShift;registered=true;
  chordDown=false;waitForRelease=true;
  EndAssignment();Save();
 }
 // Catch short modifier taps before WinForms processes menu shortcuts.
 public bool PreFilterMessage(ref Message msg){
  if(!assigning || !ContainsFocus)return false;
  int m=msg.Msg;
  if(m!=0x100 && m!=0x104 && m!=0x101 && m!=0x105)return false;
  Keys k=(Keys)msg.WParam.ToInt32();
  bool up=m==0x101 || m==0x105;
  if(k==Keys.Menu || k==Keys.ShiftKey || k==Keys.ControlKey){
   bool alt=k==Keys.Menu?!up && (msg.LParam.ToInt64()&0x1000000)==0:Input.GetKeyState(LeftAlt)<0;
   bool shift=k==Keys.ShiftKey?!up:Input.GetKeyState((int)Keys.ShiftKey)<0;
   UpdateChord(alt,shift,Input.GetKeyState((int)Keys.ControlKey)<0 || Input.GetKeyState((int)Keys.RMenu)<0);
   return true;
  }
  if(!Allowed(k) && k!=Keys.Escape)return true;
  if(!up){altShiftPending=false;Assign(k|Control.ModifierKeys);}
  return true;
 }
 void Trigger(bool shortcut=true){
  if(configuring||exitRequested)return;
  if(opening){abortOpen=true;return;}
  if(busy)return;
  if(mic!=null)Stop();else BeginCapture(shortcut);
 }
}



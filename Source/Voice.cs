using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using P=System.IntPtr;

class Voice : IDisposable {
 const string dll="tinyasr.dll";
 [DllImport(dll)] static extern P tinyasr_load(byte[] a,long n,byte[] v,long m,StringBuilder e,long l);
 [DllImport(dll)] static extern int tinyasr_set_para(P m,byte[] a,long n,StringBuilder e,long l);
 [DllImport(dll)] static extern void tinyasr_set_threads(P m,int n);
 [DllImport(dll)] static extern P tinyasr_session_new(P m,string languages,string first,P clock,int beam,int low);
 [DllImport(dll)] static extern P tinyasr_session_push(P s,float[] a,long n);
 [DllImport(dll)] static extern P tinyasr_session_finish(P s);
 [DllImport(dll)] static extern void tinyasr_session_free(P s);
 [DllImport(dll)] static extern void tinyasr_free(P m);
 P model,session;
 string committed="",draft="";
 JavaScriptSerializer json=new JavaScriptSerializer();
 public Voice(){
  var a=File.ReadAllBytes("en-ru-uk.tzf"); var v=File.ReadAllBytes("vad.onnx"); var p=File.ReadAllBytes("tinypar.tpar");
  var e=new StringBuilder(512);
  model=tinyasr_load(a,a.Length,v,v.Length,e,512);
  if(model==P.Zero || tinyasr_set_para(model,p,p.Length,e,512)==0)throw new Exception(e.ToString());
  tinyasr_set_threads(model,4);
 }
 public static readonly string[] Languages={"ru","ru,en","en"};
 public void Start(string langs){
  if(Array.IndexOf(Languages,langs)<0)langs=Languages[0];
  committed=draft="";kept.Clear();audio.Clear();offset=0;
  session=tinyasr_session_new(model,langs,langs.Split(',')[0],P.Zero,4,0);
  if(session==P.Zero) throw new Exception("Ошибка создания сеанса");
 }
 public class Word {public string text{get;set;} public double start{get;set;} public double end{get;set;} public bool join{get;set;}}
 public class Event {public string type{get;set;} public Word[] words{get;set;} public Word[] open{get;set;} public Word[] tail{get;set;}}
 readonly List<Word> kept=new List<Word>();
 readonly List<float> audio=new List<float>();
 int offset;
 double Pitch(int at){
  int i=at-offset;
  if(i<600 || i>audio.Count)return 0;
  double best=.58;int lag=0;
  for(int l=48;l<=210;l+=2){
   double ab=0,aa=0,bb=0;
   for(int j=i-380;j<i;j+=2){
    float a=audio[j],b=audio[j-l];ab+=a*b;aa+=a*a;bb+=b*b;
   }
   if(aa<.00005 || bb<.00005)continue;
   double v=ab/Math.Sqrt(aa*bb);if(v>best){best=v;lag=l;}
  }
  return lag==0?0:16000.0/lag;
 }
 bool Rising(double end){
  int pos=(int)(end*16000);double early=Pitch(pos-3600),late=Pitch(pos-500);
  return early>0 && late>early*1.22 && late<early*1.85;
 }
 string Words(Word[] a,bool cues=false){
  if(a==null)return "";
  var b=new StringBuilder();
  for(int i=0;i<a.Length;i++){
   Word w=a[i];b.Append(w.text);
   bool gap=i+1<a.Length && a[i+1].start-w.end>=.58;
   if(cues && gap)b.Append('\ue000');
   if(cues && (gap||i==a.Length-1||w.text.EndsWith(".")) && Rising(w.end))b.Append('\ue001');
   if(i+1<a.Length && !a[i+1].join)b.Append(' ');
  }
  return b.ToString();
 }
 unsafe string Read(P ptr){
  if(ptr==P.Zero)return committed;
  byte* b=(byte*)ptr;int n=0;while(b[n]!=0)n++;
  foreach(var e in json.Deserialize<Event[]>(Encoding.UTF8.GetString(b,n))){
   if(e.type=="partial")draft=(Words(e.open)+" "+Words(e.tail)).Trim();
   if(e.type=="commit" || e.type=="replace"){
    if(e.type=="replace")kept.Clear();if(e.words!=null)kept.AddRange(e.words);
    committed=((e.type=="commit"?committed:"")+" "+Words(e.words)).Trim(); draft="";
   }
  }
  return (committed+" "+draft).Trim();
 }
 public string Push(float[] a){audio.AddRange(a);if(audio.Count>16000*610){audio.RemoveRange(0,160000);offset+=160000;}return Read(tinyasr_session_push(session,a,a.Length));}
 public string Finish(){Read(tinyasr_session_finish(session));return Words(kept.ToArray(),true).Trim();}
 public void Reset(){audio.Clear();kept.Clear();committed=draft="";if(session!=P.Zero)tinyasr_session_free(session);session=P.Zero;}
 public void Dispose(){Reset();tinyasr_free(model);}
}



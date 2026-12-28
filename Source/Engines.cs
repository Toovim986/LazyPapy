using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

partial class App{
 const string FileName="engine.json";
 static readonly string[] sourcesAI={"Без ИИ","Ollama","LM Studio","GGUF","Облачный API","Локальный API"};
 class EngineConfig{
  public int Kind{get;set;}
  public string Model{get;set;}
  public string Address{get;set;}
  public string Token{get;set;}
  public string Name{get;set;}
  public string State{get;set;}
  public string Stamp{get;set;}
  public long Bytes{get;set;}
  public bool Candidate{get;set;}
  public bool Approved{get;set;}
  public EngineConfig(){Model=Address=Token=Name=State=Stamp="";}
  public string Key(){return Kind.ToString()+"\n"+Address+"\n"+Model;}
  public string Title(){
   if(Kind==0)return "Без ИИ";
   return !String.IsNullOrEmpty(Name)?Name:Kind==3?Path.GetFileNameWithoutExtension(Model):String.IsNullOrEmpty(Model)?sourcesAI[Kind]:Model;
  }
  public string Caption(){
   return Kind==0?"Без ИИ":Title()+"  ·  "+sourcesAI[Kind]+(Bytes>0?"  ·  "+(Bytes/1e9).ToString("0.#")+" ГБ":"");
  }
  public EngineConfig Copy(){return (EngineConfig)MemberwiseClone();}
  public EngineConfig Persist(){
   var c=Copy();c.Token=Secret(Token,true);c.State="";c.Candidate=false;return c;
  }
 }
 class SettingsAI{
  public EngineConfig Default{get;set;}
  public EngineConfig[] Tasks{get;set;}
  public List<EngineConfig> Connections{get;set;}
  public List<string> Folders{get;set;}
  public SettingsAI(){Tasks=new EngineConfig[3];Connections=new List<EngineConfig>();Folders=new List<string>();}
  public IEnumerable<EngineConfig> All(){return new[]{Default}.Concat(Tasks).Concat(Connections).Where(v=>v!=null);}
 }
 class Inventory{
  public string Cpu{get;set;}
  public int Threads{get;set;}
  public string Gpu{get;set;}
  public long Ram{get;set;}
  public long Free{get;set;}
  public long Vram{get;set;}
  public List<EngineConfig> Models{get;set;}
  public string[] Notices{get;set;}
  public Inventory(){Models=new List<EngineConfig>();Notices=new string[0];}
 }
 SettingsAI aiSettings=new SettingsAI();
 Inventory catalog=new Inventory();
 EngineConfig engine{get{return aiSettings.Default;}}
 Label badge;
 Button engines;
 bool configuring,firstLaunch;
 int generation;
 readonly ToolTip aiTip=new ToolTip{AutoPopDelay=10000};
 readonly Dictionary<string,double> timings=new Dictionary<string,double>();
 readonly HashSet<string> failures=new HashSet<string>();
 static string Secret(string s,bool save){
  if(String.IsNullOrEmpty(s))return "";
  return save?Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s),null,DataProtectionScope.CurrentUser)):Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s),null,DataProtectionScope.CurrentUser));
 }
 static string DefaultModel(){return Path.GetFullPath(@"packs\ai\model.gguf");}
 void ReadEngine(){
  firstLaunch=!File.Exists(FileName);
  aiSettings.Default=new EngineConfig();
  if(firstLaunch)return;
  try{
   var json=new JavaScriptSerializer();string raw=File.ReadAllText(FileName);
   var settings=json.Deserialize<SettingsAI>(raw);
   if(settings.Default==null){
    var legacy=json.Deserialize<EngineConfig>(raw);
    legacy.Approved=legacy.Kind==4;
    settings.Default=legacy;
   }
   if(settings.Tasks.Length!=3||settings.Connections==null||settings.Folders==null)throw new FormatException();
   foreach(var c in settings.All()){
    if(c.Kind<0||c.Kind>=sourcesAI.Length||(c.Kind==4&&!c.Approved))throw new FormatException();
    c.Token=Secret(c.Token,false);
    if(c.Kind==3&&String.IsNullOrEmpty(c.Model))c.Model=DefaultModel();
    if(c.Kind==3)c.Name="";
   }
   aiSettings=settings;
  }catch{catalog.Notices=new[]{"Не удалось прочитать настройки. Выберите модель заново."};}
 }
 void Store(SettingsAI next){
  var disk=new SettingsAI{Default=next.Default.Persist(),Tasks=next.Tasks.Select(v=>v==null?null:v.Persist()).ToArray(),
    Connections=next.Connections.Select(v=>v.Persist()).ToList(),Folders=next.Folders};
  var tmp=FileName+".tmp";
  File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(disk));
  if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
  aiSettings=next;firstLaunch=false;generation++;
  SetEngine();Save();
 }
 readonly EngineConfig noModel=new EngineConfig();
 List<EngineConfig> available=new List<EngineConfig>();
 bool indexed,indexing,showSelector;
 DateTime nextIndex=DateTime.MinValue;
 Action layoutSelector;
 bool Present(EngineConfig c){
  if(c==null||c.Kind==0)return false;
  if(c.Kind==4)return c.Approved;
  if(c.Kind==3&&!File.Exists(c.Model))return false;
  // Authenticated local endpoints may reject anonymous inventory requests.
  return !indexed||available.Any(v=>v.Key()==c.Key())||
   (c.Kind!=3&&!String.IsNullOrEmpty(c.Token));
 }
 EngineConfig ForMode(int m){
  if(!Present(engine))return noModel;
  var task=m>=2&&m<=4?aiSettings.Tasks[m-2]:null;
  return task==null?engine:Present(task)?task:noModel;
 }
 void RefreshBadge(int m=-1){
  if(m<0)m=style.SelectedIndex;
  var c=ForMode(m);
  bool cloud=c.Kind==4;
  bool local=c.Kind==0||c.Kind==3;
  badge.Visible=!local;
  badge.Text=local?"":cloud?"●  Облако":"●  Сервер";
  badge.ForeColor=cloud?Color.Salmon:teal;
  engines.Text=c.Kind==3&&c.Title()=="model"?"GGUF":c.Title();
  aiTip.SetToolTip(engines,c.Kind==0?"Выбрать локальную модель":c.Caption()+"\nВыбрать модель");
 }
 void SetEngine(){
  int n=style.SelectedIndex;
  int count=Present(engine)?styles.Length:2;
  showSelector=true;
  engines.Visible=showSelector;
  if(layoutSelector!=null)layoutSelector();
  if(style.Items.Count!=count){
   style.Items.Clear();style.Items.AddRange(styles.Take(count).ToArray());
   style.SelectedIndex=n>=0&&n<count?n:1;
  }
  RefreshBadge();bubble.limit=style.Items.Count;
 }
 object Params(EngineConfig cfg){
  if(cfg.Kind==0)throw new Exception("Модель недоступна");
  if(cfg.Kind==4&&!cfg.Approved)throw new Exception("Требуется согласие на облачную обработку.");
  return new{kind=cfg.Kind,model=cfg.Model,address=cfg.Address,token=cfg.Token};
 }
 static Inventory Scan(SettingsAI settings,IProgress<EngineConfig> progress=null,bool refresh=false){
  var json=new JavaScriptSerializer();
  var data=json.Serialize(new{IndexDisks=true,Refresh=refresh,Stream=progress!=null,settings.Folders,Endpoints=settings.All().Where(c=>c.Kind==1||c.Kind==2||c.Kind==5).Select(c=>new{c.Kind,c.Address})});
  var psi=new ProcessStartInfo(Path.GetFullPath(@"runtime\python.exe"),"-B discover.py"){
   UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
   WorkingDirectory=Directory.GetCurrentDirectory()
  };
  using(var p=Process.Start(psi)){
   var read=Task.Run(()=>{
    string line,final=null;
    var parser=new JavaScriptSerializer();
    while((line=p.StandardOutput.ReadLine())!=null){
     if(line.StartsWith("+")){if(progress!=null)progress.Report(parser.Deserialize<EngineConfig>(line.Substring(1)));}
     else final=line;
    }
    return final;
   });
   var bytes=Encoding.UTF8.GetBytes(data+"\n");p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.Close();
   if(!p.WaitForExit(180000)){p.Kill();throw new TimeoutException();}
   if(p.ExitCode!=0)throw new IOException();
   return json.Deserialize<Inventory>(read.Result);
  }
 }
 async Task Discover(SettingsAI settings){
  int stamp=++generation;
  Inventory result;
  try{result=await Task.Run(()=>Scan(settings));}
  catch{result=new Inventory{Notices=new[]{"Поиск не завершён. Повторите обновление."}};}
  if(IsDisposed||stamp!=generation)return;
  catalog=result;
  foreach(var v in aiSettings.All()){
   var actual=catalog.Models.FirstOrDefault(c=>c.Key()==v.Key());
   if(actual!=null){v.Name=actual.Name;v.Bytes=actual.Bytes;v.Stamp=actual.Stamp;}else if(v.Kind==3)v.Name="GGUF · недоступна";
  }
  RefreshBadge();
 }
 void ApplyIndex(Inventory result){
  catalog=result;indexed=true;
  available=Merge(aiSettings).Where(c=>c.Candidate&&c.Kind!=4&&c.Kind!=0&&
   (c.Kind!=3||File.Exists(c.Model))).GroupBy(c=>c.Key()).Select(g=>g.First()).ToList();
  foreach(var c in aiSettings.All()){
   var actual=available.FirstOrDefault(v=>v.Key()==c.Key());
   if(actual!=null){c.Name=actual.Name;c.Bytes=actual.Bytes;c.Stamp=actual.Stamp;}
  }
  SetEngine();
 }
 async void DiscoverAtStartup(bool refresh=false){
  if(downloading||indexing||configuring||busy||opening||mic!=null||exitRequested||DateTime.UtcNow<nextIndex)return;
  indexing=true;scanError=false;searchTime.Restart();int stamp=generation;var snapshot=aiSettings;
  var progress=new Progress<EngineConfig>(c=>{
   if(!indexing||stamp!=generation||IsDisposed||exitRequested||!c.Candidate||c.Kind==4)return;
   if(available.Any(v=>v.Key()==c.Key()))return;
   var saved=aiSettings.All().FirstOrDefault(v=>v.Key()==c.Key());
   if(saved!=null)c.Token=saved.Token;
   available.Add(c);
  });
  nextIndex=DateTime.UtcNow.AddMinutes(2);
  try{
   var result=await Task.Run(()=>Scan(snapshot,progress,refresh));
   if(IsDisposed||exitRequested||stamp!=generation)return;
   if(configuring||busy||opening||mic!=null){nextIndex=DateTime.UtcNow.AddSeconds(5);return;}
   ApplyIndex(result);
  }catch{scanError=true;nextIndex=DateTime.UtcNow.AddSeconds(30);}
  finally{if(!indexed&&!scanError)nextIndex=DateTime.MinValue;indexing=false;searchTime.Stop();if(!IsDisposed&&DynamicMenu.IsOpen(engines))RenderModels();}
 }
 string Fingerprint(EngineConfig c){return c.Key()+"\n"+c.Stamp;}
 string StateOf(EngineConfig c){
  if(c.State=="Файл не найден"||c.State.StartsWith("Запустите"))return c.State;
  if(c.Kind==0)return "Диктовка и пунктуация на компьютере";
  double seconds;
  if(failures.Contains(Fingerprint(c)))return "Недоступна · проверьте подключение";
  if(timings.TryGetValue(Fingerprint(c),out seconds))return "Проверена · "+seconds.ToString("0.00")+" с";
  if(c.Kind==4)return "Облако · возможна оплата";
  return String.IsNullOrEmpty(c.State)?"Нет подтверждения · проверьте модель":c.State;
 }
 // Estimate for short dictation requests. DXGI reports total dedicated VRAM,
 // not current free VRAM. Leave headroom for the desktop, context and runtime.
 const double GiB=1073741824d;
 enum Fit { Unknown, Low, Cpu, Gpu, Loaded, Tested, Failed }
 Fit Estimate(EngineConfig c){
  if(c.Kind==0||c.Kind==4||!c.Candidate)return Fit.Unknown;
  if(failures.Contains(Fingerprint(c)))return Fit.Failed;
  if(timings.ContainsKey(Fingerprint(c)))return Fit.Tested;
  if(c.State=="Загружена")return Fit.Loaded;
  if(c.Bytes<=0||catalog.Ram<=0||catalog.Free<=0)return Fit.Unknown;
  double required=c.Bytes+Math.Max(GiB,c.Bytes*.2);
  if(required<=catalog.Vram*.8&&catalog.Free>=GiB)return Fit.Gpu;
  if(required<=catalog.Free*.8)return Fit.Cpu;
  return Fit.Low;
 }
 double Score(EngineConfig c){
  Fit fit=Estimate(c);
  if(fit==Fit.Tested)return 1000-Math.Min(850,timings[Fingerprint(c)]);
  if(fit==Fit.Loaded)return 120;
  if(fit!=Fit.Gpu&&fit!=Fit.Cpu)return -1;
  double target=catalog.Threads>=12?3:1.5;
  return (fit==Fit.Gpu?90:60)-Math.Min(45,Math.Abs(c.Bytes/GiB-target));
 }
 EngineConfig Recommend(IEnumerable<EngineConfig> list){
  return list.Select(c=>new{model=c,score=Score(c)}).Where(v=>v.score>=0)
   .OrderByDescending(v=>v.score).ThenBy(v=>v.model.Key(),StringComparer.Ordinal)
   .Select(v=>v.model).FirstOrDefault();
 }
 string ModelDetail(EngineConfig c){
  string label=sourcesAI[c.Kind];
  if(c.Bytes>0)label+=" · "+(c.Bytes/1e9).ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ГБ";
  if(c.Kind==4)return label;
  if(indexing||scanError)return label;
  switch(Estimate(c)){
   case Fit.Tested:return label+" · Проверка за "+timings[Fingerprint(c)].ToString("0.00")+" с";
   case Fit.Loaded:return label+" · Уже загружена";
   case Fit.Failed:return label+" · Проверка не пройдена";
   case Fit.Gpu:return label+" · По оценке хватит видеопамяти";
   case Fit.Cpu:return label+" · По оценке хватит ОЗУ";
   case Fit.Low:return label+" · Памяти может не хватить";
   default:return label+" · Недостаточно данных";
  }
 }
 async void ReleaseLocal(){
  try{await processor.Request(new{unload=true});}catch(ObjectDisposedException){}catch(IOException){}catch(Exception ex){if(!IsDisposed)tip.Text=ex.Message;}
 }
 async Task CheckModel(EngineConfig model){
  var sw=Stopwatch.StartNew();var key=Fingerprint(model);
  try{
   string answer=await processor.Request(new{check=true,provider=Params(model)});
   if(String.IsNullOrWhiteSpace(answer))throw new Exception("Ответ пуст.");
   failures.Remove(key);timings[key]=sw.Elapsed.TotalSeconds;
  }catch{failures.Add(key);timings.Remove(key);throw;}
 }
 static Label Note(Form f,string text,int x,int y,int w,int h){
  var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,ForeColor=Theme.Muted};
  f.Controls.Add(l);return l;
 }
 static Soft Act(Form f,string text,int x,int y,int w,bool primary=false){
  var b=new Soft{Text=text,Bounds=new Rectangle(x,y,w,36),primary=primary};f.Controls.Add(b);return b;
 }
 Form ModelWindow(string title,int w,int h){
  var f=new Form{Text="LazyPapy   ·   "+title,Font=Font,Icon=Icon,BackColor=BackColor,ForeColor=ink,ClientSize=new Size(w,h),
    StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,AutoScroll=true};
  f.Load+=(s,e)=>{var r=Screen.FromControl(this).WorkingArea;
   f.Size=new Size(Math.Min(f.Width+(f.Height>r.Height?22:0),r.Width),Math.Min(f.Height,r.Height));};
  return f;
 }
 readonly Timer modelUpdates=new Timer{Interval=240};
 readonly Stopwatch searchTime=new Stopwatch();
 bool scanError;
 void ChooseEngine(){
  if(mic!=null||busy||configuring)return;
  DiscoverAtStartup();RenderModels();modelUpdates.Start();
 }
 void RefreshModelIndex(){
  nextIndex=DateTime.MinValue;
  DiscoverAtStartup(true);
  RenderModels();
 }
 void RenderModels(){
  var rows=available.Where(c=>c.Kind!=3||File.Exists(c.Model)).ToList();
  var active=ForMode(style.SelectedIndex);
  if(active.Kind!=0&&!rows.Any(c=>c.Key()==active.Key()))rows.Add(active);
  var titles=rows.Select(v=>v.Title()).ToList();
  var details=rows.Select(ModelDetail).ToList();
  var best=indexed&&!indexing&&!scanError?Recommend(rows):null;
  int special=titles.Count;
  Action invoke=null;
  if(downloading){
   titles.Add(pauseDownload?"Приостанавливаю загрузку…":downloadLabel);
   if(canPause&&!pauseDownload)invoke=()=>{pauseDownload=true;};
  }else if(indexing){
   var dots=new string('.',PaintKit.Motion?1+(int)(searchTime.ElapsedMilliseconds/340%3):3);
   titles.Add("Поиск локальных моделей"+dots+"    "+searchTime.Elapsed.ToString(@"mm\:ss"));
  }else if(scanError||!indexed){
   titles.Add("Повторить поиск локальных моделей");
   invoke=RefreshModelIndex;
  }else if(rows.Count==0){
   titles.Add(OfferLabel());
   var qwen=Estimate(new EngineConfig{Kind=3,Model=QwenFile,Bytes=QwenSize,Candidate=true});
   if(qwen==Fit.Low)details.Add("Памяти для запуска может не хватить");
   invoke=DownloadQwen;
  }else{
   titles.Add("Обновить список моделей");
   invoke=RefreshModelIndex;
  }
  int refreshRow=-2;
  if(!downloading&&!indexing&&!scanError&&indexed&&rows.Count==0){
   refreshRow=titles.Count;
   titles.Add("Обновить список моделей");
  }
  titles.Add("Без ИИ");
  DynamicMenu.LiveList((Soft)engines,titles.ToArray(),active.Kind==0?titles.Count-1:rows.FindIndex(c=>c.Key()==active.Key()),
   i=>{if(i==refreshRow)RefreshModelIndex();else if(i<rows.Count)SelectModel(rows[i]);else{if(downloading)activateDownload=false;SelectModel(new EngineConfig());}},special,invoke,details.ToArray(),best==null?-1:rows.IndexOf(best));
 }
 void SelectModel(EngineConfig choice){
  if(configuring||busy||opening||mic!=null)return;
  if(choice.Kind!=0&&!Present(choice)){nextIndex=DateTime.MinValue;DiscoverAtStartup();return;}
  var next=new SettingsAI{Default=choice.Copy(),Folders=aiSettings.Folders,
   Connections=new List<EngineConfig>(aiSettings.Connections),Tasks=(EngineConfig[])aiSettings.Tasks.Clone()};
  // Change an explicit mode override in place. Keep credentials when disabling AI.
  int task=style.SelectedIndex-2;
  if(choice.Kind!=0&&task>=0&&task<3&&next.Tasks[task]!=null){
   next.Default=engine.Copy();next.Tasks[task]=choice.Copy();
  }
  foreach(var old in aiSettings.All().Where(c=>c.Kind!=0&&c.Kind!=3))
   if(!next.Connections.Any(c=>c.Key()==old.Key()))next.Connections.Add(old.Copy());
  if(choice.Kind==0)next.Tasks=new EngineConfig[3];
  try{Store(next);if(choice.Kind!=3)ReleaseLocal();}
  catch{status.Text="Не удалось сохранить выбор модели";}
 }
 List<EngineConfig> Merge(SettingsAI settings){
  var rows=catalog.Models.Select(m=>m.Copy()).ToList();
  foreach(var v in settings.All().Where(c=>c.Kind!=0)){
   var c=rows.FirstOrDefault(x=>x.Key()==v.Key());
   if(c==null){
    c=v.Copy();c.Candidate=false;c.State=c.Kind==3?"Файл не найден":"Проверьте соединение";rows.Add(c);
   }
   if(!string.IsNullOrEmpty(v.Token))c.Token=v.Token;
   if(v.Approved)c.Approved=true;
  }
  return rows;
 }
 void Manage(EngineConfig initial){
  if(configuring||mic!=null||busy)return;
  configuring=true;
  try{using(var f=ModelWindow("Модели и задачи",660,620)){
   var draft=new SettingsAI{Default=aiSettings.Default.Copy(),Tasks=aiSettings.Tasks.Select(c=>c==null?null:c.Copy()).ToArray(),
    Folders=new List<string>(aiSettings.Folders),Connections=aiSettings.Connections.Select(c=>c.Copy()).ToList()};
   var rows=Merge(draft);
   var title=Note(f,"Модели и задачи",24,12,395,38);title.Font=new Font("Segoe UI",16,FontStyle.Bold);title.ForeColor=ink;
   var refresh=Act(f,"Обновить список",454,16,182);
   var hardware=Note(f,"",25,55,610,44);
   Note(f,"Основная модель",25,105,260,24);
   var main=Act(f,"",24,132,452);main.arrow=true;main.AccessibleName="Основная модель";
   var check=Act(f,"Проверить",488,132,148);
   var state=Note(f,"",26,171,608,43);state.ForeColor=teal;
   var suggest=Act(f,"",24,217,612);
   var folder=Act(f,"Добавить папку",24,261,154);
   var connect=Act(f,"Подключить API",186,261,156);
   var remove=Act(f,"Убрать источник",350,261,166);
   var install=Act(f,"Ollama ↗",524,261,112);
   var tasks=new Soft[3];
   for(int i=0;i<3;i++){
    int j=i;
    Note(f,styles[j+2],25,318+46*j,130,36);
    tasks[j]=Act(f,"",158,318+46*j,478);tasks[j].arrow=true;tasks[j].AccessibleName="Модель · "+styles[j+2];
   }
   var note=Note(f,"",25,458,608,48);
   var agreement=new CheckBox{Bounds=new Rectangle(25,510,610,43),Text="Разрешаю передачу текста выбранным сервисам. Сервер может использовать облако."};
   f.Controls.Add(agreement);
   var off=Act(f,"Без ИИ",24,568,112);
   var unload=Act(f,"Выгрузить GGUF",144,568,174);
   var cancel=Act(f,"Отмена",352,568,124);
   var save=Act(f,"Сохранить",488,568,148,true);
   cancel.DialogResult=DialogResult.Cancel;f.CancelButton=cancel;
   bool pending=false;
   EngineConfig best=null;
   Func<EngineConfig,EngineConfig> lookup=v=>v==null?null:rows.FirstOrDefault(c=>c.Key()==v.Key())??v;
   draft.Default=lookup(initial);
   Func<string,string> shortCpu=s=>(s??"CPU").Replace("(R)","").Replace("(TM)","");
   Action render=()=>{
    var v=draft.Default;
    hardware.Text=shortCpu(catalog.Cpu)+" · "+catalog.Threads+" потоков · "+(catalog.Ram/1073741824d).ToString("0")+" ГБ ОЗУ · свободно "+(catalog.Free/1073741824d).ToString("0")+" ГБ\n"+
     (String.IsNullOrEmpty(catalog.Gpu)?"Видеопамять не определена":catalog.Gpu+" · "+(catalog.Vram/1073741824d).ToString("0.#")+" ГБ видеопамяти");
    main.Text=v.Caption();state.Text=StateOf(v)+(v.Kind==0?"":"\n"+(v.Kind==3?v.Model:v.Address+" · "+v.Model));
    check.Enabled=v.Kind!=0;
    best=Recommend(rows);
    suggest.Text=best==null?"Добавить модель через Ollama ↗":"Рекомендуем  ·  "+best.Caption();
    for(int j=0;j<3;j++){
     tasks[j].Enabled=v.Kind!=0;
     tasks[j].Text=draft.Tasks[j]==null?"Как основная":draft.Tasks[j].Caption();
    }
    remove.Enabled=draft.Folders.Count+draft.Connections.Count>0;
    var active=new[]{v}.Concat(draft.Tasks).Where(c=>c!=null&&c.Kind!=0);
    agreement.Visible=v.Kind!=0&&active.Any(c=>c.Kind!=3);
    note.Text=catalog.Notices.Length>0?String.Join(" · ",catalog.Notices):
     rows.Count==0?"Локальные модели не найдены. Добавьте папку с GGUF или запустите Ollama и обновите список.":
     "Найдено моделей: "+catalog.Models.Count+". Откройте список «Основная модель», выберите модель и нажмите «Проверить».";
   };
   Action changed=()=>{agreement.Checked=false;render();};
   Action<int> pick=j=>{
    var list=rows.Select(c=>c.Caption()+"  ·  "+StateOf(c)).ToList();
    list.Insert(0,j<0?"Без ИИ":"Как основная");
    var old=j<0?draft.Default:draft.Tasks[j];
    int idx=old==null?0:1+rows.FindIndex(c=>c.Key()==old.Key());
    DynamicMenu.Open(j<0?main:tasks[j],list.ToArray(),idx,k=>{
     if(j<0)draft.Default=k==0?new EngineConfig():rows[k-1];
     else draft.Tasks[j]=k==0?null:rows[k-1];
     changed();
    });
   };
   for(int i=0;i<3;i++){int j=i;tasks[i].Click+=(s,e)=>pick(j);}
   main.Click+=(s,e)=>pick(-1);
   Action<bool> lockUi=locked=>{
    pending=locked;
    foreach(var b in f.Controls.OfType<Soft>())if(b!=cancel)b.Enabled=!locked;
    if(!locked)render();
   };
   unload.Click+=async(s,e)=>{
    lockUi(true);
    try{await processor.Request(new{unload=true});if(!f.IsDisposed){lockUi(false);note.Text="Собственный сервер GGUF остановлен.";}}
    catch{if(!f.IsDisposed){lockUi(false);note.Text="Не удалось выгрузить модель.";}}
   };
   Func<Task> reload=async()=>{
    lockUi(true);state.Text="Ищу модели на этом компьютере…";
    await Discover(draft);if(f.IsDisposed)return;
    rows=Merge(draft);draft.Default=lookup(draft.Default);
    for(int j=0;j<3;j++)draft.Tasks[j]=lookup(draft.Tasks[j]);
    lockUi(false);
   };
   refresh.Click+=async(s,e)=>await reload();
   folder.Click+=async(s,e)=>{
    using(var dlg=new FolderBrowserDialog{Description="Папка с файлами GGUF. Файлы останутся на месте.",ShowNewFolderButton=false}){
     if(dlg.ShowDialog(f)!=DialogResult.OK)return;
     if(!draft.Folders.Contains(dlg.SelectedPath,StringComparer.OrdinalIgnoreCase))draft.Folders.Add(dlg.SelectedPath);
     await reload();
     if(!f.IsDisposed && rows.Count>0)pick(-1);
    }
   };
   remove.Click+=(s,e)=>{
    var names=draft.Folders.Concat(draft.Connections.Select(c=>c.Caption()+" · "+c.Address)).ToArray();
    DynamicMenu.Open(remove,names,-1,async k=>{
     string dir=k<draft.Folders.Count?draft.Folders[k]:null;
     string key=dir==null?draft.Connections[k-draft.Folders.Count].Key():null;
     Func<EngineConfig,bool> removed=c=>c!=null&&(dir!=null?c.Kind==3&&c.Model.StartsWith(dir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)&&!draft.Folders.Any(other=>!String.Equals(other,dir,StringComparison.OrdinalIgnoreCase)&&c.Model.StartsWith(other.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)):c.Key()==key);
     if(dir!=null)draft.Folders.RemoveAt(k);else draft.Connections.RemoveAt(k-draft.Folders.Count);
     if(removed(draft.Default))draft.Default=new EngineConfig();
     for(int j=0;j<3;j++)if(removed(draft.Tasks[j]))draft.Tasks[j]=null;
     agreement.Checked=false;
     await reload();
    });
   };
   connect.Click+=(s,e)=>{
    var v=Configure(f,draft.Default);if(v==null)return;
    draft.Connections.RemoveAll(c=>c.Key()==v.Key());draft.Connections.Add(v);
    draft.Default=v;rows=Merge(draft);
    for(int j=0;j<3;j++)if(draft.Tasks[j]!=null&&draft.Tasks[j].Key()==v.Key())draft.Tasks[j]=v;
    changed();
   };
   Action download=()=>{try{Process.Start("https://ollama.com/download/windows");}catch{note.Text="https://ollama.com/download/windows";}};
   install.Click+=(s,e)=>download();
   suggest.Click+=(s,e)=>{if(best==null)download();else{draft.Default=best;changed();}};
   off.Click+=(s,e)=>{draft.Default=new EngineConfig();draft.Tasks=new EngineConfig[3];changed();};
   check.Click+=async(s,e)=>{
    var v=draft.Default.Copy();
    if(v.Kind!=3&&!agreement.Checked){note.Text="Разрешите запрос к сервису для отправки слова «Тест».";return;}
    v.Approved=true;lockUi(true);state.Text="Проверяю ответ на слово «Тест»…";
    try{await CheckModel(v);}catch(Exception){ }
    if(!f.IsDisposed)lockUi(false);
   };
   save.Click+=(s,e)=>{
    if(pending)return;
    if(draft.Default.Kind==0){
     draft.Tasks=new EngineConfig[3];draft.Connections.RemoveAll(c=>c.Kind==4||!String.IsNullOrEmpty(c.Token));
    }else{
     if(agreement.Visible&&!agreement.Checked){note.Text="Подтвердите передачу текста выбранным сервисам.";return;}
     foreach(var c in new[]{draft.Default}.Concat(draft.Tasks).Where(c=>c!=null)){
      if(c.Kind!=3&&String.IsNullOrWhiteSpace(c.Model)){note.Text="Укажите модель в настройках API.";return;}
      if(c.Kind==3&&!File.Exists(c.Model)){note.Text="Файл модели недоступен. Выберите другую модель.";return;}
      if(c.Kind==4)c.Approved=true;
     }
    }
    try{ApplyIndex(catalog);Store(draft);if(draft.Default.Kind==0)ReleaseLocal();f.Close();}catch(Exception){note.Text="Не удалось сохранить настройки моделей.";}
   };
   render();
   f.Shown+=async(s,e)=>{await reload();};
   f.ShowDialog(this);
  }}finally{configuring=false;nextIndex=DateTime.MinValue;DiscoverAtStartup();}
 }
 EngineConfig Configure(Form owner,EngineConfig current){
  using(var f=ModelWindow("Подключить API",520,456))
  using(var pick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Поставщик"}){
   int[] kinds={1,2,5,4};pick.Items.AddRange(kinds.Select(i=>sourcesAI[i]).ToArray());
   var provider=DynamicMenu.Selector(pick);
   var endpoint=new TextBox();var model=new TextBox();var token=new TextBox{UseSystemPasswordChar=true};
   Control[] fields={provider,endpoint,model,token};string[] headings={"Сервис","Адрес API, включая /v1","Идентификатор модели","Ключ API"};
   for(int i=0;i<4;i++){
    Note(f,headings[i],22,11+i*69,470,22);
    var field=fields[i];field.Bounds=new Rectangle(22,35+i*69,474,i==0?36:28);field.AccessibleName=headings[i];
    field.BackColor=Theme.Track;field.ForeColor=ink;f.Controls.Add(field);
   }
   var info=Note(f,"",22,276,474,64);
   var consent=new CheckBox{Bounds=new Rectangle(22,338,474,52),Text="Разрешаю передачу текста этому облачному сервису. Возможна оплата."};f.Controls.Add(consent);
   var cancel=Act(f,"Отмена",192,398,138);cancel.DialogResult=DialogResult.Cancel;f.CancelButton=cancel;
   var save=Act(f,"Добавить",342,398,154,true);
   endpoint.TextChanged+=(s,e)=>{consent.Checked=false;token.Clear();};
   pick.SelectedIndexChanged+=(s,e)=>{
    int kind=kinds[pick.SelectedIndex];
    token.Clear();consent.Visible=kind==4;consent.Checked=false;
    endpoint.Text=kind==1?"http://127.0.0.1:11434/v1":kind==2?"http://127.0.0.1:1234/v1":kind==5?"http://127.0.0.1:8080/v1":"https://api.openai.com/v1";
    model.Text="";
    info.Text=kind==4?"Только HTTPS и совместимый с OpenAI Chat Completions сервис. Ключ шифруется Windows DPAPI.":"Укажите локальный сервер и точное имя модели. Список обновляется без передачи ключей. Для защищённого сервера введите имя вручную.";
    if(kind==current.Kind){endpoint.Text=current.Address;model.Text=current.Model;token.Text=current.Token;}
   };
   pick.SelectedIndex=Math.Max(0,Array.IndexOf(kinds,current.Kind));
   EngineConfig result=null;
   save.Click+=(s,e)=>{
    int k=kinds[pick.SelectedIndex];Uri u;string address=endpoint.Text.Trim().TrimEnd('/');
    if(!Uri.TryCreate(address,UriKind.Absolute,out u)||u.UserInfo!=""||u.Query!=""||u.Fragment!=""||
      (k==4?u.Scheme!="https":u.Scheme!="http"||u.Host!="127.0.0.1"&&u.Host!="localhost")){
     info.Text="Нужен адрес localhost или 127.0.0.1 по HTTP, для облака — HTTPS.";return;
    }
    if(String.IsNullOrWhiteSpace(model.Text)||k==4&&(!consent.Checked||String.IsNullOrWhiteSpace(token.Text))){
     info.Text="Укажите модель. Для облака нужны согласие и ключ.";return;
    }
    result=new EngineConfig{Kind=k,Model=model.Text.Trim(),Address=address,Token=token.Text.Trim(),Approved=k==4&&consent.Checked};
    f.Close();
   };
   f.ShowDialog(owner);return result;
  }
 }
}

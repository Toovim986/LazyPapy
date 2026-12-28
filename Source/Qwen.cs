using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;

// Optional model, installed only by the explicit download action in the engine menu.
partial class App{
 const string QwenFile="Qwen3-4B-Instruct-2507-Q4_K_M.gguf";
 const string QwenUrl="https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF/resolve/a06e946bb6b655725eafa393f4a9745d460374c9/"+QwenFile;
 const string QwenHash="3605803B982CB64AEAD44F6C1B2AE36E3ACDB41D8E46C8A94C6533BC4C67E597";
 const long QwenSize=2497281120L;
 const string DownloadTitle="Скачать Qwen3 4B · 2,5 ГБ";
 volatile string downloadLabel=DownloadTitle;
 volatile bool pauseDownload,canPause;
 bool downloading,activateDownload;
 static bool VerifyQwen(string path){
  using(var f=File.OpenRead(path))using(var sha=SHA256.Create())
   return f.Length==QwenSize&&BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")==QwenHash;
 }
 static string DownloadProgress(long bytes){
  return "Скачивается Qwen3 4B · "+(bytes*100/QwenSize)+" % из 2,5 ГБ · Пауза";
 }
 string OfferLabel(){
  if(downloadLabel!=DownloadTitle)return downloadLabel;
  try{
   var part=new FileInfo(Path.Combine("packs","ai",QwenFile+".part"));
   if(part.Exists&&part.Length>0&&part.Length<=QwenSize)
    return "Продолжить Qwen3 4B · "+(part.Length*100/QwenSize)+" % из 2,5 ГБ";
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return DownloadTitle;
 }
 void Transfer(string path){
  long offset=File.Exists(path)?new FileInfo(path).Length:0;
  if(offset>QwenSize){File.Delete(path);offset=0;}
  if(offset==QwenSize)return;
  var drive=new DriveInfo(Path.GetPathRoot(path));
  if(drive.AvailableFreeSpace<QwenSize-offset+67108864)throw new IOException("space");
  if(ServicePointManager.SecurityProtocol!=0)ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var request=(HttpWebRequest)WebRequest.Create(QwenUrl);
  request.Timeout=30000;request.ReadWriteTimeout=30000;request.UserAgent="LazyPapy/1.3";
  if(offset>0)request.AddRange(offset);
  using(var response=(HttpWebResponse)request.GetResponse()){
   if(response.ResponseUri.Scheme!="https")throw new InvalidDataException();
   if(response.StatusCode==HttpStatusCode.OK)offset=0;
   else if(response.StatusCode!=HttpStatusCode.PartialContent||
     !(response.Headers["Content-Range"]??"").StartsWith("bytes "+offset+"-"))throw new InvalidDataException();
   if(response.ContentLength>=0&&response.ContentLength!=QwenSize-offset)throw new InvalidDataException();
   using(var input=response.GetResponseStream())
   using(var output=new FileStream(path,offset==0?FileMode.Create:FileMode.Append,FileAccess.Write,FileShare.None)){
    int n,percent=-1;var buffer=new byte[262144];
    while(!pauseDownload&&(n=input.Read(buffer,0,buffer.Length))>0){
     if(output.Position+n>QwenSize)throw new InvalidDataException();
     output.Write(buffer,0,n);
     int p=(int)(output.Position*100/QwenSize);
     if(percent!=p){percent=p;downloadLabel=DownloadProgress(output.Position);}
    }
    if(!pauseDownload&&output.Position!=QwenSize)throw new EndOfStreamException();
   }
  }
 }
 string InstallQwen(){
  string dir=Path.GetFullPath(@"packs\ai");
  if(!File.Exists(Path.Combine(dir,"llama-server.exe"))&&!File.Exists(@"packs\llama\llama-server.exe"))
   throw new IOException("runtime");
  Directory.CreateDirectory(dir);
  string target=Path.Combine(dir,QwenFile),part=target+".part";
  if(File.Exists(target)){
   if(!VerifyQwen(target))throw new IOException("conflict");
   return target;
  }
  Transfer(part);
  canPause=false;
  if(pauseDownload)return null;
  downloadLabel="Проверяю Qwen3 4B…";
  if(!VerifyQwen(part)){File.Delete(part);throw new InvalidDataException();}
  File.Move(part,target);
  return target;
 }
 async void DownloadQwen(){
  if(downloading||indexing||busy||opening||mic!=null||configuring||exitRequested)return;
  downloading=activateDownload=canPause=true;pauseDownload=false;
  downloadLabel="Подключение к Hugging Face…";
  RenderModels();
  int stamp=generation;
  try{
   string file=await Task.Run(()=>InstallQwen());
   if(file==null){downloadLabel=DownloadTitle;return;}
   if(IsDisposed||exitRequested)return;
   downloadLabel="Подключаю Qwen3 4B…";
   while(!IsDisposed&&!exitRequested&&(busy||opening||mic!=null||configuring))await Task.Delay(250);
   if(IsDisposed||exitRequested)return;
   var model=new EngineConfig{Kind=3,Model=file,Name="Qwen3 4B",Candidate=true,Bytes=QwenSize,State="Установлена"};
   available.RemoveAll(c=>c.Key()==model.Key());available.Add(model);
   if(activateDownload&&stamp==generation)SelectModel(model);
   downloadLabel=DownloadTitle;nextIndex=DateTime.MinValue;
  }catch(Exception ex){
   downloadLabel=ex.Message=="space"?"Недостаточно места · Повторить":
    ex.Message=="runtime"?"Нет llama.cpp · Повторить":
    ex.Message=="conflict"?"Проверьте файл Qwen3 в packs/ai":
    ex is InvalidDataException?"Файл не прошёл проверку · Повторить":"Повторить Qwen3 4B · 2,5 ГБ";
  }finally{
   downloading=canPause=false;
   if(!IsDisposed&&!exitRequested&&DynamicMenu.IsOpen(engines))RenderModels();
  }
 }
}

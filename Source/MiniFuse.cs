using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using NAudio.Wave;

// The driver needs an STA. Initialize, start and release on the same thread.
sealed class MiniFuse:IDisposable {
 readonly ManualResetEvent ready=new ManualResetEvent(false),start=new ManualResetEvent(false),stop=new ManualResetEvent(false),started=new ManualResetEvent(false);
 readonly Thread thread;
 readonly int channel;
 readonly object gate=new object();
 readonly List<float> samples=new List<float>(16000);
 volatile Exception error;
 int rate,phase;
 float sum;
 int count;
 public MiniFuse(int index){
  channel=index;
  thread=new Thread(Run){IsBackground=true,Name="MiniFuse ASIO"};
  thread.SetApartmentState(ApartmentState.STA);
  thread.Start();
  ready.WaitOne();
  if(error!=null){Dispose();throw error;}
 }
 void Run(){
  try{
   using(var device=new AsioOut("MiniFuse ASIO Driver")){
    // NAudio 2.2.1 exposes no public current rate on AsioOut.
    // Read it before buffer creation so we never request a rate change.
    var driver=typeof(AsioOut).GetField("driver",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(device);
    var caps=driver.GetType().GetProperty("Capabilities").GetValue(driver);
    rate=Convert.ToInt32(caps.GetType().InvokeMember("SampleRate",BindingFlags.Instance|BindingFlags.Public|BindingFlags.GetProperty|BindingFlags.GetField,null,caps,null));
    if(rate<16000)throw new Exception("Проверьте частоту MiniFuse");
    device.InitRecordAndPlayback(null,2,rate);
    device.AudioAvailable+=Receive;
    device.DriverResetRequest+=(s,e)=>{error=new Exception("Переподключите MiniFuse");stop.Set();};
    ready.Set();
    if(WaitHandle.WaitAny(new WaitHandle[]{stop,start})==1){
     device.Play();started.Set();stop.WaitOne();device.Stop();
    }
    device.AudioAvailable-=Receive;
   }
  }catch(Exception e){error=e;}
  finally{ready.Set();started.Set();}
 }
 void Receive(object sender,AsioAudioAvailableEventArgs e){
  try{
   var raw=new float[e.SamplesPerBuffer*2];
   e.GetAsInterleavedSamples(raw);
   lock(gate){
    for(int i=channel;i<raw.Length;i+=2){
     sum+=raw[i];count++;phase+=16000;
     if(phase>=rate){samples.Add(sum/count);phase-=rate;sum=0;count=0;}
    }
   }
  }catch(Exception ex){error=ex;stop.Set();}
 }
 public void Start(){
  start.Set();if(!started.WaitOne(1800))throw new Exception("MiniFuse не отвечает");
  if(error!=null)throw error;
 }
 public void Drain(bool finish,Action<float[]> consume){
  if(finish){stop.Set();thread.Join(1500);}
  if(error!=null)throw error;
  float[] block;
  lock(gate){if(samples.Count==0)return;block=samples.ToArray();samples.Clear();}
  consume(block);
 }
 public void Dispose(){
  stop.Set();
  if(thread.Join(1500)){ready.Dispose();started.Dispose();start.Dispose();stop.Dispose();}
 }
}

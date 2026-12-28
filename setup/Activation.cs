using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using Microsoft.Win32;
using System.Text.RegularExpressions;
#if SETUP_TEST
// Never contact the signed-in desktop, its Run key or its named events in SetupCheck.
using Registry=TestRunKey;
using EventWaitHandle=TestSignal;
using Process=TestWatcher;
#endif
partial class Setup{
 const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run",RunName="SilverBellWindow";
 static string watch{get{return Path.Combine(local,"SilverBell",ReleaseInfo.Version,"SilverBellWindow.exe");}}
 static string command{get{return "\""+watch+"\" \""+home+"\"";}}
 static bool WatchEnabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunPath))return key!=null&&String.Equals(key.GetValue(RunName) as string,command,StringComparison.OrdinalIgnoreCase);
 }
 static void StopWatcher(){
  EventWaitHandle q;
  if(EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-end-watch",out q)){
   using(q)q.Set();
   for(int i=0;i<40;i++){
    if(!EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-end-watch",out q))return;
    q.Dispose();Thread.Sleep(60);
   }
   throw new Exception("旧监听器没有退出，请稍后重试。");
  }
 }
 static void Disable(){
  if(WatchEnabled())using(var key=Registry.CurrentUser.OpenSubKey(RunPath,true))key.DeleteValue(RunName,false);
  StopWatcher();
 }
 static void Enable(){
  if(command.Length>=260)throw new Exception("本机路径超过登录启动项长度限制。");
  string prior;
  using(var current=Registry.CurrentUser.OpenSubKey(RunPath)){
   object value=current==null?null:current.GetValue(RunName);
   prior=value as string;
   string pattern=@"\A"+Regex.Escape("\""+Path.Combine(local,"SilverBell")+"\\")+
    @"(\d+\.\d+\.\d+)"+Regex.Escape("\\SilverBellWindow.exe\" \""+home+"\"")+@"\z";
   var match=Regex.Match(prior??"",pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
   Version version;
   if(value!=null&&(current.GetValueKind(RunName)!=RegistryValueKind.String||!match.Success||
      !Version.TryParse(match.Groups[1].Value,out version)||version>new Version(ReleaseInfo.Version)))
    throw new Exception("存在同名的其他启动项，未执行安装或停止监听器。");
  }
  bool upgrading=prior!=null&&!String.Equals(prior,command,StringComparison.OrdinalIgnoreCase);
  Install();CheckFiles(cache,false);
  StopWatcher();
  if(upgrading){
   EventWaitHandle stop;
   if(EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-stop",out stop)){
    using(stop)stop.Set();
    for(int i=0;i<50;i++){
     if(!EventWaitHandle.TryOpenExisting(@"Local\SilverBell-v1-stop",out stop))break;
     stop.Dispose();Thread.Sleep(60);
    }
   }
  }
  Directory.CreateDirectory(Path.GetDirectoryName(watch));
  File.Copy(Path.Combine(cache,@"bin\SilverBellWindow.exe"),watch,true);
  using(var key=Registry.CurrentUser.CreateSubKey(RunPath)){
   if(!object.Equals(prior,key.GetValue(RunName)))throw new Exception("启动项已发生变化，未覆盖。");
   key.SetValue(RunName,command,RegistryValueKind.String);
  }
  try{
   using(var p=Process.Start(new ProcessStartInfo(watch,"\""+home+"\""){UseShellExecute=false,CreateNoWindow=true})){
    if(p.WaitForExit(650)||!WatchEnabled())throw new Exception("未能启动窗口监听器。");
   }
  }catch{
   using(var key=Registry.CurrentUser.OpenSubKey(RunPath,true)){
    if(key!=null&&object.Equals(key.GetValue(RunName),command)&&key.GetValueKind(RunName)==RegistryValueKind.String){
     if(prior==null)key.DeleteValue(RunName,false);
     else key.SetValue(RunName,prior,RegistryValueKind.String);
    }
   }
   throw;
  }
 }
 static void ShowPet(){
  CheckFiles(cache,false);
  using(var p=Process.Start(new ProcessStartInfo(exe,"--show"){UseShellExecute=false,CreateNoWindow=true})){}
 }
}


using System;
using System.IO;
partial class Setup {
 static string market;
 static bool reject;
 static string Simulate(string args){
  if(args=="plugin marketplace list --json")
   return json.Serialize(new {marketplaces=new[]{new {name="silverbell-local",root=market}}});
  if(args!="plugin add "+id+" --json"||reject)throw new IOException("mock CLI rejected");
  string folder=Path.Combine(market,"plugins","silverbell");
  foreach(string path in Directory.GetFiles(folder,"*",SearchOption.AllDirectories)){
   var copy=Path.Combine(cache,path.Substring(folder.Length+1));
   Directory.CreateDirectory(Path.GetDirectoryName(copy));File.Copy(path,copy);
  }
  return "{}";
 }
 public static void RunTest(){
  local=home=Path.Combine(Path.GetTempPath(),"SilverBell-isolated-"+Guid.NewGuid().ToString("N"));
  cache=Path.Combine(home,"cache",ReleaseInfo.Version);
  market=Path.Combine(local,"SilverBell","marketplace-1.5.4");
  InstallFrom(market);
  var manifest=Path.Combine(market,"plugins","silverbell",".codex-plugin","plugin.json");
  var old=File.ReadAllText(manifest).Replace(ReleaseInfo.Version,"1.5.4");
  File.WriteAllText(manifest,old);
  reject=true;
  try{Install();throw new Exception("Expected failed upgrade");}catch(IOException){}
  if(File.ReadAllText(manifest)!=old)throw new Exception("rollback failed");
  reject=false;Install();Install();CheckFiles(cache,false);
  File.WriteAllText(Path.Combine(cache,"unexpected"),"");
  try{CheckFiles(cache,false);}catch(Exception){
   Console.WriteLine("PASS isolated extraction, failed upgrade rollback, upgrade, reinstall and extra file rejection (mock CLI)");
   return;
  }
  throw new Exception("unexpected file accepted");
 }
}
class Tester{static int Main(){try{Setup.RunTest();return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}}

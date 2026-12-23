using System;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
class Limits {
 internal class Window {
  internal double pct=-1;
  internal long reset;
  internal DateTime stamp;
  internal bool Valid {get{return pct>=0&&reset>DateTimeOffset.UtcNow.ToUnixTimeSeconds()&&reset<=253402300799L;}}
  public override string ToString(){return Valid?pct.ToString("0.#",CultureInfo.InvariantCulture)+"%":"—";}
 }
 internal Window shortTerm=new Window(),weekly=new Window();
 internal bool Low {get {return (shortTerm.Valid&&shortTerm.pct<=15)||(weekly.Valid&&weekly.pct<=15);}}
 DateTime latest;
 static object Get(Map m,string name){
  object v;return m!=null&&m.TryGetValue(name,out v)?v:null;
 }
 static long Integer(object v){return v is int||v is long?Convert.ToInt64(v):-1;}
 internal void Apply(Map payload,DateTime t){
  if(t<latest)return;
  latest=t;shortTerm=new Window();weekly=new Window();
  var limits=Get(payload,"rate_limits") as Map;
  if((Get(limits,"limit_id") as string)!="codex")return;
  foreach(string key in new[]{"primary","secondary"}){
   var item=Get(limits,key) as Map;
   long minutes=Integer(Get(item,"window_minutes"));
   var w=minutes==300?shortTerm:minutes==10080?weekly:null;
   var raw=Get(item,"used_percent");
   if(w==null||!(raw is int||raw is long||raw is decimal||raw is double))continue;
   double spent=Convert.ToDouble(raw);
   if(!(spent>=0&&spent<=100))continue;
   w.pct=100-spent;w.reset=Integer(Get(item,"resets_at"));w.stamp=t;
  }
 }
#if SILVER_TEST
 internal void Read(string line,DateTime t){
  try{Apply(new JavaScriptSerializer().DeserializeObject(line) as Map,t);}
  catch(ArgumentException){}
 }
#endif
}
partial class Dragon {
 Limits limits=new Limits();
 string five{get{return limits.shortTerm.ToString();}}
 string week{get{return limits.weekly.ToString();}}
 string note="";
 DateTime eventTime;
 bool aborted;
 void ReadNote(string s, DateTime t){
  try{
   var o=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(s);
   var p=(Dictionary<string,object>)o["payload"];
   if((string)p["role"]!="assistant"||(string)p["phase"]!="commentary")return;
   foreach(Dictionary<string,object> c in (object[])p["content"]){
    if((string)c["type"]!="output_text")continue;
    string value=Regex.Replace((string)c["text"],@"\s+"," ").Trim();
    if(value.Length<2||value.StartsWith("::"))continue;
    value=Regex.Replace(value,@"\[([^\]]+)\]\([^)]+\)","$1").Replace("**","").Replace("★","☆");
    if(value.Length>240)value=value.Substring(0,239)+"…";
    note=value;activity=eventTime=t;active=true;
   }
  }catch(ArgumentException){}catch(InvalidOperationException){}catch(InvalidCastException){}catch(KeyNotFoundException){}catch(NullReferenceException){}
 }
}

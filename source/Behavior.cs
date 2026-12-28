using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Linq;
partial class Dragon{
 void SessionChecks(){
  var errors=new System.Collections.Generic.List<string>();
  Action<bool,string> check=(ok,name)=>{if(!ok)errors.Add(name);};
  var json=new System.Web.Script.Serialization.JavaScriptSerializer();
  var cases=json.Deserialize<dynamic>(File.ReadAllText("session.json"));
  const string a="01234567-89ab-cdef-0123-456789abcdef",b="01234567-89ab-cdef-0123-456789abcde0";
  root=Path.GetFullPath("test-only/transitions/sessions");
  Directory.CreateDirectory(root);
  settings=Path.Combine(Path.GetDirectoryName(root),"position.txt");
  volume=0;notifications.Checked=true;
  var log=Path.Combine(root,"rollout-test-"+a+".jsonl");
  var other=Path.Combine(root,"rollout-test-"+b+".jsonl");
  var now=DateTime.UtcNow.AddMinutes(-1);
  int step=0;
  foreach(var item in cases["turns"]){
   var row=new {timestamp=now.AddSeconds(++step).ToString("o"),type=item["kind"],payload=item["payload"]};
   File.AppendAllText(log,json.Serialize(row)+"\n");
   Follow(a);
   string phase=active?(executing?"tool":"thinking"):(aborted?"stopped":"done");
   check(phase==item["phase"],"turn "+step+" expected "+item["phase"]+" got "+phase);
   if(phase=="thinking")check(!unread&&State(clock.ElapsedMilliseconds)==10,"stale end pose at "+step);
   if(step==9)check(book.Turns==1,"duplicate finish recorded");
  }
  check(book.Turns==2,"only two completed turns");
  var quota=cases["events"][0]["event"];
  var message=new {type="message",role="assistant",phase="commentary",content=new[]{new {type="output_text",text="测试会话 A"}}};
  File.AppendAllText(log,json.Serialize(new {timestamp=now.AddSeconds(19).ToString("o"),type="response_item",payload=message})+"\n");
  quota["timestamp"]=now.AddSeconds(20).ToString("o");
  File.AppendAllText(log,json.Serialize(quota)+"\n");
  Follow(a);
  rates.Add(1,25,500);speed=rates.Rate;accepted=last=DateTime.UtcNow;
  check(limits.Low&&used==50&&note=="测试会话 A"&&!Rate.StartsWith("—"),"A data before switch");
  File.WriteAllText(other,json.Serialize(new {timestamp=now.ToString("o"),type="event_msg",payload=new {type="task_started"}})+"\n");
  Follow(b);
  File.AppendAllText(log,json.Serialize(new {timestamp=now.AddSeconds(21).ToString("o"),type="event_msg",payload=new {type="task_complete"}})+"\n");
  Follow(b);
  check(active&&!unread&&used==0&&!limits.Low&&note==""&&rates.Count==0&&Rate.StartsWith("—"),"background A leaked into B");
  int before=book.Turns;
  Follow(a);check(!unread&&!active&&book.Turns==before,"return replays completion");
  // Replace a live file without shrinking it. A byte count alone cannot identify the new log.
  var replacement=json.Serialize(new {timestamp=now.ToString("o"),type="event_msg",payload=new {type="task_started"}});
  File.Move(log,log+".old");
  File.WriteAllText(log,replacement.PadRight((int)new FileInfo(log+".old").Length-1)+"\n");
  Follow(a);check(active&&used==0&&!limits.Low&&!unread,"same-length log replacement retained stale data");
  File.Delete(log);Follow(a);
  check(!active&&!executing&&used==0&&!unread,"removed file retained state");
  Require(errors.Count==0,string.Join(", ",errors));
  Console.WriteLine("PASS 16 turn steps, parallel tools, unique finish, immediate restart, A/B isolation and log replacement");
 }
 void Behavior(){
  const string id="01234567-89ab-cdef-0123-456789abcdef";
  foreach(string route in new[]{"/local/"+id,"\"/local/"+id+"\"","{\"route\":\"/local/"+id+"?tab=1\"}"})
   Require(SelectedChat.Id(route)==id,"route "+route);
  Require(SelectedChat.Id("\"/settings\"")==""&&SelectedChat.Id("{\"other\":\"/local/"+id+"\"}")=="","reject unrelated");
  var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
  var cases=serializer.Deserialize<dynamic>(File.ReadAllText("session.json"));
  foreach(var item in cases["events"]){
   Parse(serializer.Serialize(item["event"]).Replace("\":","\": "));
   Require(ContextPct=="25%"&&limits.Low==(bool)item["low"],"shared quota "+item["event"]["timestamp"]);
  }
  foreach(string source in new[]{"codex","Codex","codex ","codex-extra","other"}){
   var data=new {limit_id=source,primary=new {window_minutes=300,used_percent=20,resets_at=4102444800L}};
   var row=new {type="event_msg",timestamp="2025-01-01T00:00:15Z",payload=new {type="token_count",rate_limits=data}};
   Parse(serializer.Serialize(row));
   Require(five==(source=="codex"?"80%":"—")&&week=="—","exact quota source "+source);
  }
  ResetMetrics();
  foreach(var item in cases["routes"]){
   string[] routes=((System.Collections.IEnumerable)item["routes"]).Cast<string>().ToArray();
   Require(SelectedChat.Resolve(routes,(int)item["windows"])==(string)item["expected"],"shared routes");
  }
  string priorRoot=root;
  root=Path.GetFullPath("test-only/fold/sessions");
  Directory.CreateDirectory(root);
  string database=Path.Combine(Path.GetDirectoryName(root),".codex-global-state.sqlite");
  Parse("not json");
  Parse("{\"timestamp\":\"2025-01-01T00:00:00Z\",\"type\":\"ignored\",\"payload\":{\"type\":\"task_complete\"}}");
  Require(finish==DateTime.MinValue,"unknown envelope ignored");
  Parse("{\"payload\":{\"usage\":{\"reasoning_output_tokens\":9,\"output_tokens\":42}},\"timestamp\":\"2025-01-01T00:00:00Z\",\"type\":\"token_usage_record\"}");
  Require(last!=DateTime.MinValue,"reordered usage");
  ResetMetrics();
  SelectedChat.CheckSqlite(id,database);
  var log=Path.Combine(root,"rollout-test-"+id+".jsonl");
  File.WriteAllText(log,"{\"payload\":{\"type\":\"task_started\"},\"type\":\"event_msg\",\"timestamp\":\"2025-01-01T00:00:01Z\"}\n");
  Collapse();nextPoll=0;Step();
  Require(active&&selected==id,"folded start from database");
  File.AppendAllText(log,"{\"payload\":{\"type\":\"task_complete\"},\"type\":\"event_msg\",\"timestamp\":\"2025-01-01T00:00:02Z\"}\n");
  nextPoll=0;Step();
  Require(unread&&!active&&bell.AccessibleName=="已完成","folded completion indicator");
  Snap(bell,"bell-done");
  File.AppendAllText(log,"{\"payload\":{\"type\":\"turn_aborted\"},\"type\":\"event_msg\",\"timestamp\":\"2025-01-01T00:00:03Z\"}\n");
  nextPoll=0;Step();
  Require(unread&&aborted&&bell.AccessibleName=="已中止","folded abort indicator");
  Snap(bell,"bell-stop");
  Recall();Follow("");root=priorRoot;
  Console.WriteLine("PASS folded Step -> SQLite -> log -> done/abort bell");
  Console.WriteLine("PASS shared routes and quota snapshots, SQLite duplicate/ambiguous/null");
  sample=-1;ClearSpeed();reactAt=entry=landed=-10000;awake=0;start=DateTime.UtcNow.AddHours(-3);activity=DateTime.UtcNow;active=true;executing=false;
  Require(State(420000)==10,"busy after six minutes");active=false;activity=DateTime.MinValue;

  Require(ChooseSide(false,280,150,270)&&!ChooseSide(true,230,300,270),"swap sides");
  Require(ChooseSide(true,0,0,270)&&!ChooseSide(false,300,300,270),"stable sides");
  Require(global::Dock.Snap(new Point(-17,901),new Size(270,297),new Rectangle(-1920,0,1920,1080),20)==new Point(-270,783),"negative screen");
  settings=Path.GetFullPath("test-only/behavior/position.txt");Directory.CreateDirectory(Path.GetDirectoryName(settings));
  mood=0;frequency=3;volume=0;follow=false;habits="";
  for(int i=0;i<4;i++){
   for(int j=0;j<24;j++)Learn(new[]{Hit.Head,Hit.Hand,Hit.Curl,Hit.Horn}[i]);
   Require(Style==i+1&&habits.Length==24,"auto personality");
  }
  Remember(-1);habits="";Restore();Require(Style==4&&habits.Length==24,"restore");
  mood=2;Require(Style==2,"manual");
  Require(CanTalk(420000,true)&&!CanTalk(420000,false),"proactive");
  active=true;start=DateTime.UtcNow;Require(!CanTalk(420000,true),"busy");active=false;
  string fileName=Path.Combine(Path.GetDirectoryName(settings),"sample.jsonl");
  string input="{\"timestamp\":\"2026-12-21T01:05:20.000Z\",\"type\":\"response_item\",\"payload\":{\"type\":\"message\",\"role\":\"assistant\",\"phase\":\"commentary\",\"content\":[{\"type\":\"output_text\",\"text\":\"正在核对中文进度\"}]}}\n";
  var bytes=Encoding.UTF8.GetBytes(input);
  using(var fs=new FileStream(fileName,FileMode.Create,FileAccess.Write,FileShare.ReadWrite)){
   int cut=Encoding.UTF8.GetByteCount(input.Split('中')[0])+1;
   fs.Write(bytes,0,cut);fs.Flush();ReadLog(fileName);Require(note=="","incomplete");
   fs.Write(bytes,cut,bytes.Length-cut);fs.Flush();ReadLog(fileName);Require(note=="正在核对中文进度","utf8");
  }
  selected="test";used=81;cap=100;Snapshot();Require(readings[5].Text.Contains("81%"),"panel");
  used=92;Snapshot();Require(readings[5].Text.Contains("92%"),"live");
  Follow("");Snapshot();Require(note==""&&cap==0&&rates.Count==0&&!readings[5].Text.Contains("92%"),"chat reset");
  foreach(float dpi in new[]{1f,1.5f}){
   scale=dpi;surfaceKey="";
   using(var sheetTest=new Bitmap(Px(180)*4,Px(198)*2))using(var g=Graphics.FromImage(sheetTest)){
    g.Clear(dpi==1?Color.White:Color.FromArgb(41,36,56));
    int i=0;
    foreach(int state in new[]{0,1,10,14}){
     reaction=new CelTiming(new[]{13},new[]{90});reactAt=0;
     sample=state;entry=-10000;SetDragTest(513,80,90);SetDragTest(512,102,90);
     Require(moved&&drag&&pressedFace==state,"drag start");
     sample=-1;Require(State(750)==13,"drag mode");
     using(var after=Effects(lifted+125,9000)){
      sample=state;
      using(var before=Effects(750,9000)){
       g.DrawImageUnscaled(before,i*Px(180),0);g.DrawImageUnscaled(after,i*Px(180),Px(198));
       Require(after.Size==PetSize&&before.Size==PetSize,"drag canvas");
       long token;int fallback;
       Require(ActionName(13,lifted+125,out token,out fallback)=="drag"&&token==lifted&&fallback==0,"drag static fallback");
      }
     }
     sample=-1;SetDragTest(514,80,90);Require(!drag&&State(clock.ElapsedMilliseconds)==15,"land");i++;
    }
    sheetTest.Save(dpi==1?"drag.png":"drag150.png");
   }
  }
  Console.WriteLine("PASS habits, chatter, UTF8, live panel, chat reset, static fallback, 8 drag pairs & landings");
 }
 void SetDragTest(int code,int x,int y){
  var msg=Message.Create(Handle,code,new IntPtr(code==514?0:1),new IntPtr((Px(y)<<16)|Px(x)));WndProc(ref msg);
 }
}


internal static partial class SelectedChat {
 internal static void CheckSqlite(string id,string path){
  IntPtr db;
  if(sqlite3_open_v2(Utf(path),out db,6,IntPtr.Zero)!=0)throw new IOException("create fixture");
  try{
   Action<string> execute=sql=>{
    IntPtr statement;
    if(sqlite3_prepare_v2(db,Utf(sql),-1,out statement,IntPtr.Zero)!=0)throw new IOException("prepare");
    try{if(sqlite3_step(statement)!=101)throw new IOException("insert");}
    finally{sqlite3_finalize(statement);}
   };
   execute("CREATE TABLE settings(key TEXT,value TEXT)");
   string insert="INSERT INTO settings VALUES('desktop-last-route-v1',";
   execute(insert+"'/local/"+id+"')");
   execute(insert+"'/local/"+id+"?tab=1')");
   if(Read(path)!=id)throw new Exception("duplicate SQLite rows");
   execute(insert+"'/local/01234567-89ab-cdef-0123-456789abcde0')");
   if(Read(path)!="")throw new Exception("third row conflict");
   execute("UPDATE settings SET value=NULL WHERE rowid=3");
   if(Read(path)!="")throw new Exception("null route");
   execute("DELETE FROM settings WHERE rowid=3");
   execute("CREATE TABLE logs(id INTEGER PRIMARY KEY,thread_id TEXT,ts INTEGER,ts_nanos INTEGER,target TEXT,feedback_log_body TEXT)");
   Action<string,int,string> stream=(thread,ms,body)=>execute(
    "INSERT INTO logs(thread_id,ts,ts_nanos,target,feedback_log_body) VALUES('"+thread+"',100,"+(ms*1000000)+",'codex_core::stream_events_utils','"+body+"')");
   string begin="Output item item_type=\"message\"",end="}:handle_output_item_done: "+begin;
   stream(id,100,begin);stream("other",200,begin);stream("other",400,end);stream(id,600,end);
   if(StreamMs(path,id,100000,100700)!=500||StreamMs(path,"other",100000,100700)!=0||
      StreamMs(path,"none",100000,100700)!=0||StreamMs(path,id,100000,103000)!=0)
    throw new Exception("wrong thread, short or stale stream timing");
   stream(id,650,begin);
   if(StreamMs(path,id,100000,100700)!=0)throw new Exception("unpaired stream accepted");
   Console.WriteLine("PASS SQLite stream isolation, 500 ms matched, short/stale/unpaired rejected and exact quota source");
  }finally{sqlite3_close(db);}
 }
}

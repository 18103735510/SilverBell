using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Dragon {
 static void AssertFrame(bool ok,string label){if(!ok)throw new Exception(label);}
 static Bitmap CharacterSample(Dragon a,int state,long t){
  var b=new Bitmap(a.Px(180),a.Px(198),PixelFormat.Format32bppPArgb);
  using(var g=Graphics.FromImage(b))a.DrawCharacter(g,t,state);
  return b;
 }
 static byte[] Pixels(Bitmap image){
  using(var mem=new MemoryStream()){image.Save(mem,ImageFormat.Png);return mem.ToArray();}
 }
 static void Synthetic(string dir,string file,Color color){
  using(var b=new Bitmap(32,16)){
   using(var g=Graphics.FromImage(b))g.Clear(color);
   b.SetPixel(0,0,Color.Transparent);
   b.Save(Path.Combine(dir,file),ImageFormat.Png);
  }
 }
 static void ExpectColor(Dragon a,int state,long time,Color color){
  using(var b=CharacterSample(a,state,time)){
   AssertFrame(b.GetPixel(90,125).ToArgb()==color.ToArgb(),"frame "+state+" at "+time);
   AssertFrame(b.GetPixel(90,65).A==0&&b.GetPixel(90,175).A==0,"full aspect and strip space");
  }
 }
 internal static void Probe(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  string root=Path.Combine(Path.GetTempPath(),"silver-probe-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  try {
   using(var a=new Dragon(root)){
    AssertFrame(a.frames.Count==0,"empty pack");
    foreach(float dpi in new[]{1f,1.5f}){
     a.scale=dpi;
     foreach(int state in new[]{0,1,2,3,4,5,7,10,11,12,13,14,15}){
      byte[] first;
      using(var b=CharacterSample(a,state,0))first=Pixels(b);
      foreach(int t in new[]{16,500,1984,3999,10000})
       using(var b=CharacterSample(a,state,t))AssertFrame(first.SequenceEqual(Pixels(b)),"static drift "+state);
     }
    }
    a.sample=1;
    var timer=Stopwatch.StartNew();
    for(int i=0;i<120;i++)using(var b=a.Effects(i*16,9000))AssertFrame(b.Size==a.PetSize,"status canvas");
    Console.WriteLine("PASS static 13 states x 2 scales. 120 UI frames: "+timer.ElapsedMilliseconds+"ms");
   }
   Synthetic(root,"a.png",Color.Red);Synthetic(root,"b.png",Color.Blue);
   var clip=@"{'fallback':'idle','loop':true,'frames':[{'file':'a.png','ms':80},{'file':'b.png','ms':40}]}";
   File.WriteAllText(Path.Combine(root,"manifest.json"),("{'version':1,'clips':{'work':"+clip+",'tap_head':"+clip.Replace("true","false")+"}}").Replace('\'','"'));
   using(var a=new Dragon(root)){
    a.scale=1;
    long serial;int fallback;
    var ids=new[]{11,7,2,9,13,10,12,15,8,4,14};
    var actions=new[]{"tap_head","tap_curl","tap_horn","tap_ear","tap_left_cheek","tap_right_cheek","tap_hand","tap_laptop","tap_hold","tap_rapid","tap_wake"};
    for(int i=0;i<ids.Length;i++){
     a.Act(ids[i]);
     AssertFrame(a.ActionName(14,a.reactAt,out serial,out fallback)==actions[i],"tap mapping");
    }
    ExpectColor(a,1,0,Color.Red);ExpectColor(a,1,80,Color.Blue);ExpectColor(a,1,120,Color.Red);
    a.Act(11);long t=a.reactAt;ExpectColor(a,14,t,Color.Red);ExpectColor(a,14,t+81,Color.Blue);
    a.Act(11);a.reactAt=t+82;ExpectColor(a,14,t+82,Color.Red);
    using(var once=CharacterSample(a,14,t+202))
    using(var idle=CharacterSample(a,0,t+202))AssertFrame(Pixels(once).SequenceEqual(Pixels(idle)),"once fallback");
    ExpectColor(a,1,t+300,Color.Red);
    Console.WriteLine("PASS render integration, timed work, tap replay, full-frame fallback");
   }
  } finally {Directory.Delete(root,true);}
 }
}
class TestAnim{[STAThread]static void Main(){Dragon.Probe();}}

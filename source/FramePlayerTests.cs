using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

class FramePlayerTests {
    static int checks;
    static void Expect(bool value,string message){
        if(!value)throw new Exception(message);
        checks++;
    }
    static void Block(string path,Color color,int size,bool opaque){
        using(var b=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(color);
                if(!opaque)b.SetPixel(0,0,Color.Transparent);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Main(){
        var root=Path.Combine(Path.GetTempPath(),"silver-frames-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var path=Path.Combine(root,"manifest.json");
            using(var missing=new FramePlayer(root)) Expect(missing.Sample("work",0,0)==null,"absent");
            File.WriteAllText(path,"{");
            using(var broken=new FramePlayer(root)) Expect(broken.Count==0&&broken.Warnings.Count==1,"bad json");
            Block(Path.Combine(root,"r.png"),Color.Red,8,false);
            Block(Path.Combine(root,"b.png"),Color.Blue,8,false);
            Block(Path.Combine(root,"solid.png"),Color.Blue,8,true);
            Block(Path.Combine(root,"other.png"),Color.Red,16,false);
            File.WriteAllText(Path.Combine(root,"bad.png"),"invalid");
            var corrupt=File.ReadAllBytes(Path.Combine(root,"r.png"));corrupt[32]^=1;
            File.WriteAllBytes(Path.Combine(root,"broken.png"),corrupt);
            var src=@"{'version':1,'clips':{
              'idle':{'fallback':'idle','loop':true,'frames':[{'file':'r.png','ms':30},{'file':'b.png','ms':70}]},
              'tap_head':{'fallback':'happy','loop':false,'frames':[{'file':'b.png','ms':60},{'file':'r.png','ms':10}]},
              'drag':{'fallback':'work','loop':true,'frames':[{'file':'r.png','ms':1},{'file':'bad.png','ms':1}]}
            }}".Replace('\'','"');
            foreach(var bad in new[]{"bad.png","broken.png","absent.png","other.png","solid.png","../r.png","movie.mp4","x.gif"}){
                File.WriteAllText(path,src.Replace("bad.png",bad));
                using(var player=new FramePlayer(root)){
                    Expect(player.Count==2&&player.Warnings.Count==1,string.Join(";",player.Warnings));
                    Expect(player.Sample("drag",0,0)==null&&player.Pose("drag",0)==1,"atomic fallback");
                }
            }
            File.WriteAllText(path,src);
            using(var player=new FramePlayer(root)){
                Func<string,long,int,int> red=(name,t,serial)=>player.Sample(name,t,serial).GetPixel(4,4).R;
                Expect(red("idle",100,0)==255&&red("idle",129,0)==255,"first");
                Expect(red("idle",130,0)==0&&red("idle",199,0)==0,"boundary");
                Expect(red("idle",200,0)==255&&red("idle",10000000030,0)==0,"wrap and skip");
                Expect(red("tap_head",10000000031,1)==0&&red("tap_head",10000000091,1)==255,"switch");
                Expect(red("tap_head",10000000092,2)==0,"retrigger");
                Expect(player.Sample("tap_head",10000000162,2)==null&&player.Pose("tap_head",0)==4,"once");
                Expect(player.Sample("idle",0,0).GetPixel(0,0).A==0,"transparency");
                Expect(player.Sample("unmapped",10,0)==null&&player.Pose("unmapped",2)==2,"missing clip");
            }
            foreach(var bad in new[]{src.Replace(":30",":1.5"),src.Replace(":30",":0"),src.Replace(":30",":-1"),src.Replace(":30",":60001"),src.Replace("\"version\":1","\"version\":2")}){
                File.WriteAllText(path,bad);
                using(var p=new FramePlayer(root))Expect(p.Sample("idle",0,0)==null,"bad manifest field");
            }
            Console.WriteLine("PASS full PNG frames "+checks+" checks");
        } finally {Directory.Delete(root,true);}
    }
}

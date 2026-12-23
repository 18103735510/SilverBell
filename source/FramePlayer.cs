using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Format v1. Only complete RGBA frames enter the player. Load each clip atomically.
internal sealed class FramePlayer : IDisposable {
    sealed class Frame {
        public string file { get; set; }
        public int ms { get; set; }
    }
    sealed class Clip : IDisposable {
        internal bool loop;
        internal int duration;
        internal readonly List<int> ends = new List<int>();
        internal readonly List<Bitmap> images = new List<Bitmap>();
        public void Dispose() { foreach (var b in images) b.Dispose(); images.Clear(); }
    }
    static readonly string[] actions = {
        "idle","work","low","stopped","done","happy","night","medal","thinking","entry","sleep","drag","land",
        "tap_head","tap_horn","tap_curl","tap_hold","tap_ear","tap_left_cheek","tap_right_cheek",
        "tap_hand","tap_rapid","tap_wake","tap_laptop"
    };
    readonly Dictionary<string,Clip> clips = new Dictionary<string,Clip>();
    readonly Dictionary<string,int> fallback = new Dictionary<string,int>();
    // Complete 627x627 cells in pet.png and extra.png. Cell 6 is intentionally unused.
    static readonly string[] poses = {"idle","work","low","done","happy","sleep",null,"medal"};
    internal readonly List<string> Warnings = new List<string>();
    string current;
    long began, trigger;
    long bytes;
    const int MaxMemory = 192 * 1024 * 1024;
    internal int Count { get { return clips.Count; } }
    internal int Pose(string action, int defaultPose) {
        int index;
        return fallback.TryGetValue(action, out index) ? index : defaultPose;
    }
    internal FramePlayer(string root) {
        try {
            string path = Path.Combine(root, "manifest.json");
            if (!File.Exists(path)) return;
            if (new FileInfo(path).Length > 256 * 1024 || Linked(root) || Linked(path))
                throw new InvalidDataException("manifest size or link");
            var parser = new JavaScriptSerializer { MaxJsonLength=262144, RecursionLimit=12 };
            var doc = parser.DeserializeObject(File.ReadAllText(path)) as Dictionary<string,object>;
            if (doc == null || !doc.ContainsKey("version") || !object.Equals(doc["version"],1) ||
                !doc.ContainsKey("clips")) throw new InvalidDataException("version");
            var entries = doc["clips"] as Dictionary<string,object>;
            if (entries == null || entries.Count > 64) throw new InvalidDataException("clips");
            foreach (var pair in entries) {
                try {
                    if (Array.IndexOf(actions,pair.Key)<0) throw new InvalidDataException("unknown action");
                    var fields=pair.Value as Dictionary<string,object>;
                    if(fields==null)throw new InvalidDataException("clip");
                    object value;
                    string pose=fields.TryGetValue("fallback",out value)?value as string:null;
                    int id=pose==null?-1:Array.IndexOf(poses,pose);
                    if(id<0)throw new InvalidDataException("fallback");
                    fallback.Add(pair.Key,id);
                    if(!fields.TryGetValue("loop",out value)||!(value is bool))throw new InvalidDataException("loop");
                    bool repeat=(bool)value;
                    var list=fields.TryGetValue("frames",out value)?value as object[]:null;
                    if(list==null||list.Length<1||list.Length>600)throw new InvalidDataException("frame count");
                    var frames=new Frame[list.Length];
                    for(int i=0;i<list.Length;i++){
                        var row=list[i] as Dictionary<string,object>;
                        if(row==null||!row.ContainsKey("file")||!row.ContainsKey("ms")||!(row["ms"] is int))
                            throw new InvalidDataException("frame fields");
                        frames[i]=new Frame {file=row["file"] as string,ms=(int)row["ms"]};
                    }
                    LoadClip(root,pair.Key,repeat,frames);
                } catch (Exception ex) { Warnings.Add(pair.Key + ": " + ex.Message); }
            }
        } catch (Exception ex) { Warnings.Add("manifest: " + ex.Message); }
    }
    static bool Linked(string path) { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
    static int Number(byte[] b,int p) { return b[p]<<24 | b[p+1]<<16 | b[p+2]<<8 | b[p+3]; }
    // Reject truncated or corrupt chunks even if the platform decoder tolerates them.
    static readonly uint[] crcTable=MakeTable();
    static uint[] MakeTable(){
        var table=new uint[256];
        for(uint i=0;i<256;i++){
            uint c=i;
            for(int j=0;j<8;j++)c=(c&1)==1 ? (c>>1)^0xedb88320u : c>>1;
            table[i]=c;
        }
        return table;
    }
    static void CheckChunks(byte[] data){
        for(int pos=8;pos<=data.Length-12;){
            int length=Number(data,pos),kind=Number(data,pos+4);
            if(length<0||length>data.Length-pos-12||kind==0x6163544c)
                throw new InvalidDataException("unsupported PNG chunk");
            int end=pos+8+length;
            uint crc=uint.MaxValue;
            for(int k=pos+4;k<end;k++)crc=crcTable[(crc^data[k])&255]^(crc>>8);
            if(~crc!=unchecked((uint)Number(data,end)))throw new InvalidDataException("corrupt PNG");
            pos=end+4;
            if(kind==0x49454e44){
                if(length==0&&pos==data.Length)return;
                break;
            }
        }
        throw new InvalidDataException("incomplete PNG");
    }
    static Bitmap Decode(string root,string name,long remaining) {
        if (name == null || name.Length>128 || !Regex.IsMatch(name,@"\A(?:[a-zA-Z0-9_-]+/)*[a-zA-Z0-9_-]+\.png\z"))
            throw new InvalidDataException("relative PNG path");
        string path=root;
        foreach (var part in name.Split('/')) {
            path=Path.Combine(path,part);
            if (Linked(path)) throw new InvalidDataException("linked path");
        }
        if (new FileInfo(path).Length>8388608) throw new InvalidDataException("file too large");
        var data=File.ReadAllBytes(path);
        if (data.Length<57 || Number(data,0)!=unchecked((int)0x89504e47) || Number(data,4)!=0x0d0a1a0a ||
            Number(data,8)!=13 || Number(data,12)!=0x49484452 || data[24]!=8 || data[25]!=6 ||
            Number(data,data.Length-8)!=0x49454e44) throw new InvalidDataException("expected RGBA8 PNG");
        CheckChunks(data);
        int w=Number(data,16),h=Number(data,20);
        if (w<1 || h<1 || w>2048 || h>2048 || 4L*w*h>remaining) throw new InvalidDataException("size or memory budget");
        using (var stream=new MemoryStream(data,false))
        using (var source=Image.FromStream(stream,false,true)) {
            if (source.Width!=w || source.Height!=h || source.RawFormat.Guid!=ImageFormat.Png.Guid)
                throw new InvalidDataException("bad PNG");
            var copy=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            try {
                using (var g=Graphics.FromImage(copy)) {
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(source,0,0);
                }
                // Validate transparency, never derive a mask or change the alpha channel.
                var bits=copy.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,copy.PixelFormat);
                bool clear=false,visible=false;
                try {
                    byte[] row=new byte[w*4];
                    for(int y=0;y<h && !(clear&&visible);y++){
                        Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),row,0,row.Length);
                        for(int x=3;x<row.Length;x+=4){clear|=row[x]==0;visible|=row[x]!=0;}
                    }
                } finally {copy.UnlockBits(bits);}
                if(!clear || !visible) throw new InvalidDataException("missing transparency or visible pixels");
                return copy;
            } catch {copy.Dispose();throw;}
        }
    }
    void LoadClip(string root,string name,bool repeat,Frame[] frames) {
        var clip=new Clip {loop=repeat};
        long cost=0;
        try {
            foreach(var f in frames) {
                if(f==null||f.ms<1||f.ms>60000)throw new InvalidDataException("duration");
                var b=Decode(root,f.file,MaxMemory-bytes-cost);
                clip.images.Add(b);
                if(b.Size!=clip.images[0].Size)throw new InvalidDataException("inconsistent canvas");
                cost+=4L*b.Width*b.Height;
                clip.duration+=f.ms;
                clip.ends.Add(clip.duration);
            }
            clips.Add(name,clip);bytes+=cost;
        } catch {clip.Dispose();throw;}
    }
    // A new event can restart the same action. Sampling is independent of timer frequency.
    internal Bitmap Sample(string action,long now,long eventId) {
        if(action!=current || eventId!=trigger || now<began) {
            current=action;trigger=eventId;began=now;
        }
        Clip clip;
        if(!clips.TryGetValue(action,out clip))return null;
        long elapsed=now-began;
        if(clip.loop)elapsed%=clip.duration;
        else if(elapsed>=clip.duration)return null;
        int i=clip.ends.BinarySearch((int)elapsed+1);
        return clip.images[i<0?~i:i];
    }
    public void Dispose(){foreach(var c in clips.Values)c.Dispose();clips.Clear();fallback.Clear();}
}

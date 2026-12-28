// Compiled together with the runtime reader only by Test-Animation.ps1.
public static class SilverPackCheck {
    static void RequireValid(FramePlayer p){
        if(p.Warnings.Count!=0)throw new InvalidDataException(String.Join(Environment.NewLine,p.Warnings));
        if(p.Count==0)throw new InvalidDataException("No clips");
    }
    static void Check(string folder){
        using(var p=new FramePlayer(folder)){
            p.ValidateAll();
            RequireValid(p);
            Console.WriteLine("PASS validated clips: "+p.Count+" peak bytes: "+p.Peak);
        }
    }
    public static void Run(string folder,string destination,string expected){
        var manifest=FramePlayer.ReadAsset(folder,"manifest.json",262144);
        string digest;
        using(var hash=System.Security.Cryptography.SHA256.Create())
            digest=BitConverter.ToString(hash.ComputeHash(manifest)).Replace("-","");
        if(!String.IsNullOrEmpty(expected)&&!String.Equals(digest,expected,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Manifest SHA256 mismatch");
        Console.WriteLine("Manifest SHA256 "+digest);
        if(String.IsNullOrEmpty(destination)){Check(folder);return;}
        destination=Path.GetFullPath(destination);
        var parent=Directory.GetParent(destination).FullName;
        FramePlayer.CheckRoot(parent);
        if(Directory.Exists(destination)||File.Exists(destination))
            throw new IOException("Destination exists. Keep it or choose a fresh directory.");
        string stage=Path.Combine(parent,".staging-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        FramePlayer.CheckRoot(stage);
        // No edits or recursive cleanup of user directories, even on failure.
        try{
            File.WriteAllBytes(Path.Combine(stage,"manifest.json"),manifest);
            using(var catalog=new FramePlayer(stage)){
                RequireValid(catalog);
                foreach(string name in catalog.Files()){
                    var data=FramePlayer.ReadAsset(folder,name,8388608);
                    string path=Path.Combine(stage,name);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    FramePlayer.CheckRoot(Path.GetDirectoryName(path));
                    using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                        output.Write(data,0,data.Length);
                }
            }
            Check(stage);
            Directory.Move(stage,destination);
            Console.WriteLine("PASS installed private pack in "+destination);
        }catch(Exception e){
            throw new IOException("Import failed. Inactive staging folder: "+stage+" ("+e.Message+")",e);
        }
    }
}

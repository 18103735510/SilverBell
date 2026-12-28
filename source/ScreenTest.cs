using System;
using System.Drawing;
using System.Windows.Forms;
partial class Dragon{
 sealed class TestHost:Form{protected override bool ShowWithoutActivation{get{return true;}}}
 internal static void ScreenCheck(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  using(var pet=new Dragon())using(var target=new TestHost()){
   target.ShowInTaskbar=false;target.StartPosition=FormStartPosition.Manual;
   target.FormBorderStyle=FormBorderStyle.None;target.Opacity=0;target.Show();
   pet.fullCheck=pet.scan=long.MaxValue;pet.host=target.Handle;pet.follow=true;
   var logical=new Rectangle(-1707,-44,1707,1019);
   if(!logical.Contains(new Rectangle(global::Dock.Snap(new Point(-1900,-99),pet.PetSize,logical,0),pet.PetSize)))throw new Exception("logical negative coords");
   pet.ChooseHost(target.Handle,false,IntPtr.Zero);
   pet.ChooseHost(IntPtr.Zero,true,pet.Handle);
   if(pet.host!=target.Handle)throw new Exception("replaced remembered host");
   pet.ChooseHost(IntPtr.Zero,false,pet.Handle);
   if(pet.host!=IntPtr.Zero)throw new Exception("closed switched sibling");
   pet.ChooseHost(target.Handle,false,IntPtr.Zero);
   Console.WriteLine("PASS logical -1707,-44, remembered host, closed host, explicit selection");
   int count=0;
   for(int i=0;i<6;i++)foreach(var monitor in Screen.AllScreens){
    var area=monitor.WorkingArea;
    int w=pet.PetSize.Width;
    if(area.Width<2*w+100||area.Height<pet.PetSize.Height)continue;
    int mode=i%3;
    target.Bounds=new Rectangle(area.Left+(mode==1?w+40:0),area.Top,area.Width-(mode==2?0:w+40),area.Height);
    Application.DoEvents();System.Threading.Thread.Sleep(50);
    if(!pet.Home(2000+count*100)||!pet.attached||!area.Contains(new Rectangle(pet.anchor,pet.PetSize))||
     (mode!=2&&pet.leftSide!=(mode==1))||pet.inside!=(mode==2))throw new Exception("Placement "+count+" "+pet.bounds+" "+pet.anchor);
    Console.WriteLine(monitor.DeviceName+" "+pet.anchor+" inside="+pet.inside);count++;
   }
   foreach(var other in Screen.AllScreens){
    Console.WriteLine("Screen "+other.Bounds+" work "+other.WorkingArea+" scale "+pet.scale);
    if(other.Primary)continue;
    target.Bounds=Screen.PrimaryScreen.WorkingArea;Application.DoEvents();
    pet.Home(8100);var prior=pet.anchor;
    using(var external=new TestHost{ShowInTaskbar=false,Opacity=0,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual}){
     external.Bounds=other.Bounds;external.Show();Application.DoEvents();
     pet.movieScreen=Screen.FromHandle(external.Handle).Bounds;
     pet.fullscreen=pet.IsMovie(external.Handle,pet.movieScreen);pet.away=true;pet.only=false;
     if(!pet.fullscreen||!pet.Home(8200)||pet.parked||pet.anchor!=prior)throw new Exception("foreign fullscreen moved "+prior+" to "+pet.anchor);
     target.WindowState=FormWindowState.Minimized;Application.DoEvents();
     if(!IsIconic(target.Handle)||!pet.Home(8300)||pet.parked||pet.anchor!=prior)throw new Exception("minimized moved");
     target.WindowState=FormWindowState.Normal;target.Bounds=other.WorkingArea;Application.DoEvents();
     pet.fullscreen=false;
     if(!pet.Home(8400)||!other.WorkingArea.Contains(new Rectangle(pet.anchor,pet.PetSize)))throw new Exception("host move");
     pet.initial=pet.anchor;pet.anchor=new Point(250,200);pet.Drop();
     if(pet.follow)throw new Exception("cross-screen drop reattached");
     pet.snapping=false;pet.fullscreen=true;prior=pet.anchor;
     if(!pet.Home(8500)||pet.anchor!=prior)throw new Exception("manual moved");
     pet.Collapse();pet.Recall();pet.scan=long.MaxValue;
     if(!pet.Home(8600)||pet.anchor!=prior)throw new Exception("recall displaced free anchor");
     pet.host=target.Handle;pet.follow=true;pet.fullscreen=false;
     Console.WriteLine("PASS unrelated fullscreen, minimized host, deliberate host move and free anchor");
    }
   }
   target.Bounds=Screen.PrimaryScreen.Bounds;Application.DoEvents();
   pet.anchor=Screen.PrimaryScreen.WorkingArea.Location;pet.host=IntPtr.Zero;
   if(!pet.IsMovie(target.Handle,target.Bounds))throw new Exception("movie detection");
   pet.movieScreen=target.Bounds;pet.fullscreen=pet.away=true;pet.only=false;
   if(!pet.Home(9500)||!pet.parked||!target.Bounds.Contains(new Rectangle(pet.anchor,pet.PetSize)))throw new Exception("fullscreen");
   pet.Show();pet.KeepAbove(9900);Application.DoEvents();
   if(!pet.TopMost||!IsWindowVisible(pet.Handle))throw new Exception("topmost");
   pet.Hide();pet.fullscreen=false;pet.host=target.Handle;pet.only=true;
   target.Hide();if(pet.Home(9999))throw new Exception("hide");
   Console.WriteLine("PASS "+count+" placements and host hidden, monitors="+Screen.AllScreens.Length);
  }
 }
}
class ScreenTest{[STAThread]static int Main(){try{Dragon.ScreenCheck();return 0;}catch(Exception e){Console.WriteLine(e.Message);return 1;}}}
